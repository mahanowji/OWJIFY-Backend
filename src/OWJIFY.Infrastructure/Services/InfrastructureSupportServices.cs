using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MimeKit;
using OWJIFY.Application.Common.Exceptions;
using OWJIFY.Application.DTOs.Files;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Entities;
using OWJIFY.Infrastructure.Data;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace OWJIFY.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly ApplicationDbContext _context;
    private readonly string _uploadBasePath;
    private readonly ILogger<LocalFileStorageService> _logger;

    private static readonly string[] AllowedExtensions = new[]
    {
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".pdf", ".doc", ".docx", ".zip"
    };

    private const long MaxFileSizeInBytes = 15 * 1024 * 1024; // 15MB

    public LocalFileStorageService(ApplicationDbContext context, IConfiguration configuration, ILogger<LocalFileStorageService> logger)
    {
        _context = context;
        _logger = logger;
        _uploadBasePath = configuration["FileStorage:BasePath"] ?? Path.Combine(Directory.GetCurrentDirectory(), "uploads");

        if (!Directory.Exists(_uploadBasePath))
        {
            Directory.CreateDirectory(_uploadBasePath);
        }
    }

    public async Task<FileUploadResultDto> SaveFileAsync(
        Stream stream, string fileName, string contentType, string category, Guid? userId = null, CancellationToken cancellationToken = default)
    {
        if (stream == null || stream.Length == 0)
            throw new BadRequestException("Uploaded file is empty.");

        if (stream.Length > MaxFileSizeInBytes)
            throw new BadRequestException($"File size exceeds the limit of {MaxFileSizeInBytes / (1024 * 1024)}MB.");

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
            throw new BadRequestException($"File extension '{ext}' is not permitted.");

        var safeCategory = string.IsNullOrWhiteSpace(category) ? "general" : category.Trim().ToLower();
        var categoryDir = Path.Combine(_uploadBasePath, safeCategory);
        if (!Directory.Exists(categoryDir))
        {
            Directory.CreateDirectory(categoryDir);
        }

        var uniqueName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(categoryDir, uniqueName);

        // Path traversal protection check
        if (!Path.GetFullPath(fullPath).StartsWith(Path.GetFullPath(_uploadBasePath)))
        {
            throw new BadRequestException("Security violation: invalid file destination path.");
        }

        using (var fileStream = new FileStream(fullPath, FileMode.Create))
        {
            await stream.CopyToAsync(fileStream, cancellationToken);
        }

        var relativeUrl = $"/uploads/{safeCategory}/{uniqueName}";

        var record = new FileRecord
        {
            FileName = Path.GetFileName(fileName),
            StoredFileName = uniqueName,
            FilePath = fullPath,
            ContentType = contentType,
            FileSize = stream.Length,
            UploadedByUserId = userId,
            FileCategory = safeCategory,
            CreatedAt = DateTime.UtcNow
        };

        _context.FileRecords.Add(record);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("File saved successfully: {FileName} as {StoredFileName} in category {Category}", fileName, uniqueName, safeCategory);

        return new FileUploadResultDto
        {
            Id = record.Id,
            FileName = record.FileName,
            FileUrl = relativeUrl,
            ContentType = record.ContentType,
            FileSize = record.FileSize
        };
    }

    public Task DeleteFileAsync(string fileUrl, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(fileUrl)) return Task.CompletedTask;

            var cleanUrl = fileUrl.TrimStart('/');
            var physicalPath = Path.Combine(Directory.GetCurrentDirectory(), cleanUrl);

            if (File.Exists(physicalPath))
            {
                File.Delete(physicalPath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete file at {FileUrl}", fileUrl);
        }

        return Task.CompletedTask;
    }
}

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(
        IConfiguration configuration,
        ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendEmailConfirmationAsync(
        string to,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        var settings = _configuration.GetSection("EmailSettings");

        var email = new MimeMessage();

        email.From.Add(new MailboxAddress(
            settings["SenderName"],
            settings["SenderEmail"]));


        var username = settings["Username"];
        var password = settings["Password"];

        _logger.LogInformation("SMTP Username: {Username}", username);
        _logger.LogInformation("SMTP Password Length: {Length}", password?.Length ?? 0);

        email.To.Add(MailboxAddress.Parse(to));
        email.Subject = subject;

        email.Body = new TextPart("plain")
        {
            Text = body
        };

        using var smtpClient = new MailKit.Net.Smtp.SmtpClient();

        try
        {
            await smtpClient.ConnectAsync(
                settings["SmtpServer"],
                int.Parse(settings["SmtpPort"]!),
                SecureSocketOptions.SslOnConnect,
                cancellationToken);

            await smtpClient.AuthenticateAsync(
                settings["Username"],
                settings["Password"],
                cancellationToken);

            await smtpClient.SendAsync(email, cancellationToken);

            await smtpClient.DisconnectAsync(true, cancellationToken);

            _logger.LogInformation("Email sent successfully to {To}", to);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}", to);
            throw;
        }
    }
}

public class AuditLogService : IAuditLogService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<AuditLogService> _logger;

    public AuditLogService(ApplicationDbContext context, ILogger<AuditLogService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogAsync(
        Guid? userId, string? userEmail, string action, string entityName, string entityId, string? changes = null, string? ipAddress = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var log = new AuditLog
            {
                UserId = userId,
                UserEmail = userEmail,
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                Changes = changes,
                IpAddress = ipAddress,
                Timestamp = DateTime.UtcNow
            };

            _context.AuditLogs.Add(log);
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to persist audit log for Action: {Action}, Entity: {EntityName}", action, entityName);
        }
    }
}
