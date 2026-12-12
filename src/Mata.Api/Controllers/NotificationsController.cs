using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Notifications;
using Mata.Contracts.Common;
using Mata.Contracts.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/notifications")]
[Authorize]
public sealed class NotificationsController(
    INotificationService notifications,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<NotificationDto>>> GetNotifications(
        [FromQuery] bool unreadOnly = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 30,
        CancellationToken ct = default) =>
        Ok(await notifications.GetNotificationsAsync(currentUser.PlayerId, unreadOnly, page, pageSize, ct));

    [HttpGet("unread-count")]
    public async Task<ActionResult<object>> UnreadCount(CancellationToken ct) =>
        Ok(new { unreadCount = await notifications.GetUnreadCountAsync(currentUser.PlayerId, ct) });

    [HttpPost("{notificationId:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid notificationId, CancellationToken ct) =>
        (await notifications.MarkAsReadAsync(currentUser.PlayerId, notificationId, ct)).ToActionResult(this);

    [HttpPost("read-all")]
    public async Task<ActionResult<object>> MarkAllRead(CancellationToken ct) =>
        Ok(new { markedRead = await notifications.MarkAllAsReadAsync(currentUser.PlayerId, ct) });

    [HttpGet("preferences")]
    public async Task<ActionResult<NotificationPreferencesDto>> GetPreferences(CancellationToken ct) =>
        Ok(await notifications.GetPreferencesAsync(currentUser.PlayerId, ct));

    [HttpPut("preferences")]
    public async Task<ActionResult<NotificationPreferencesDto>> UpdatePreferences(
        [FromBody] NotificationPreferencesDto request,
        CancellationToken ct) =>
        Ok(await notifications.UpdatePreferencesAsync(currentUser.PlayerId, request, ct));
}
