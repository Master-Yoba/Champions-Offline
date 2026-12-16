using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40130")]
internal sealed class EncounterHope : CardScript
{
    internal static string? Find(GameState s) => GameEngine.FriendlyCharacters(s).FirstOrDefault(c=>s.Cards[c].DefinitionId=="40130");
    public override bool CanAttackTarget(GameEngine e, GameState s, string id, string target) =>
        Grasp.Find(s) == null || target == s.Villain.CardId;
    public override bool CanThwartTarget(GameEngine e, GameState s, string id, string target) =>
        Grasp.Find(s) is not {} grasp || target == grasp;
    public override bool FollowsFirstPlayer => true;
    public override bool IgnoresAllyLimit => true;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat)
    {
        if (source != target || stat is not (Stat.Attack or Stat.Thwart)) return 0;
        return GameEngine.OfCharacter(s,source,()=>
        {
            if (s.Player.Form == Form.Hero) return e.Value(s,s.Player.IdentityId,stat);
            var hero = e.Catalog.Definitions[e.Identity(s).HeroFace];
            return stat == Stat.Attack ? hero.Attack : hero.Thwart;
        });
    }
    public override void BeforeLeavingPlay(GameEngine e, GameState s, string id) =>
        e.EndGame(s,"Defeat","Hope Summers left play.");
}

[Card("40131")]
internal sealed class CaptiveHope : CardScript
{
    public override bool BlocksReadying(GameState s, string id, string target) => s.Cards[target].DefinitionId == "40130";
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (EncounterHope.Find(s) is {} ally && s.Cards[ally].Ready) Exhaust(s,ally);
    }
}

[Card("40118","40119","40120")]
internal sealed class Juggernaut : CardScript
{
    internal static int Momentum(GameState s) => s.Cards[s.Villain.CardId].Counters.GetValueOrDefault("momentum");
    internal static void Gain(GameState s) => s.Cards[s.Villain.CardId].Counters["momentum"] = Momentum(s)+1;
    internal static bool Cover(GameState s)
    {
        if (s.Zones[Zone.Attachments].FirstOrDefault(c=>s.Cards[c].DefinitionId=="40122b") is not {} id) return false;
        s.Cards[id] = s.Cards[id] with {DefinitionId="40122a"};
        s.Villain.Status.Confused = s.Villain.Status.Stunned = 0;
        return true;
    }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source==target && stat==Stat.Attack ? Momentum(s) : 0;
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId != "40120") Gain(s);
        else
        {
            var steam = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="40123");
            if (steam != null)
            {
                Move(s,steam,Zone.Resolving);
                e.Prepend(s,new Effect(EffectKind.RevealCard,steam),new Effect(EffectKind.Chosen,id));
                Shuffle(s,Zone.EncounterDeck,e.Rng);
                return;
            }
            Shuffle(s,Zone.EncounterDeck,e.Rng);
        }
        if (!Cover(s)) s.Villain.Status.Tough = 1;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!Cover(s)) s.Villain.Status.Tough = 1;
    }
}

[Card("40121a","40121b")]
internal sealed class Unstoppable : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var helmet = s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="40122a");
        Move(s,s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="40122b"),Zone.Removed);
        e.AttachEncounterCard(s,helmet,s.Villain.CardId);
    }
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override bool? CompletionLoses(GameEngine e, GameState s, string id) => false;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id)
    {
        s.MainScheme.Threat = 0;
        Juggernaut.Cover(s);
        Juggernaut.Gain(s);
        e.Prepend(s,[..GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Activate,s.Villain.CardId,Detail:"attack")])]);
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Incite && s.Setup.Difficulty == "expert" && s.Cards[target].DefinitionId == "40129" ? 1 : 0;
}

