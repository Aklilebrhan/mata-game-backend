using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Social;
using Mata.Contracts.Social;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/social")]
[Authorize]
public sealed class SocialController(
    ISocialService social,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("friends")]
    public async Task<ActionResult<IReadOnlyList<FriendDto>>> GetFriends(CancellationToken ct) =>
        Ok(await social.GetFriendsAsync(currentUser.PlayerId, ct));

    [HttpGet("friends/requests")]
    public async Task<ActionResult<IReadOnlyList<FriendRequestItemDto>>> GetRequests(
        [FromQuery] bool incoming = true,
        CancellationToken ct = default) =>
        Ok(await social.GetPendingRequestsAsync(currentUser.PlayerId, incoming, ct));

    [HttpPost("friends/requests")]
    public async Task<ActionResult<FriendRequestItemDto>> SendFriendRequest(
        [FromBody] SendFriendRequestDto request,
        CancellationToken ct) =>
        (await social.SendFriendRequestAsync(currentUser.PlayerId, request.TargetPlayerId, ct)).ToActionResult(this);

    [HttpPost("friends/requests/{friendshipId:guid}/accept")]
    public async Task<ActionResult<FriendRequestItemDto>> Accept(Guid friendshipId, CancellationToken ct) =>
        (await social.RespondFriendRequestAsync(currentUser.PlayerId, friendshipId, true, ct)).ToActionResult(this);

    [HttpPost("friends/requests/{friendshipId:guid}/decline")]
    public async Task<ActionResult<FriendRequestItemDto>> Decline(Guid friendshipId, CancellationToken ct) =>
        (await social.RespondFriendRequestAsync(currentUser.PlayerId, friendshipId, false, ct)).ToActionResult(this);

    [HttpDelete("friends/{friendPlayerId:guid}")]
    public async Task<IActionResult> RemoveFriend(Guid friendPlayerId, CancellationToken ct) =>
        (await social.RemoveFriendAsync(currentUser.PlayerId, friendPlayerId, ct)).ToActionResult(this);

    [HttpGet("blocks")]
    public async Task<ActionResult<IReadOnlyList<BlockedPlayerDto>>> GetBlocks(CancellationToken ct) =>
        Ok(await social.GetBlockedPlayersAsync(currentUser.PlayerId, ct));

    [HttpPost("blocks")]
    public async Task<IActionResult> Block([FromBody] BlockPlayerRequest request, CancellationToken ct) =>
        (await social.BlockPlayerAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpDelete("blocks/{targetPlayerId:guid}")]
    public async Task<IActionResult> Unblock(Guid targetPlayerId, CancellationToken ct) =>
        (await social.UnblockPlayerAsync(currentUser.PlayerId, targetPlayerId, ct)).ToActionResult(this);

    [HttpPost("follows/{targetPlayerId:guid}")]
    public async Task<IActionResult> Follow(Guid targetPlayerId, CancellationToken ct) =>
        (await social.FollowPlayerAsync(currentUser.PlayerId, targetPlayerId, ct)).ToActionResult(this);

    [HttpDelete("follows/{targetPlayerId:guid}")]
    public async Task<IActionResult> Unfollow(Guid targetPlayerId, CancellationToken ct) =>
        (await social.UnfollowPlayerAsync(currentUser.PlayerId, targetPlayerId, ct)).ToActionResult(this);
}
