using System;

namespace OWJIFY.Application.DTOs.Files;

public class FileUploadResultDto
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileUrl { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
}

public class SubmitVerificationRequest
{
    public string DocumentType { get; set; } = string.Empty; // NationalId, BusinessLicense, Certificate
    public string DocumentUrl { get; set; } = string.Empty;
}
