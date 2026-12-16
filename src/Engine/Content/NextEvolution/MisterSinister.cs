using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40139a","40139b","40140a","40140b","40141a","40141b","40142a","40142b","40143a","40143b")]
internal sealed class Experiment : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId == "40139b")
        {
            var stages = s.Zones[Zone.MainSchemeDeck];
            Move(s,stages[e.Rng.Next(s.Random,3)],Zone.Removed);
            if (e.Rng.Next(s.Random,2)==1) (stages[0],stages[1])=(stages[1],stages[0]);
            e.AdvanceMainSchemeStage(s);
            return;
        }
        // Both faces receive the instance of the B side. Resolve the printed effect once.
        if (!s.Cards[id].Counters.TryAdd("revealed",1)) return;
        var set = s.Cards[id].DefinitionId switch
        {
            "40140b"=>"flight", "40141b"=>"super_strength", "40142b"=>"telepathy", _=>null
        };
        if (set == null) { GameEngine.EachPlayer(s,id,()=>e.DealEncounter(s)); return; }
        foreach (var c in s.Zones[Zone.SetAside].Where(c=>e.Definition(s,c).SetCode==set).ToArray())
        {
            if (e.Definition(s,c).Rules.Has(Keyword.Setup)) e.AttachEncounterCard(s,c,s.Villain.CardId);
            else Move(s,c,Zone.EncounterDeck);
        }
        Shuffle(s,Zone.EncounterDeck,e.Rng);
        Emit(s,"Experiment",e.Definition(s,id).Name+" revealed.",id);
    }
    public override string? ForcedAttackTarget(GameEngine e, GameState s, string source, string enemy) =>
        s.Cards[source].DefinitionId=="40143b" && enemy==s.Villain.CardId ? EncounterHope.Find(s) : null;
}

[Card("40136","40137","40138")]
internal sealed class MisterSinister : CardScript
{
    static int Level(GameState s,string id) => s.Cards[id].DefinitionId switch { "40136"=>1,"40137"=>2,_=>3 };
    static int StatusCount(GameState s) => s.Villain.Status.StunnedTimes+s.Villain.Status.ConfusedTimes+s.Villain.Status.ToughTimes;
    internal static int Powers(GameEngine e, GameState s) =>
        s.Zones[Zone.Attachments].Count(c=>s.Cards[c].AttachedTo==s.Villain.CardId && e.HasTrait(s,c,"Superpower"));
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        s.Cards[id].Counters["statuses"] = StatusCount(s);
        int level = Level(s,id);
        if (level == 1) return;
        var amount = (level - (Powers(e,s)>=2 ? 1 : 0))*GameEngine.PlayerCount(s);
        if (s.Phase == Phase.Mulligan)
        {
            s.MainScheme.Threat += amount;
            Emit(s,"Threat","Mister Sinister adds threat.",id,s.MainScheme.CardId,amount);
        }
        else e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,amount));
    }
    public override void SweepStatuses(GameEngine e, GameState s, string id)
    {
        int now = StatusCount(s), delta = now-s.Cards[id].Counters.GetValueOrDefault("statuses");
        s.Cards[id].Counters["statuses"] = now;
        if (delta > 0) e.Prepend(s,[..Enumerable.Repeat(new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,Level(s,id)),delta)]);
    }
    public override bool SchemesInsteadOfAttacking(GameState s,string id) =>
        s.Zones[Zone.SideSchemes].Any(c=>s.Cards[c].DefinitionId=="40146");
}

[Card("40146")]
internal sealed class TeleportedAway : CardScript
{
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) => s.Villain.CardId==target;
}

