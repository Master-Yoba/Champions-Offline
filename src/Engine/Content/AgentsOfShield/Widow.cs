using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50064","50065","50066")]
internal sealed class Widow : CardScript
{
    public override void RecordVictory(GameEngine e,GameState s,string id) => s.Counters["widow-survivors"]=s.Zones[Zone.Minions].Count+s.Zones[Zone.SideSchemes].Count;
    internal static int Stage(GameState s) => s.Cards[s.Villain.CardId].DefinitionId switch
    {
        "50064" => 1, "50065" => 2, _ => 3
    };
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (Stage(s) > 1 && s.Phase == Phase.Mulligan) s.MainScheme.Threat += Stage(s)*GameEngine.PlayerCount(s);
        else if (Stage(s) > 1) e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,Stage(s)*GameEngine.PlayerCount(s)));
    }

    public override bool InterruptIncomingAttack(GameEngine e, GameState s, string id, Effect damage)
    {
        var attacker = s.Cards[damage.SourceId].Zone == Zone.Allies ? damage.SourceId : s.Player.IdentityId;
        var before = new List<Effect>();
        var after = new List<Effect>();
        var prepared = false;
        var prevented = false;
        if (e.SchemeTargets(s,id,ignoreCrisis:true).Contains(s.MainScheme.CardId))
        {
            e.RemoveMainSchemeThreat(s,id,1);
            if (e.TakeEncounter(s,Zone.EncounterDiscard) is { } card)
            {
                var code = s.Cards[card].DefinitionId;
                Emit(s,"Discard","Black Widow discarded "+e.DisplayName(s,card)+".",id,card);
                prepared = true;
                switch (code)
                {
                    case "50068": case "50070": e.AttachEncounterCard(s,card,id); break;
                    case "50069": before.Add(new(EffectKind.Chosen,id,card,Detail:"event")); break;
                    case "50071": after.Add(new(EffectKind.Chosen,id,card,Detail:"net",Cards:[attacker])); break;
                    case "50072": after.Add(new(EffectKind.Chosen,id,card,Detail:"commando")); break;
                    case "50073":
                        e.PutMinionIntoPlay(s,card);
                        damage = damage with {TargetId=card};
                        break;
                    case "50076":
                        prevented = true;
                        if (s.Setup.Difficulty == "expert")
                            before.Add(new(EffectKind.DamageFriendly,card,attacker,damage.Amount+s.Cards[damage.SourceId].Counters.GetValueOrDefault("event:damage")));
                        break;
                    case "50077":
                        before.AddRange(s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Select(c => new Effect(EffectKind.AddThreat,card,c,1)));
                        break;
                    case "50078":
                        before.AddRange(s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly,card,c,1)));
                        break;
                    case "50079": after.Add(new(EffectKind.Chosen,id,attacker,Detail:"stun")); break;
                    default:
                        prepared = false;
                        foreach (var goggles in s.Zones[Zone.Attachments].Where(c => s.Cards[c].DefinitionId == "50070").ToArray())
                        {
                            e.Discard(s,goggles);
                            prepared = prevented = true;
                        }
                        foreach (var defense in s.Zones[Zone.SideSchemes].Where(c => s.Cards[c].DefinitionId == "50074"))
                        {
                            prepared = true;
                            before.Add(new(EffectKind.DamageFriendly,defense,attacker,1));
                        }
                        break;
                }
            }
        }
        if (!prepared && s.Player.Form == Form.Hero)
            foreach (var gauntlet in s.Zones[Zone.Attachments].Where(c => s.Cards[c].DefinitionId == "50068"))
                after.Add(new(EffectKind.Chosen,id,gauntlet,Detail:"gauntlet"));
        if (prevented) damage = damage with {Amount = -s.Cards[damage.SourceId].Counters.GetValueOrDefault("event:damage")};
        e.Prepend(s,[..before,damage,..after]);
        return true;
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var target = effect.TargetId!;
        switch (effect.Detail)
        {
            case "event":
                var choices = s.Zones[Zone.Hand].Where(c => e.Definition(s,c).Type == "event" && e.Discardable(s,c))
                    .Select(c => (c,e.DisplayName(s,c),new List<Effect>{new(EffectKind.DiscardFromHand,effect.SourceId,c)})).ToList();
                if (choices.Count > 0) e.Pause(s,effect.SourceId,"Discard an event.",choices);
                break;
            case "net":
                if (GameEngine.FriendlyCharacters(s).Contains(effect.Cards![0])) e.AttachEncounterCard(s,target,effect.Cards[0]);
                break;
            case "commando": e.PutMinionIntoPlay(s,target); break;
            case "stun":
                if (GameEngine.FriendlyCharacters(s).Contains(target) && !e.HasKeyword(s,target,Keyword.Stalwart))
                    GameEngine.CharacterStatus(s,target).Stunned = 1;
                break;
            case "gauntlet":
                if (s.Zones[Zone.Attachments].Contains(target))
                    e.Pause(s,effect.SourceId,"Discard Black Widow's Gauntlet?",
                        [("discard","Discard",[new(EffectKind.Chosen,effect.SourceId,target,Detail:"discard")]),("pass","Pass",[])]);
                break;
            case "discard": e.Discard(s,target); break;
        }
    }
}

