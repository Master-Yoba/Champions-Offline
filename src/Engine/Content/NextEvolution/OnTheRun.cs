using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40103a","40103b","40104a","40104b","40108")]
internal sealed class Escape : CardScript
{
    internal static bool Marauder(GameEngine e, GameState s, string c) =>
        e.Definition(s, c).Type == "minion" && e.HasTrait(s, c, "Marauder");
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        Siege.Setup(e, s);
        var name = e.Definition(s, s.Villain.CardId).Name;
        foreach (var c in Siege.Deck(e, s).Concat(s.Zones[Zone.EncounterDeck].Where(c =>
            Marauder(e,s,c) && e.Definition(s,c).Name == name)).ToList()) Move(s,c,Zone.Removed);
        Move(s,s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="40105b"),Zone.Removed);
        e.AttachEncounterCard(s,s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="40105a"),s.Villain.CardId);
    }
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override bool? CompletionLoses(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id) =>
        e.EndGame(s,"Defeat","The Marauders escaped with Hope.");
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId == "40103b") s.Cards[id].Counters[GameEngine.RevealAfterMulligan] = 1;
        else if (s.MainScheme.CardId == id && !s.Cards[id].Counters.ContainsKey("searched"))
        {
            s.Cards[id].Counters["searched"] = 1;
            SearchAll(e,s,id,true);
        }
    }
    static void SearchAll(GameEngine e, GameState s, string id, bool second)
    {
        var effects = GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id,Detail:"search")]).ToList();
        if (second) effects.Add(new(EffectKind.Chosen,id,Detail:"tough"));
        e.Prepend(s,[..effects]);
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword)
    {
        if (s.MainScheme.CardId != source || keyword is not (Keyword.Guard or Keyword.Steady)) return 0;
        bool second = s.Cards[source].DefinitionId == "40104b";
        if (keyword == Keyword.Guard && !second) return 0;
        if (target == s.Villain.CardId) return second && keyword == Keyword.Steady && s.Setup.Difficulty == "expert" ? 1 : 0;
        return s.Zones[Zone.Minions].Contains(target) && Marauder(e,s,target) ? 1 : 0;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id && s.Cards[id].DefinitionId == "40108")
            yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.Chosen,id,Detail:"search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case GameEngine.RevealAfterMulligan: SearchAll(e,s,id,false); break;
            case "tough":
                foreach (var c in s.Zones[Zone.Minions].Where(c=>Marauder(e,s,c)).Append(s.Villain.CardId))
                    e.EnemyStatus(s,c).Tough = 1;
                break;
            case "put":
                e.PutMinionIntoPlay(s,effect.TargetId!);
                Shuffle(s,Zone.EncounterDeck,e.Rng);
                break;
            case "search":
                var pool = s.Zones[Zone.EncounterDeck].AsEnumerable();
                if (s.Cards[id].DefinitionId != "40103b") pool = pool.Concat(s.Zones[Zone.EncounterDiscard]);
                var options = pool.Where(c=>Marauder(e,s,c)).Select(c=>(c,e.Definition(s,c).Name,
                    new List<Effect>{ new(EffectKind.Chosen,id,c,Detail:"put") })).ToList();
                if (options.Count > 0) e.Pause(s,id,"Choose a Marauder minion to engage.",options);
                else Shuffle(s,Zone.EncounterDeck,e.Rng);
                break;
        }
    }
}

[Card("40105a","40105b")]
internal sealed class Captor : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Cards[source].AttachedTo == target && s.Cards[source].DefinitionId == "40105b"
            ? 6 * GameEngine.PlayerCount(s) : 0;
    internal static bool Flip(GameEngine e, GameState s, string villain)
    {
        var id = s.Zones[Zone.Attachments].FirstOrDefault(c=>s.Cards[c].AttachedTo==villain && s.Cards[c].DefinitionId=="40105a");
        if (id == null) return false;
        s.Cards[id] = s.Cards[id] with { DefinitionId = "40105b" };
        s.Villain.Health = s.Villain.MaxHealth = e.VillainHitPoints(s,villain);
        e.AdvanceMainSchemeStage(s);
        return true;
    }
}