[Card("40145","40147","40148","40149","40150")]
internal sealed class GeneticMastery : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target==source && stat is Stat.Attack or Stat.Scheme ? MisterSinister.Powers(e,s) : 0;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var v = s.Villain.CardId;
        switch (s.Cards[id].DefinitionId)
        {
            case "40147":
                var effects = new List<Effect>();
                if (e.HasTrait(s,v,"Aerial")) effects.Add(new(EffectKind.IndirectDamage,id,Amount:2));
                if (e.HasTrait(s,v,"Brute")) effects.Add(new(EffectKind.Chosen,id,Detail:"exhaust"));
                if (e.HasTrait(s,v,"Psionic")) effects.Add(new(EffectKind.AddThreat,id,s.MainScheme.CardId,2));
                e.Prepend(s,[..effects]);
                break;
            case "40148":
                s.Villain.Status.Tough=1;
                if (e.HasTrait(s,v,"Brute")) s.Villain.Health=Math.Min(s.Villain.MaxHealth,s.Villain.Health+4);
                break;
            case "40149":
                e.Prepend(s,new Effect(EffectKind.Activate,v,id,Detail:"scheme"),new Effect(EffectKind.Chosen,id,Detail:"confuse"));
                break;
            case "40150":
                if (s.Player.Form==Form.AlterEgo) s.Cards[id].Counters["surge"]=1;
                else e.Prepend(s,new Effect(EffectKind.Activate,v,id,Detail:"attack"),new Effect(EffectKind.Chosen,id,Detail:"stun"));
                break;
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var v = s.Villain.CardId;
        switch (effect.Detail)
        {
            case "exhaust": s.Cards[s.Player.IdentityId].Ready=false; break;
            case "confuse" when e.HasTrait(s,v,"Psionic"): s.Player.Status.Confused=1; break;
            case "stun" when e.HasTrait(s,v,"Aerial"): s.Player.Status.Stunned=1; break;
        }
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "40145" when a.EnemyId==s.Villain.CardId: a.Amount+=MisterSinister.Powers(e,s); break;
            case "40148": s.Villain.Status.Tough=1; break;
            case "40149": s.Player.Status.Confused=1; break;
            case "40150": s.Player.Status.Stunned=1; break;
        }
    }
}

[Card("40144")]
internal sealed class Disguise : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Villain.CardId;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind==EventKind.DamageWouldBeDealt && ev.TargetId==s.Cards[id].AttachedTo && ev.Amount>0 &&
            ev.SourceId is {} source && s.Cards.TryGetValue(source,out var card) && card.OwnerId!="encounter")
            yield return new(id,AbilityType.ForcedInterrupt,Replaces:true,Resolve:()=>
                e.Prepend(s,new Effect(EffectKind.Chosen,id,source,ev.Amount,Detail:"redirect")));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        var source=effect.TargetId!;
        var amount=effect.Amount;
        var need=2;
        if (effect.Detail=="spend")
        {
            var payment=effect.Cards![0];
            int paid=1;
            if (s.Zones[Zone.Hand].Contains(payment))
            {
                paid=e.HandResources(s,payment).Where(r=>r.Symbol is "Wild" or "Mental").Sum(r=>r.Amount);
                e.SpendOne(s,id,payment,"Mental");
            }
            else e.SpendAbilityResource(s,payment);
            need=int.Parse(effect.Cards[1])-paid;
            if (need<=0)
            {
                e.Discard(s,id);
                e.Prepend(s,new Effect(EffectKind.Damage,source,s.Villain.CardId,amount,Detail:"damage"));
                return;
            }
        }
        List<(string,string,List<Effect>)> choices=[];
        if (effect.Detail=="redirect")
        {
            var group=GameEngine.FriendlyCharacters(s).GroupBy(c=>GameEngine.OfCharacter(s,c,()=>
                c==s.Player.IdentityId ? s.Player.Health : e.HitPoints(s,c)-s.Cards[c].Damage)).OrderBy(g=>g.Key).First();
            foreach (var c in group)
                choices.Add((c,"Damage "+e.TargetName(s,c),[..GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.DamageFriendly,source,c,amount)),
                    new(EffectKind.Discard,id,id)]));
        }
        if (e.CanPaySymbols(s,Enumerable.Repeat("Mental",need)))
            foreach (var p in e.SingleResourceSources(s,id,"Mental"))
                choices.Add((p.Id,p.Label,[effect with {Detail="spend",Cards=[p.Id,need.ToString()]}]));
        if (choices.Count==1) e.Prepend(s,[..choices[0].Item3]);
        else if (choices.Count>1) e.Pause(s,id,"Redirect damage or spend mental resources.",choices);
    }
}
