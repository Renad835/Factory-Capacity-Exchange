using System;
using System.Collections.Generic;

namespace factorycapacityexchange.Models;

public partial class RequestFile
{
    public int FileId { get; set; }

    public int RequestId { get; set; }

    public string FileName { get; set; } = null!;

    public string FilePath { get; set; } = null!;

    public string? FileType { get; set; }

    public DateTime UploadedAt { get; set; }

    public virtual ManufacturingRequest Request { get; set; } = null!;
}
