using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Community;
using Mata.Contracts.Common;
using Mata.Contracts.Community;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/communities")]
[Authorize]
public sealed class CommunitiesController(
    ICommunityService community,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PagedResult<CommunityDto>>> List(
        [FromQuery] string? query,
        [FromQuery] CommunityCategory? category,
        [FromQuery] string? zoneId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await community.ListCommunitiesAsync(query, category, zoneId, page, pageSize, ct));

    [HttpPost]
    public async Task<ActionResult<CommunityDto>> Create(
        [FromBody] CreateCommunityRequest request,
        CancellationToken ct) =>
        (await community.CreateCommunityAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpPost("{communityId:guid}/join")]
    public async Task<IActionResult> Join(Guid communityId, CancellationToken ct) =>
        (await community.JoinCommunityAsync(currentUser.PlayerId, communityId, ct)).ToActionResult(this);

    [HttpPost("{communityId:guid}/leave")]
    public async Task<IActionResult> Leave(Guid communityId, CancellationToken ct) =>
        (await community.LeaveCommunityAsync(currentUser.PlayerId, communityId, ct)).ToActionResult(this);

    [HttpGet("{communityId:guid}/members")]
    public async Task<ActionResult<IReadOnlyList<CommunityMemberDto>>> Members(Guid communityId, CancellationToken ct) =>
        Ok(await community.GetMembersAsync(communityId, ct));
}

[ApiController]
[Route("api/v1/messages")]
[Authorize]
public sealed class MessagesController(
    ICommunityService community,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("zones/{zoneId}/channel")]
    public async Task<ActionResult<ChatChannelDto>> GetZoneChannel(string zoneId, CancellationToken ct) =>
        (await community.GetOrCreateZoneChannelAsync(zoneId, ct)).ToActionResult(this);

    [HttpPost("direct")]
    [EnableRateLimiting("chat")]
    public async Task<ActionResult<ChatMessageDto>> SendDirect(
        [FromBody] SendDirectMessageRequest request,
        CancellationToken ct) =>
        (await community.SendDirectMessageAsync(currentUser.AccountId, currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpPost("channels/{channelId:guid}")]
    [EnableRateLimiting("chat")]
    public async Task<ActionResult<ChatMessageDto>> SendToChannel(
        Guid channelId,
        [FromBody] SendChannelMessageRequest request,
        CancellationToken ct) =>
        (await community.SendChannelMessageAsync(currentUser.AccountId, currentUser.PlayerId, channelId, request, ct)).ToActionResult(this);

    [HttpGet("channels/{channelId:guid}")]
    public async Task<ActionResult<PagedResult<ChatMessageDto>>> GetMessages(
        Guid channelId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default) =>
        (await community.GetChannelMessagesAsync(currentUser.PlayerId, channelId, page, pageSize, ct)).ToActionResult(this);
}
