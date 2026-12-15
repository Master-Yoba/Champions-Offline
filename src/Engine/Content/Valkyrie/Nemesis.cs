using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Valkyrie;

// Valkyrie's obligation and nemesis set (MC25). Enchantress, Beguiled and Seduced reprint The Mad Titan's Shadow's cards
// and share their scripts (MadTitansShadow/Loki.cs).

// Trouble in Otherworld (obligation). Give to the Brunnhilde player. It stays in her play area: Valkyrie cannot attack the
// enemy with Death-Glow attached. Alter-Ego Action: spend [energy][mental] resources → remove it from the game.
[Card("25028")]
internal sealed class TroubleInOtherworld : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports); s.Cards[id].Ready = true; e.EntersPlay(s, id);
        Emit(s, "Obligation", "Trouble in Otherworld stays in your play area: Valkyrie cannot attack the enemy with Death-Glow attached.", id);
    }
    public override bool PreventsIdentityAttack(GameEngine e, GameState s, string source, string target) =>
        s.Zones[Zone.Supports].Contains(source) && DeathGlow.IsValkyrie(s, s.Player.IdentityId) && DeathGlow.On(s, target);
    const string Symbols = "Energy,Mental";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && e.CanPaySymbols(s, Symbols.Split(','));
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string? AbilityRequiredSymbol => Symbols;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Removed);
        Emit(s, "Obligation", "Trouble in Otherworld is removed from the game.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend [energy][mental] → remove Trouble in Otherworld from the game";
}
// Powerful Enchantments (side scheme). Hinder 1 per player (the keyword). Players cannot discard attachments that are attached
// to friendly characters: the actions of encounter attachments on an identity or ally (Seduced, All Tied Up) are unavailable.
[Card("25030")]
internal sealed class PowerfulEnchantments : CardScript
{
    public override bool BlocksAttachmentDiscard(GameEngine e, GameState s, string source, string attachment) => s.Zones[Zone.SideSchemes].Contains(source);
}
