using System.Linq.Expressions;
using factorycapacityexchange.Data;
using factorycapacityexchange.DTOs;
using factorycapacityexchange.Models;
using factorycapacityexchange.Options;
using factorycapacityexchange.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace factorycapacityexchange.Controllers
{
    [ApiController]
    [Authorize(Roles = "Admin,Company,Factory")]
    public class RequestFilesController : ControllerBase
    {
        private const long MaximumRequestSize = 10 * 1024 * 1024 + 64 * 1024;
        private static readonly IReadOnlyDictionary<string, string> SupportedTypes =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [".pdf"] = "application/pdf",
                [".jpg"] = "image/jpeg",
                [".jpeg"] = "image/jpeg",
                [".png"] = "image/png"
            };

        private static readonly Expression<Func<RequestFile, RequestFileDto>> FileProjection = file => new RequestFileDto
        {
            FileId = file.FileId,
            RequestId = file.RequestId,
            FileName = file.FileName,
            FileType = file.FileType,
            UploadedAt = file.UploadedAt
        };

        private readonly FactoryDbContext _context;
        private readonly ILocalFileStorage _fileStorage;
        private readonly LocalFileStorageOptions _storageOptions;
        private readonly ILogger<RequestFilesController> _logger;

        public RequestFilesController(
            FactoryDbContext context,
            ILocalFileStorage fileStorage,
            IOptions<LocalFileStorageOptions> storageOptions,
            ILogger<RequestFilesController> logger)
        {
            _context = context;
            _fileStorage = fileStorage;
            _storageOptions = storageOptions.Value;
            _logger = logger;
        }

        [HttpGet("api/ManufacturingRequests/{requestId:int}/files")]
        public async Task<ActionResult<IEnumerable<RequestFileDto>>> GetRequestFiles(int requestId)
        {
            var request = await GetAccessibleRequestAsync(requestId);
            if (request is null)
            {
                return NotFound();
            }

            var files = await _context.RequestFiles
                .Where(file => file.RequestId == requestId)
                .OrderBy(file => file.UploadedAt)
                .ThenBy(file => file.FileId)
                .Select(FileProjection)
                .ToListAsync();

            return Ok(files);
        }

        [HttpPost("api/ManufacturingRequests/{requestId:int}/files")]
        [Authorize(Roles = "Company")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(MaximumRequestSize)]
        public async Task<ActionResult<RequestFileDto>> UploadRequestFile(
            int requestId,
            [FromForm] IFormFile? file,
            CancellationToken cancellationToken)
        {
            if (!TryGetCurrentUserId(out var userId))
            {
                return Forbid();
            }

            var companyId = await GetCompanyIdForUserAsync(userId);
            if (companyId is null)
            {
                return Forbid();
            }

            var request = await _context.ManufacturingRequests
                .FirstOrDefaultAsync(item => item.RequestId == requestId);

            if (request is null)
            {
                return NotFound();
            }

            if (request.CompanyId != companyId.Value)
            {
                return Forbid();
            }

            if (file is null || file.Length == 0)
            {
                return BadRequest("A non-empty file is required.");
            }

            if (file.Length > _storageOptions.MaxFileSizeBytes)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge, "The file exceeds the 10 MB size limit.");
            }

            var originalFileName = Path.GetFileName(file.FileName.Replace('\\', '/')).Trim();
            if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Length > 255)
            {
                return BadRequest("The file name is required and cannot exceed 255 characters.");
            }

            var extension = Path.GetExtension(originalFileName);
            if (!SupportedTypes.TryGetValue(extension, out var expectedContentType))
            {
                return StatusCode(StatusCodes.Status415UnsupportedMediaType, "Only PDF, JPG, JPEG, and PNG files are allowed.");
            }

            if (!string.Equals(file.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
            {
                return StatusCode(StatusCodes.Status415UnsupportedMediaType, "The file content type does not match its extension.");
            }

            await using var input = file.OpenReadStream();
            if (!await HasExpectedSignatureAsync(input, extension, cancellationToken))
            {
                return StatusCode(StatusCodes.Status415UnsupportedMediaType, "The file content does not match an allowed file type.");
            }

            input.Position = 0;
            string storagePath;
            try
            {
                storagePath = await _fileStorage.SaveAsync(input, extension, cancellationToken);
            }
            catch (FileTooLargeException)
            {
                return StatusCode(StatusCodes.Status413PayloadTooLarge, "The file exceeds the 10 MB size limit.");
            }

            var requestFile = new RequestFile
            {
                RequestId = requestId,
                FileName = originalFileName,
                FilePath = storagePath,
                FileType = expectedContentType
            };

            _context.RequestFiles.Add(requestFile);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
            }
            catch
            {
                try
                {
                    await _fileStorage.DeleteIfExistsAsync(storagePath, CancellationToken.None);
                }
                catch (Exception cleanupException)
                {
                    _logger.LogError(cleanupException, "Could not remove a stored upload after metadata persistence failed.");
                }

                throw;
            }

            var result = new RequestFileDto
            {
                FileId = requestFile.FileId,
                RequestId = requestFile.RequestId,
                FileName = requestFile.FileName,
                FileType = requestFile.FileType,
                UploadedAt = requestFile.UploadedAt
            };

            return CreatedAtAction(nameof(DownloadFile), "RequestFiles", new { fileId = requestFile.FileId }, result);
        }

        [HttpGet("api/RequestFiles/{fileId:int}/download")]
        public async Task<IActionResult> DownloadFile(int fileId, CancellationToken cancellationToken)
        {
            var requestFile = await _context.RequestFiles
                .Include(file => file.Request)
                .ThenInclude(request => request.Company)
                .FirstOrDefaultAsync(file => file.FileId == fileId, cancellationToken);

            if (requestFile is null || !await CanAccessRequestAsync(requestFile.Request))
            {
                return NotFound();
            }

            var stream = await _fileStorage.OpenReadAsync(requestFile.FilePath, cancellationToken);
            if (stream is null)
            {
                return NotFound("The stored file is no longer available.");
            }

            var contentType = SupportedTypes.Values.Contains(requestFile.FileType ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                ? requestFile.FileType!
                : "application/octet-stream";

            return File(stream, contentType, requestFile.FileName);
        }

        [HttpDelete("api/RequestFiles/{fileId:int}")]
        [Authorize(Roles = "Admin,Company")]
        public async Task<IActionResult> DeleteRequestFile(int fileId, CancellationToken cancellationToken)
        {
            var requestFile = await _context.RequestFiles
                .Include(file => file.Request)
                .ThenInclude(request => request.Company)
                .FirstOrDefaultAsync(file => file.FileId == fileId, cancellationToken);

            if (requestFile is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && !await CanAccessRequestAsync(requestFile.Request))
            {
                return NotFound();
            }

            var storagePath = requestFile.FilePath;
            _context.RequestFiles.Remove(requestFile);
            await _context.SaveChangesAsync(cancellationToken);

            try
            {
                await _fileStorage.DeleteIfExistsAsync(storagePath, CancellationToken.None);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogError(exception, "Could not remove the physical file after its metadata was deleted.");
                return Problem("The file record was deleted, but storage cleanup could not be completed.");
            }

            return NoContent();
        }

        private async Task<ManufacturingRequest?> GetAccessibleRequestAsync(int requestId)
        {
            var request = await _context.ManufacturingRequests
                .Include(item => item.Company)
                .FirstOrDefaultAsync(item => item.RequestId == requestId);

            return request is not null && await CanAccessRequestAsync(request) ? request : null;
        }

        private async Task<bool> CanAccessRequestAsync(ManufacturingRequest request)
        {
            if (User.IsInRole("Admin"))
            {
                return true;
            }

            if (!TryGetCurrentUserId(out var userId))
            {
                return false;
            }

            if (User.IsInRole("Company"))
            {
                var companyId = await GetCompanyIdForUserAsync(userId);
                return companyId == request.CompanyId && request.Company.UserId == userId;
            }

            if (User.IsInRole("Factory"))
            {
                var factoryId = await GetFactoryIdForUserAsync(userId);
                if (factoryId is null)
                {
                    return false;
                }

                return request.Status == "Open" &&
                       !await _context.Orders.AnyAsync(order => order.RequestId == request.RequestId) &&
                       !await _context.Quotations.AnyAsync(quotation =>
                           quotation.RequestId == request.RequestId && quotation.FactoryId == factoryId.Value);
            }

            return false;
        }

        private Task<int?> GetCompanyIdForUserAsync(int userId)
        {
            return _context.Companies
                .Where(company => company.UserId == userId)
                .Select(company => (int?)company.CompanyId)
                .FirstOrDefaultAsync();
        }

        private Task<int?> GetFactoryIdForUserAsync(int userId)
        {
            return _context.Factories
                .Where(factory => factory.UserId == userId)
                .Select(factory => (int?)factory.FactoryId)
                .FirstOrDefaultAsync();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirst("UserId")?.Value, out userId);
        }

        private static async Task<bool> HasExpectedSignatureAsync(
            Stream stream,
            string extension,
            CancellationToken cancellationToken)
        {
            var header = new byte[8];
            var bytesRead = 0;
            while (bytesRead < header.Length)
            {
                var read = await stream.ReadAsync(header.AsMemory(bytesRead), cancellationToken);
                if (read == 0)
                {
                    break;
                }

                bytesRead += read;
            }

            return extension.ToLowerInvariant() switch
            {
                ".pdf" => bytesRead >= 5 && header.AsSpan(0, 5).SequenceEqual("%PDF-"u8),
                ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
                ".png" => bytesRead == 8 && header.AsSpan().SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }),
                _ => false
            };
        }
    }
}
