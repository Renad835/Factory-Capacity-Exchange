
using factorycapacityexchange.Data;
using factorycapacityexchange.Models;
using factorycapacityexchange.Services;
using factorycapacityexchange.Options;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Microsoft.IdentityModel.Tokens;

namespace factorycapacityexchange
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var jwtIssuer = builder.Configuration["Jwt:Issuer"];
            var jwtAudience = builder.Configuration["Jwt:Audience"];
            var jwtSigningKey = builder.Configuration["Jwt:SigningKey"];

            if (string.IsNullOrWhiteSpace(jwtIssuer) ||
                string.IsNullOrWhiteSpace(jwtAudience) ||
                string.IsNullOrWhiteSpace(jwtSigningKey))
            {
                throw new InvalidOperationException(
                    "JWT configuration is incomplete. Set Jwt:Issuer, Jwt:Audience, and Jwt:SigningKey. " +
                    "Store the signing key in User Secrets or an environment variable.");
            }

            byte[] jwtSigningKeyBytes;
            try
            {
                jwtSigningKeyBytes = Convert.FromBase64String(jwtSigningKey);
            }
            catch (FormatException exception)
            {
                throw new InvalidOperationException(
                    "Jwt:SigningKey must be a Base64-encoded key containing at least 32 random bytes.",
                    exception);
            }

            if (jwtSigningKeyBytes.Length < 32)
            {
                throw new InvalidOperationException(
                    "Jwt:SigningKey must decode to at least 32 bytes for HMAC SHA-256.");
            }

            var signingKey = new SymmetricSecurityKey(jwtSigningKeyBytes);

            // Add services to the container.

            builder.Services.AddControllers();
            builder.Services.AddScoped<INotificationService, NotificationService>();
            builder.Services.Configure<LocalFileStorageOptions>(
                builder.Configuration.GetSection(LocalFileStorageOptions.SectionName));
            builder.Services.AddSingleton<ILocalFileStorage, LocalFileStorageService>();
            builder.Services.AddDbContext<FactoryDbContext>(options =>
                options.UseSqlServer(builder.Configuration.GetConnectionString("FactoryDatabase")));
            builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtIssuer,
                        ValidateAudience = true,
                        ValidAudience = jwtAudience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = signingKey,
                        ValidateLifetime = true,
                        RequireExpirationTime = true,
                        RequireSignedTokens = true,
                        ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                        ClockSkew = TimeSpan.Zero,
                        NameClaimType = "Name",
                        RoleClaimType = "Role"
                    };
                });
            builder.Services.AddAuthorization();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi(options =>
            {
                options.AddDocumentTransformer((document, context, cancellationToken) =>
                {
                    document.Components ??= new OpenApiComponents();
                    document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
                    {
                        ["Bearer"] = new OpenApiSecurityScheme
                        {
                            Type = SecuritySchemeType.Http,
                            Scheme = "bearer",
                            BearerFormat = "JWT",
                            In = ParameterLocation.Header,
                            Description = "Enter a JWT access token."
                        }
                    };

                    return Task.CompletedTask;
                });

                options.AddOperationTransformer((operation, context, cancellationToken) =>
                {
                    var endpointMetadata = context.Description.ActionDescriptor.EndpointMetadata;
                    var requiresAuthorization = endpointMetadata.OfType<IAuthorizeData>().Any();
                    var allowsAnonymous = endpointMetadata.OfType<IAllowAnonymous>().Any();

                    if (requiresAuthorization && !allowsAnonymous)
                    {
                        operation.Security ??= new List<OpenApiSecurityRequirement>();
                        operation.Security.Add(new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
                        });
                    }

                    return Task.CompletedTask;
                });
            });

            var app = builder.Build();

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/openapi/v1.json", "Factory Capacity Exchange API v1");
                });
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();


            app.MapControllers();

            app.Run();
        }
    }
}
