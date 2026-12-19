namespace MarvelChampions.Local.Engine.Content.Jubilee;

[Card("47025")]
internal sealed class NaughtyChildren : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var types = s.Zones[Zone.Hand].SelectMany(c => e.Definition(s, c).Resources)
            .Select(r => r.Symbol).Distinct().Count();
        if (types > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, types));
    }
}

[Card("47026")]
internal sealed class BattleSuit : CardScript
{
    public override bool RevealsOwnHost => true;

    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Where(m => !GameEngine.Script(s, m).RefusesAttachments)
            .GroupBy(m => e.HitPoints(s, m) - s.Cards[m].Damage)
            .OrderBy(g => g.Key).FirstOrDefault()?.ToList() ?? [];

    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hosts = AttachmentTargets(e, s, id);
        if (hosts.Count == 0) e.Surge(s, id);
        else if (hosts.Count == 1) e.AttachEncounterCard(s, id, hosts[0]);
        else e.Pause(s, id, "Choose a minion with the fewest remaining hit points.",
            hosts.Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m) })).ToList());
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.AttachEncounterCard(s, effect.SourceId, effect.TargetId!);

    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Cards[source].AttachedTo == target ? 3 : 0;

    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Cards[source].AttachedTo == target ? ["Aerial"] : [];
}

[Card("47023")]
internal sealed class Grounded : CardScript
{
    public override bool BlocksHeroChange => true;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => CanUseAbility(e,s,id);
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Operations.Move(s,id,Zone.Supports);
        e.EntersPlay(s,id);
        if (s.Player.Form == Form.Hero) e.SetForm(s,Form.AlterEgo);
    }
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string AbilityRequiredSymbol => "Same";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && !s.TurnUses.ContainsKey("change-form") && e.CanAfford(s,id,2);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Spend two resources of the same type to change to hero form.";
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Operations.UseLimit(s.TurnUses,"change-form");
        e.SetForm(s,Form.Hero);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardPlayed && ev.SourceId != null && e.Definition(s,ev.SourceId) is {Type:"event", SetCode:"jubilee"})
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Operations.Move(s,effect.SourceId,Zone.Removed);
}

[Card("47024")]
internal sealed class Nanny : CardScript
{
    public override void AfterAttacking(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Zones[Zone.Allies].Count == 0) return;
        var child = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c=>s.Cards[c].DefinitionId=="47027");
        if (child != null) e.Prepend(s,new Effect(EffectKind.RevealCard,child));
        Operations.Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("47027")]
internal sealed class LostChild : CardScript
{
    public override bool RevealsOwnHost => true;
    public override CardDefinition MinionDefinition(CardDefinition printed) => printed with
    {
        Type="minion", Traits=["Regressed"], Text="", Scheme=printed.Thwart, Thwart=0, Printed=null,
        Resources=[], AttackConsequence=0, ThwartConsequence=0, Cost=0
    };
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var allies = GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone == Zone.Allies)
            .GroupBy(c=>e.Definition(s,c).Cost).OrderByDescending(g=>g.Key).FirstOrDefault()?.ToList() ?? [];
        if (allies.Count == 0) { e.Surge(s,id); return; }
        var options = allies.Select(c=>(c,e.TargetName(s,c),GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.Chosen,id,c)))).ToList();
        if (options.Count == 1) e.Prepend(s,[..options[0].Item3]);
        else e.Pause(s,id,"Choose an ally with the highest cost.",options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var ally = effect.TargetId!;
        Operations.Move(s,ally,Zone.Minions);
        Operations.Move(s,effect.SourceId,Zone.Attachments);
        s.Cards[effect.SourceId].AttachedTo = ally;
        s.Cards[ally].MinionSourceId = effect.SourceId;
    }
}