[Card("50067a","50067b")]
internal sealed class WidowsWeb : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.EscalationThreat ? Widow.Stage(s)-Math.Max(0,e.Definition(s,source).EscalationThreat) : 0;
    public override void SchemeSetup(GameEngine e, GameState s, string id) =>
        s.Cards[s.MainScheme.CardId].Counters[GameEngine.RevealAfterMulligan] = 1;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == GameEngine.RevealAfterMulligan)
        {
            e.Prepend(s,GameEngine.EachPlayerEffects(s,effect.SourceId,() => [new Effect(EffectKind.Chosen,effect.SourceId)]).ToArray());
            return;
        }
        if (effect.TargetId is { } chosen)
        {
            e.PutMinionIntoPlay(s,chosen);
            Shuffle(s,Zone.EncounterDeck,e.Rng);
            return;
        }
        var options = s.Zones[Zone.EncounterDeck].Where(c => e.Definition(s,c).Type == "minion").DistinctBy(c => s.Cards[c].DefinitionId)
            .Select(c => (c,e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,effect.SourceId,c)})).ToList();
        if (options.Count > 0) e.Pause(s,effect.SourceId,"Choose a minion to engage.",options);
    }
}

[Card("50068","50070","50071","50075")]
internal sealed class WidowTraps : CardScript
{
    static bool Net(GameState s, string id) => s.Cards[id].DefinitionId == "50071";
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) =>
        Net(s,id) ? s.Player.IdentityId : s.Villain.CardId;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].DefinitionId switch
        {
            "50068" when keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target => 1,
            "50075" when keyword == Keyword.Incite && source != target && s.Cards[target].OwnerId == "encounter" => 1,
            _ => 0
        };
    public override bool PreventsIdentityAttacking(GameState s, string id) => Net(s,id);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        Net(s,id) && s.Player.Form == Form.Hero && s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Any(c => s.Cards[c].Ready);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s,id,"Exhaust a character.",s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready)
            .Select(c => (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Exhaust(s,effect.TargetId!);
        e.Discard(s,effect.SourceId);
    }
}

[Card("50076","50077","50078","50079")]
internal sealed class WidowTreachery : CardScript
{
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "50076" && a.Attack && e.TakeEncounter(s,Zone.Boost) is { } boost) a.BoostIds.Add(boost);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "50076":
                if (s.Player.Form == Form.AlterEgo) e.SetForm(s,Form.Hero);
                e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"attack"));
                break;
            case "50077":
                s.Player.Status.Confused = 1;
                e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"scheme"));
                break;
            case "50078": HandleEffect(e,s,new(EffectKind.Chosen,id,Amount:1)); break;
            case "50079":
                var amount = s.Player.Status.Stunned > 0 ? 2 : 1;
                s.Player.Status.Stunned = 1;
                e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,amount));
                break;
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Amount > 3) return;
        var id = effect.SourceId;
        var used = effect.Cards ?? [];
        var options = s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Except(used)
            .Select(c => (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.DamageFriendly,id,c,effect.Amount),
                new(EffectKind.Chosen,id,Amount:effect.Amount+1,Cards:[..used,c])})).ToList();
        if (options.Count > 0) e.Pause(s,id,$"Deal {effect.Amount} damage to a character.",options);
    }
}

[Card("50069")]
internal sealed class VillainHook : CardScript
{
    public override bool CancelsAnyPlayedEvent => true;
}
