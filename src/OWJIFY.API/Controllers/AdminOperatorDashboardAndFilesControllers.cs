using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using OWJIFY.Application.Common;
using OWJIFY.Application.DTOs.Admin;
using OWJIFY.Application.DTOs.Reports;
using OWJIFY.Application.DTOs.Support;
using OWJIFY.Application.Interfaces.Services;
using OWJIFY.Domain.Enums;

namespace OWJIFY.API.Controllers;

public class DashboardController : BaseApiController
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [Authorize(Roles = "Customer,Admin")]
    [HttpGet("customer")]
    public async Task<IActionResult> GetCustomerDashboard(CancellationToken cancellationToken)
    {
        var data = await _dashboardService.GetCustomerDashboardAsync(CurrentUserId, cancellationToken);
        return OkResponse(data);
    }

    [Authorize(Roles = "Professional,Admin")]
    [HttpGet("professional")]
    public async Task<IActionResult> GetProfessionalDashboard(CancellationToken cancellationToken)
    {
        var data = await _dashboardService.GetProfessionalDashboardAsync(CurrentUserId, cancellationToken);
        return OkResponse(data);
    }

    [Authorize(Roles = "Operator,Admin")]
    [HttpGet("operator")]
    public async Task<IActionResult> GetOperatorDashboard(CancellationToken cancellationToken)
    {
        var data = await _dashboardService.GetOperatorDashboardAsync(cancellationToken);
        return OkResponse(data);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("admin")]
    public async Task<IActionResult> GetAdminDashboard(CancellationToken cancellationToken)
    {
        var data = await _dashboardService.GetAdminDashboardAsync(cancellationToken);
        return OkResponse(data);
    }
}

[Authorize(Roles = "Admin")]
public class AdminController : BaseApiController
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        [FromQuery] string? searchTerm,
        [FromQuery] UserRole? role,
        [FromQuery] bool? isActive,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        var pagination = new PaginationParams { PageNumber = pageNumber, PageSize = pageSize };
        var users = await _adminService.GetUsersAsync(searchTerm, role, isActive, pagination, cancellationToken);
        return OkResponse(users);
    }

    [HttpPatch("users/{id:guid}/role")]
    public async Task<IActionResult> UpdateUserRole(Guid id, [FromBody] UpdateUserRoleRequest request, CancellationToken cancellationToken)
    {
        await _adminService.UpdateUserRoleAsync(id, request, cancellationToken);
        return OkResponse("User role updated successfully.");
    }

    [HttpPatch("users/{id:guid}/status")]
    public async Task<IActionResult> UpdateUserStatus(Guid id, [FromBody] UpdateUserStatusRequest request, CancellationToken cancellationToken)
    {
        await _adminService.UpdateUserStatusAsync(id, request, cancellationToken);
        return OkResponse("User status updated successfully.");
    }

    [HttpGet("verifications")]
    public async Task<IActionResult> GetVerifications([FromQuery] VerificationStatus? status, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var verifs = await _adminService.GetVerificationsAsync(status, pagination, cancellationToken);
        return OkResponse(verifs);
    }

    [HttpPatch("verifications/{id:guid}")]
    public async Task<IActionResult> ReviewVerification(Guid id, [FromBody] ReviewVerificationRequest request, CancellationToken cancellationToken)
    {
        var verif = await _adminService.ReviewVerificationAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(verif, "Verification status updated.");
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs([FromQuery] Guid? userId, [FromQuery] string? entityName, [FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var logs = await _adminService.GetAuditLogsAsync(userId, entityName, pagination, cancellationToken);
        return OkResponse(logs);
    }

    [HttpGet("settings")]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken)
    {
        var settings = await _adminService.GetSettingsAsync(cancellationToken);
        return OkResponse(settings);
    }

    [HttpPut("settings/{key}")]
    public async Task<IActionResult> UpdateSetting(string key, [FromBody] UpdatePlatformSettingRequest request, CancellationToken cancellationToken)
    {
        var setting = await _adminService.UpdateSettingAsync(key, request, cancellationToken);
        return OkResponse(setting, "Setting updated successfully.");
    }
}

[Authorize(Roles = "Operator,Admin")]
public class OperatorController : BaseApiController
{
    private readonly IDashboardService _dashboardService;
    private readonly ISupportTicketService _ticketService;
    private readonly IReportService _reportService;

    public OperatorController(
        IDashboardService dashboardService,
        ISupportTicketService ticketService,
        IReportService reportService)
    {
        _dashboardService = dashboardService;
        _ticketService = ticketService;
        _reportService = reportService;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var stats = await _dashboardService.GetOperatorDashboardAsync(cancellationToken);
        return OkResponse(stats);
    }

    [HttpGet("tickets")]
    public async Task<IActionResult> GetTickets([FromQuery] TicketFilterParams filter, CancellationToken cancellationToken)
    {
        var tickets = await _ticketService.GetAllTicketsAsync(filter, cancellationToken);
        return OkResponse(tickets);
    }

    [HttpGet("reports")]
    public async Task<IActionResult> GetReports([FromQuery] ReportFilterParams filter, CancellationToken cancellationToken)
    {
        var reports = await _reportService.GetAllReportsAsync(filter, cancellationToken);
        return OkResponse(reports);
    }
}

public class FilesController : BaseApiController
{
    private readonly IFileStorageService _fileStorageService;

    public FilesController(IFileStorageService fileStorageService)
    {
        _fileStorageService = fileStorageService;
    }

    [Authorize]
    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> UploadFile(
        [FromForm] IFormFile file,
        [FromForm] string? category,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
            return BadRequest(ApiResponse.Failed("No file was uploaded."));

        using var stream = file.OpenReadStream();
        var result = await _fileStorageService.SaveFileAsync(
            stream,
            file.FileName,
            file.ContentType,
            category ?? "general",
            CurrentUserId,
            cancellationToken);

        return OkResponse(result, "File uploaded successfully.");
    }

    [Authorize]
    [HttpDelete]
    public async Task<IActionResult> DeleteFile([FromQuery] string fileUrl, CancellationToken cancellationToken)
    {
        await _fileStorageService.DeleteFileAsync(fileUrl, cancellationToken);
        return OkResponse("File deleted successfully.");
    }
}