[Card("40106")]
internal sealed class HiddenInTheClutter : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        new TitaniumExoskeleton().AttachmentTargets(e,s,id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.DamageWouldBeDealt && ev.Amount > 0 && s.Cards[id].AttachedTo == ev.TargetId)
            yield return new(id,AbilityType.ForcedInterrupt,Replaces:true,Resolve:()=>
            {
                s.Cards[id].Damage += ev.Amount;
                if (s.Cards[id].Damage >= 3 && s.Cards[id].Counters.TryAdd("triggered", 1))
                    e.Prepend(s,new Effect(EffectKind.Activate,ev.TargetId!,Detail:"attack"),new Effect(EffectKind.Chosen,id));
            });
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => e.Discard(s,effect.SourceId);
}

[Card("40107")]
internal sealed class FavoredWeapon : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var pool = e.EnemyTargets(s).Where(c=>e.HasTrait(s,c,"Marauder")).ToList();
        var preferred = pool.Where(c=>e.Definition(s,c).Name is "Greycrow" or "Harpoon").ToList();
        return preferred.Count > 0 ? preferred : pool.GroupBy(c=>e.Value(s,c,Stat.Attack)).OrderBy(g=>g.Key).FirstOrDefault()?.ToList() ?? [];
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>{ if (s.Activation is {} a) a.Overkill = a.Piercing = a.Ranged = true; });
    }
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && w.Detail == "undamaged" && w.SourceId == s.Cards[id].AttachedTo && s.Player.Form == Form.Hero;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s,id);
        return false;
    }
}

[Card("40109")]
internal sealed class PureForce : CardScript
{
    public override CardDefinition SchemeDefinition(GameEngine e, GameState s, CardDefinition card)
    {
        var names = s.Zones[Zone.Minions].Append(s.Villain.CardId).Select(c=>e.Definition(s,c).Name).ToHashSet();
        return card with { Crisis = names.Contains("Blockbuster") ? 1 : 0, Amplify = names.Contains("Chimera") ? 1 : 0 };
    }
}

[Card("40110","40111")]
internal sealed class MarauderTactics : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId == "40110")
        {
            var names = e.EnemyTargets(s).Select(c=>e.Definition(s,c).Name).ToHashSet();
            List<Effect> list = [new(EffectKind.Chosen,id,Detail:"exhaust")];
            if (names.Contains("Arclight")) list.Add(new(EffectKind.Chosen,id,Detail:"stun"));
            if (names.Contains("Riptide")) list.Add(new(EffectKind.IndirectDamage,id,Amount:3));
            if (names.Contains("Vertigo")) list.Add(new(EffectKind.Chosen,id,Detail:"confuse"));
            e.Prepend(s,[..list]);
            return;
        }
        var attack = s.Zones[Zone.Minions].Where(m=>GameEngine.EngagedWithYou(s,m) && Escape.Marauder(e,s,m))
            .Select(m=>new Effect(EffectKind.Activate,m,Detail:"normal")).ToList();
        List<(string,string,List<Effect>)> choices = [("discard","Discard 7 and engage a Marauder",[new(EffectKind.Chosen,id,Detail:"discard")])];
        if (attack.Count > 0) choices.Insert(0,("activate","Activate engaged Marauders",attack));
        e.Pause(s,id,"Choose a Tag Team effect.",choices);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "discard") { Affect(e,s,effect); return; }
        e.DiscardEncounterCards(s,7);
        if (s.Zones[Zone.EncounterDiscard].LastOrDefault(c=>Escape.Marauder(e,s,c)) is {} m) e.PutMinionIntoPlay(s,m);
    }
    internal static void Affect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} target)
        {
            if (effect.Detail == "exhaust") Exhaust(s,target);
            else if (effect.Detail == "stun") GameEngine.CharacterStatus(s,target).Stunned = 1;
            else GameEngine.CharacterStatus(s,target).Confused = 1;
            return;
        }
        var options = s.Zones[Zone.Allies].Where(c=>Controls(s,c)).Prepend(s.Player.IdentityId)
            .Where(c=>effect.Detail switch { "exhaust"=>s.Cards[c].Ready, "stun"=>GameEngine.CharacterStatus(s,c).Stunned==0,
                _=>GameEngine.CharacterStatus(s,c).Confused==0 })
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{effect with {TargetId=c}})).ToList();
        if (options.Count > 0) e.Pause(s,effect.SourceId,"Choose a character to "+effect.Detail+".",options);
    }
}
