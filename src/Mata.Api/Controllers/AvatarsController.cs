using Mata.Api.Common;
using Mata.Application.Abstractions.Security;
using Mata.Application.Avatars;
using Mata.Contracts.Avatars;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mata.Api.Controllers;

[ApiController]
[Route("api/v1/avatars")]
[Authorize]
public sealed class AvatarsController(
    IAvatarService avatars,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("me")]
    public async Task<ActionResult<PlayerAvatarLoadoutDto>> GetMyLoadout(CancellationToken ct) =>
        (await avatars.GetLoadoutAsync(currentUser.PlayerId, ct)).ToActionResult(this);

    [HttpGet("{playerId:guid}")]
    public async Task<ActionResult<PlayerAvatarLoadoutDto>> GetPlayerLoadout(Guid playerId, CancellationToken ct) =>
        (await avatars.GetLoadoutAsync(playerId, ct)).ToActionResult(this);

    [HttpPut("me/customization")]
    public async Task<ActionResult<AvatarCustomizationDto>> UpdateCustomization(
        [FromBody] UpdateAvatarCustomizationRequest request,
        CancellationToken ct) =>
        (await avatars.UpdateCustomizationAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpGet("clothing-catalog")]
    [AllowAnonymous]
    public async Task<ActionResult<IReadOnlyList<ClothingItemDto>>> GetClothingCatalog(
        [FromQuery] ClothingCategory? category,
        [FromQuery] EquipmentSlot? slot,
        [FromQuery] ItemRarity? rarity,
        CancellationToken ct) =>
        Ok(await avatars.GetClothingCatalogAsync(category, slot, rarity, ct));

    [HttpGet("me/inventory")]
    public async Task<ActionResult<IReadOnlyList<PlayerInventoryItemDto>>> GetMyInventory(
        [FromQuery] InventoryItemKind? kind,
        CancellationToken ct) =>
        Ok(await avatars.GetInventoryAsync(currentUser.PlayerId, kind, ct));

    [HttpPost("me/equip")]
    public async Task<ActionResult<PlayerAvatarLoadoutDto>> EquipClothing(
        [FromBody] EquipClothingRequest request,
        CancellationToken ct) =>
        (await avatars.EquipClothingItemAsync(currentUser.PlayerId, request, ct)).ToActionResult(this);

    [HttpDelete("me/equip/{slot}")]
    public async Task<ActionResult<PlayerAvatarLoadoutDto>> UnequipSlot(
        EquipmentSlot slot,
        CancellationToken ct) =>
        (await avatars.UnequipSlotAsync(currentUser.PlayerId, slot, ct)).ToActionResult(this);
}
