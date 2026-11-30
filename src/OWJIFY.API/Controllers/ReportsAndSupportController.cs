using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OWJIFY.Application.Common;
using OWJIFY.Application.DTOs.Reports;
using OWJIFY.Application.DTOs.Support;
using OWJIFY.Application.Interfaces.Services;

namespace OWJIFY.API.Controllers;

public class ReportsController : BaseApiController
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReportRequest request, CancellationToken cancellationToken)
    {
        var result = await _reportService.CreateReportAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(result, "Report submitted successfully. Our moderation team will review it.");
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyReports([FromQuery] PaginationParams pagination, CancellationToken cancellationToken)
    {
        var result = await _reportService.GetUserReportsAsync(CurrentUserId, pagination, cancellationToken);
        return OkResponse(result);
    }

    [Authorize(Roles = "Operator,Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ReportFilterParams filter, CancellationToken cancellationToken)
    {
        var result = await _reportService.GetAllReportsAsync(filter, cancellationToken);
        return OkResponse(result);
    }

    [Authorize(Roles = "Operator,Admin")]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var report = await _reportService.GetReportByIdAsync(id, cancellationToken);
        return OkResponse(report);
    }

    [Authorize(Roles = "Operator,Admin")]
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateReportStatusRequest request, CancellationToken cancellationToken)
    {
        var result = await _reportService.UpdateReportStatusAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(result, "Report status updated.");
    }
}

public class SupportController : BaseApiController
{
    private readonly ISupportTicketService _ticketService;

    public SupportController(ISupportTicketService ticketService)
    {
        _ticketService = ticketService;
    }

    [Authorize]
    [HttpPost("tickets")]
    public async Task<IActionResult> CreateTicket([FromBody] CreateSupportTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketService.CreateTicketAsync(CurrentUserId, request, cancellationToken);
        return OkResponse(ticket, "Support ticket created successfully.");
    }

    [Authorize]
    [HttpGet("tickets/my")]
    public async Task<IActionResult> GetMyTickets([FromQuery] TicketFilterParams filter, CancellationToken cancellationToken)
    {
        var tickets = await _ticketService.GetUserTicketsAsync(CurrentUserId, filter, cancellationToken);
        return OkResponse(tickets);
    }

    [Authorize(Roles = "Operator,Admin")]
    [HttpGet("tickets")]
    public async Task<IActionResult> GetAllTickets([FromQuery] TicketFilterParams filter, CancellationToken cancellationToken)
    {
        if (User.IsInRole("Admin"))
        {
            var tickets = await _ticketService.GetAllTicketsAsync(filter, cancellationToken);
            return OkResponse(tickets);
        }
        else
        {
            var tickets = await _ticketService.GetOperatorTicketsAsync(CurrentUserId, filter, cancellationToken);
            return OkResponse(tickets);
        }
    }

    [Authorize]
    [HttpGet("tickets/{id:guid}")]
    public async Task<IActionResult> GetTicketById(Guid id, CancellationToken cancellationToken)
    {
        var ticket = await _ticketService.GetTicketByIdAsync(CurrentUserId, id, cancellationToken);
        return OkResponse(ticket);
    }

    [Authorize]
    [HttpPost("tickets/{id:guid}/messages")]
    public async Task<IActionResult> AddMessage(Guid id, [FromBody] AddTicketMessageRequest request, CancellationToken cancellationToken)
    {
        var message = await _ticketService.AddMessageAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(message, "Message added to ticket.");
    }

    [Authorize]
    [HttpPatch("tickets/{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateTicketStatusRequest request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketService.UpdateTicketStatusAsync(CurrentUserId, id, request, cancellationToken);
        return OkResponse(ticket, "Ticket status updated.");
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("tickets/{id:guid}/assign")]
    public async Task<IActionResult> AssignTicket(Guid id, [FromBody] AssignTicketRequest request, CancellationToken cancellationToken)
    {
        var ticket = await _ticketService.AssignTicketAsync(id, request, cancellationToken);
        return OkResponse(ticket, "Ticket assigned successfully.");
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("tickets/{id:guid}/unassign")]
    public async Task<IActionResult> UnassignTicket(Guid id, CancellationToken cancellationToken)
    {
        var ticket = await _ticketService.UnassignTicketAsync(id, cancellationToken);
        return OkResponse(ticket, "Ticket unassigned successfully.");
    }

    [Authorize(Roles = "Operator,Admin")]
    [HttpDelete("tickets/{ticketId:guid}/messages/{messageId:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid ticketId, Guid messageId, CancellationToken cancellationToken)
    {
        await _ticketService.DeleteMessageAsync(CurrentUserId, ticketId, messageId, cancellationToken);
        return OkResponse("Ticket message deleted successfully.");
    }
}
