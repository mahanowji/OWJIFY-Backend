using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using OWJIFY.Application.Common;

namespace OWJIFY.API.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    protected Guid CurrentUserId
    {
        get
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            if (Guid.TryParse(userIdStr, out var id))
                return id;
            return Guid.Empty;
        }
    }

    protected IActionResult OkResponse<T>(T data, string message = "Operation completed successfully")
    {
        return Ok(ApiResponse<T>.Succeeded(data, message));
    }

    protected IActionResult OkResponse(string message = "Operation completed successfully")
    {
        return Ok(ApiResponse.Succeeded(message));
    }
}