[Card("40122a","40122b")]
internal sealed class Helmet : CardScript
{
    static bool Covered(GameState s,string id) => s.Cards[id].DefinitionId == "40122a";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword is Keyword.Stalwart or Keyword.Overkill && Covered(s,source) && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e,s,id) && e.CanPaySame(s,3);
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && Covered(s,id);
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override string? AbilityRequiredSymbol => "Same";
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        s.Cards[s.Villain.CardId].Counters.Remove("momentum");
        s.Cards[id] = s.Cards[id] with { DefinitionId="40122b" };
    }
    public override int DamageIncreaseFromCard(GameEngine e, GameState s, string id, string target, string source) =>
        !Covered(s,id) && s.Cards[id].AttachedTo == target && s.Cards.ContainsKey(source) &&
        e.Definition(s,source).Resources.Any(r=>r.Symbol=="Mental") ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!Covered(s,id) && ev.Kind == EventKind.EnemySchemed && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{Juggernaut.Gain(s); Juggernaut.Cover(s);});
    }
}

[Card("40123")]
internal sealed class HeadOfSteam : CardScript
{
    public override bool RevealsOwnHost => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.AttachEncounterCard(s,id,s.Villain.CardId);
        Juggernaut.Gain(s);
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? Juggernaut.Momentum(s) : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>s.Cards[id].Counters["dealt"]=ev.Dealt);
    }
    public override int WindowCost(GameEngine e, GameState s, string id, InterruptWindow w) => s.Cards[id].Counters.GetValueOrDefault("dealt");
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EnemyAttackResolved && w.SourceId == s.Cards[id].AttachedTo && s.Player.Form == Form.Hero &&
        e.CanAfford(s,id,WindowCost(e,s,id,w));
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s,id);
        return false;
    }
}

[Card("40124")]
internal sealed class BuildingMomentum : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && w.SourceId == s.Villain.CardId && s.Player.Form == Form.Hero;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,id,1));
        return false;
    }
}

[Card("40125","40126","40127","40128","40129")]
internal sealed class Rampage : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var attack = e.Value(s,s.Villain.CardId,Stat.Attack);
        List<(string,string,List<Effect>)> choices = [];
        switch (s.Cards[id].DefinitionId)
        {
            case "40125":
            case "40126":
                choices.Add(("damage",$"Take {attack} damage",[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,attack)]));
                if (s.Cards[id].DefinitionId=="40126") choices.Add(("momentum","Place a momentum counter",[new(EffectKind.Chosen,id)]));
                else
                {
                    var top = s.Zones[Zone.Supports].Concat(s.Zones[Zone.Upgrades]).Where(c=>Controls(s,c))
                        .GroupBy(c=>e.Definition(s,c).Cost).OrderByDescending(g=>g.Key).FirstOrDefault();
                    if (top != null)
                        foreach (var c in top.Where(c=>e.CanLeavePlay(s,c)))
                            choices.Add((c,"Discard "+e.Definition(s,c).Name,[new(EffectKind.Discard,id,c)]));
                }
                break;
            case "40127":
                e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:attack,Detail:GameEngine.AmongPlayers));
                return;
            case "40128":
                if (s.Player.Form==Form.AlterEgo) { e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:2)); return; }
                var allies = GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone==Zone.Allies)
                    .GroupBy(c=>e.HitPoints(s,c)-s.Cards[c].Damage).OrderBy(g=>g.Key).FirstOrDefault();
                if (allies != null)
                    foreach (var c in allies)
                        choices.Add((c,"Attack "+e.TargetName(s,c),GameEngine.AsCharacterPlayer(s,c,
                            new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"attack",Cards:[c]))));
                break;
            default:
                if (Juggernaut.Cover(s)) Juggernaut.Gain(s);
                else e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,attack));
                return;
        }
        if (choices.Count==1) e.Prepend(s,[..choices[0].Item3]);
        else if (choices.Count>1) e.Pause(s,id,"Choose an effect.",choices);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "40126": s.Villain.Status.Tough = 1; break;
            case "40127": e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:1)); break;
            case "40128": e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"ally")); break;
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "ally") { Juggernaut.Gain(s); return; }
        var options = s.Zones[Zone.Allies].Where(c=>Controls(s,c)).Select(c=>(c,e.TargetName(s,c),
            new List<Effect>{ new(EffectKind.DamageFriendly,effect.SourceId,c,1) })).ToList();
        if (options.Count > 0) e.Pause(s,effect.SourceId,"Choose an ally to damage.",options);
    }
}
