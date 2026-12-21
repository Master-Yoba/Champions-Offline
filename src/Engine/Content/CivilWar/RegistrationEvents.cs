using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56070", "56071", "56101", "56102", "56103", "56104")]
internal sealed class RegistrationEvents : CardScript
{
    internal static void DiscardChoice(GameEngine e, GameState s, string id, params Zone[] zones)
    {
        var choices = zones.SelectMany(z => s.Zones[z]).Where(c => !e.Definition(s, c).Permanent)
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Choose a card to discard.", choices);
    }
    internal static void Threat(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes])
            .Select(c => new Effect(EffectKind.AddThreat, id, c, 2))]);

    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hero = s.Player.Form == Form.Hero;
        var leader = s.Villain.CardId;
        switch (s.Cards[id].DefinitionId)
        {
            case "56070" when !hero: DiscardChoice(e, s, id, Zone.Upgrades, Zone.Supports); break;
            case "56070":
                var damage = e.DiscardTopOfDeck(s, 4).SelectMany(c => e.Definition(s, c).Resources)
                    .Where(r => r.Symbol is "Energy" or "Wild").Sum(r => r.Amount);
                if (damage > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, damage));
                break;
            case "56071":
                e.Prepend(s, new Effect(EffectKind.Activate, leader, id, Detail: "normal"),
                    new(EffectKind.Chosen, id, Detail: hero ? "attack" : "scheme"));
                break;
            case "56101" when !hero: DiscardChoice(e, s, id, Zone.Allies, Zone.Supports); break;
            case "56102" when hero: Threat(e, s, id); break;
            case "56101" or "56102":
                e.Prepend(s, new Effect(EffectKind.Activate, leader, id, Detail: "normal"), new(EffectKind.Chosen, id));
                break;
            case "56103":
                var energy = EnergyChannel.Add(s, 1);
                if (energy > 0 && s.Villain.Health < s.Villain.MaxHealth) e.Heal(s, leader, energy);
                break;
        }
    }
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.Attack && s.Cards[id].DefinitionId == "56071" && IronMan.Tech(e, s, a.EnemyId) > 0) a.Piercing = true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "scheme" && IronMan.Tech(e, s, s.Villain.CardId) > 0) s.Player.Status.Confused = 1;
        if (effect.Detail == null) EnergyChannel.Add(s, 1);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => EnergyChannel.Add(s, 1);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => EnergyChannel.Add(s, 3));
    }
}
