using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Economy;
using Mata.Contracts.Common;
using Mata.Contracts.Economy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/economy")]
[Authorize]
public sealed class EconomyController(
    IEconomyService economy,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("wallet")]
    public async Task<ActionResult<WalletDto>> GetWallet(CancellationToken ct) =>
        (await economy.GetWalletAsync(currentUser.PlayerId, ct)).ToActionResult(this);

    [HttpGet("wallet/transactions")]
    public async Task<ActionResult<PagedResult<WalletTransactionDto>>> GetLedger(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken ct = default) =>
        Ok(await economy.GetLedgerAsync(currentUser.PlayerId, page, pageSize, ct));

    [HttpGet("shops")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ShopListingDto>>> GetShopListings(
        [FromQuery] string? zoneId,
        [FromQuery] Guid? npcId,
        CancellationToken ct) =>
        Ok(await economy.GetShopListingsAsync(zoneId, npcId, ct));

    [HttpPost("purchase")]
    [EnableRateLimiting("economy")]
    public async Task<ActionResult<WalletDto>> Purchase([FromBody] PurchaseItemRequest request, CancellationToken ct) =>
        (await economy.PurchaseListingAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpPost("items/use")]
    public async Task<ActionResult<WalletDto>> UseItem([FromBody] UseInventoryItemRequest request, CancellationToken ct) =>
        (await economy.UseWorldItemAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpPost("transfer")]
    [EnableRateLimiting("economy")]
    public async Task<ActionResult<WalletDto>> Transfer([FromBody] TransferCreditsRequest request, CancellationToken ct) =>
        (await economy.TransferCreditsAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpPost("trades")]
    [EnableRateLimiting("economy")]
    public async Task<ActionResult<TradeDto>> CreateTrade([FromBody] CreateTradeRequest request, CancellationToken ct) =>
        (await economy.CreateTradeAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpPost("trades/{tradeId:guid}/accept")]
    [EnableRateLimiting("economy")]
    public async Task<ActionResult<TradeDto>> AcceptTrade(Guid tradeId, CancellationToken ct) =>
        (await economy.RespondTradeAsync(currentUser.PlayerId, tradeId, true, ct)).ToActionResult(this);

    [HttpPost("trades/{tradeId:guid}/decline")]
    public async Task<ActionResult<TradeDto>> DeclineTrade(Guid tradeId, CancellationToken ct) =>
        (await economy.RespondTradeAsync(currentUser.PlayerId, tradeId, false, ct)).ToActionResult(this);
}
