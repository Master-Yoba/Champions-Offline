using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45011","45012","45020","45021")]
internal sealed class BishopAllies : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Cards[id].DefinitionId != "45021" ||
        e.HasTrait(s,s.Player.IdentityId,"X-Force") || e.HasTrait(s,s.Player.IdentityId,"X-Men");

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId != id || !s.Zones[Zone.Allies].Contains(id)) yield break;
        switch (s.Cards[id].DefinitionId)
        {
            case "45011" when ev.Kind == EventKind.SchemeDefeated:
                yield return new(id,AbilityType.Response,Offer:("Cable: draw a card?","draw","Draw"),Effects:[new(EffectKind.Draw,id,Amount:1)]);
                break;
            case "45012" when ev.Kind == EventKind.AttackResolved && ev.Amount > 0 && !s.Cards[id].Ready && CanReady(s,id):
                yield return new(id,AbilityType.Response,Offer:("Ready X-23?","ready","Ready"),Effects:[new(EffectKind.Chosen,id,Detail:"ready")]);
                break;
            case "45020" when ev.Kind is EventKind.AttackResolved or EventKind.AllyThwarted:
                yield return new(id,AbilityType.Response,Offer:("Use Legion?","discard","Discard the top card"),Effects:[new(EffectKind.Chosen,id,Detail:"discard")]);
                break;
            case "45021" when ev.Kind == EventKind.CardEnteredPlay && e.EnemyTargets(s).Count > 0:
                yield return new(id,AbilityType.Response,Offer:("Use Marrow?","damage","Deal 2 damage"),Effects:[new(EffectKind.Target,id,Amount:2,Detail:"damage")]);
                break;
        }
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.Detail == "ready") { Ready(s,x.SourceId); return; }
        if (e.DiscardTopOfDeck(s,1).FirstOrDefault() is not {} card) return;
        var symbols = e.Definition(s,card).Resources.Select(r => r.Symbol).ToHashSet();
        var effects = new List<Effect>();
        if (symbols.Contains("Energy")) effects.Add(new(EffectKind.Target,x.SourceId,Amount:2,Detail:"damage"));
        if (symbols.Contains("Mental")) effects.Add(new(EffectKind.Target,x.SourceId,Amount:2,Detail:"scheme"));
        if (symbols.Contains("Physical") && e.HealTargets(s).Contains(x.SourceId)) effects.Add(new(EffectKind.Heal,x.SourceId,x.SourceId,2));
        e.Prepend(s,[.. effects]);
    }
}

[Card("45014","45015")]
internal sealed class AllySuit : CardScript
{
    static bool Sidekick(GameState s,string id) => s.Cards[id].DefinitionId == "45015";
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.AllyUpgradeTargets(s,id).Where(a => Sidekick(s,id)
            ? Controls(s,a) && e.Definition(s,a).SetCode == e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode
            : e.HasTrait(s,a,"X-Force") || e.HasTrait(s,a,"X-Men")).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        Sidekick(s,source) && stat == Stat.HitPoints && s.Cards[source].AttachedTo == target ? 2 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].AttachedTo is not {} ally || !Controls(s,id) || s.Cards[ally].Damage == 0) yield break;
        if (Sidekick(s,id))
        {
            if (ev.Kind == EventKind.Recovered && ev.SourceId == s.Player.IdentityId)
                yield return new(id,AbilityType.Response,Offer:("Heal your sidekick?","heal","Heal 2 damage"),Effects:[new(EffectKind.Heal,id,ally,2)]);
        }
        else if (ev.SourceId == ally && s.Zones[Zone.Hand].Count > 0 &&
            (ev.Kind == EventKind.SchemeDefeated || ev.Kind == EventKind.EnemyDefeated && e.Definition(s,ev.TargetId!).Type == "minion"))
            yield return new(id,AbilityType.Response,Offer:("Use Advanced Suit?","suit","Discard to heal"),Effects:[new(EffectKind.Chosen,id,Detail:"choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (s.Cards[x.SourceId].AttachedTo is not {} ally) return;
        if (x.TargetId is {} card)
        {
            Move(s,card,Zone.PlayerDiscard);
            if (e.HealTargets(s).Contains(ally)) e.Heal(s,ally,e.Definition(s,card).Resources.Sum(r => r.Amount));
        }
        else if (s.Zones[Zone.Hand].Count > 0)
            e.Pause(s,x.SourceId,"Discard a card to heal the attached ally.",s.Zones[Zone.Hand].Select(c =>
                (c,e.TargetName(s,c),new List<Effect> { new(EffectKind.Chosen,x.SourceId,c) })).ToList());
    }
}

[Card("45016")]
internal sealed class SideBySide : CardScript
{
    static string? Sidekick(GameState s) => s.Zones[Zone.Upgrades].Where(c => s.Cards[c].DefinitionId == "45015" && Controls(s,c))
        .Select(c => s.Cards[c].AttachedTo).FirstOrDefault(a => a != null && s.Zones[Zone.Allies].Contains(a) && !s.Cards[a].Ready && CanReady(s,a));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Sidekick(s) != null;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sidekick(s) is not {} ally) return;
        Ready(s,ally);
        Ready(s,s.Player.IdentityId);
        e.Pause(s,id,"Choose an effect for both characters.",[
            ("heal","Heal 1 damage from each",[new(EffectKind.Chosen,id,ally,Detail:"heal")]),
            ("boost","+1 THW and +1 ATK this phase",[new(EffectKind.Chosen,id,ally)])]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        foreach (var target in new[]{x.TargetId!,s.Player.IdentityId})
        {
            if (x.Detail == "heal")
            {
                if (e.HealTargets(s).Contains(target)) e.Heal(s,target,1);
                continue;
            }
            foreach (var stat in new[]{Stat.Attack,Stat.Thwart})
                GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,x.SourceId,1,Expiry.EndOfPhase,target,stat));
        }
    }
}

[Card("45017")]
internal sealed class SuitUp : CardScript
{
    // RR 1.8 errata: the upgrade can attach to an ally, independently of the ally found.
    static bool AllyUpgrade(CardDefinition d) => d.Type == "upgrade" &&
        System.Text.RegularExpressions.Regex.IsMatch(d.Text,@"\battach to (an? |any )[^.\n]*\b(ally|character)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Search(e,s,id,false);
    static void Search(GameEngine e, GameState s, string id, bool upgrade)
    {
        var step = upgrade ? "upgrade" : "ally";
        var options = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard])
            .Where(c => upgrade ? AllyUpgrade(e.Definition(s,c)) : e.Definition(s,c).Type == "ally")
            .Select(c => (c,e.TargetName(s,c),new List<Effect> { new(EffectKind.Chosen,id,c,Detail:step) })).ToList();
        options.Add(("skip","Skip",[new(EffectKind.Chosen,id,Detail:step)]));
        e.Pause(s,id,upgrade ? "Choose an upgrade that can attach to an ally." : "Choose an ally.",options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.TargetId is {} c) Move(s,c,Zone.Hand);
        if (x.Detail == "ally") Search(e,s,x.SourceId,true);
        else Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}
