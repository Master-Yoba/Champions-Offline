using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Thor;

internal static class Mjolnir
{
    public const string Code="06009";
    public static string? InPlay(GameState s)=>s.Zones[Zone.Upgrades].FirstOrDefault(id=>s.Cards[id].DefinitionId==Code);
    // Deck and discard pile, deck first (Worthy, For Asgard!).
    public static IEnumerable<string> Searchable(GameState s)=>s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]);
}
[Card("06001a")]
internal sealed class Thor : CardScript
{
    // "Have at thee!" — Response: after you engage a minion, draw 2 cards (limit once per phase).
    // RR Engage: a minion entering play in your play area engages you, however it entered.
    private static string Key(GameState s)=>"have-at-thee:"+(s.Phase is Phase.Villain or Phase.VillainBoundary?"villain":"player");
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.MinionEntered&&s.Zones[Zone.Minions].Contains(w.TargetId)&&GameEngine.EngagedPlayer(s,w.TargetId)==s.Player&&s.RoundUses.GetValueOrDefault(Key(s))==0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){UseLimit(s.RoundUses,Key(s));e.DrawCards(s,2);return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Have at thee! Draw 2 cards.");
}
[Card("06001b")]
internal sealed class Odinson : CardScript
{
    // Worthy — Action: search your deck and discard pile for Mjolnir and add it to your hand; shuffle (limit once per round).
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.RoundUses.GetValueOrDefault("worthy")==0&&Mjolnir.Searchable(s).Any(c=>s.Cards[c].DefinitionId==Mjolnir.Code);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,"worthy");
        var hammer=Mjolnir.Searchable(s).First(c=>s.Cards[c].DefinitionId==Mjolnir.Code);
        Move(s,hammer,Zone.Hand);Shuffle(s,Zone.PlayerDeck,e.Rng);Emit(s,"Search","Odinson added Mjolnir to his hand.",hammer);
    }
}
[Card("06002")]
internal sealed class LadySif : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay&&ev.SourceId==id&&!s.Cards[s.Player.IdentityId].Ready&&CanReady(s,s.Player.IdentityId))
            yield return new(id,AbilityType.Response,Offer:("Lady Sif: ready "+e.DisplayName(s,s.Player.IdentityId)+"?","ready","Ready "+e.DisplayName(s,s.Player.IdentityId)),Effects:[new(EffectKind.ReadyHero,id)]);
    }
}
[Card("06003")]
internal sealed class DefenderOfTheNineRealms : CardScript
{
    // Hero Action (thwart): discard encounter cards until a minion and put it into play engaged with
    // you → remove 3 threat from a scheme. Finding the minion is the cost: without one (the deck
    // resets first) nothing else happens, and a confused hero keeps the status (FFG ruling, Jul 2023).
    // Status cards are checked after the cost, so a confused hero then discards confused instead.
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        // RR Encounter Deck: discarding until a minion stops at the first deck reset.
        if(e.DiscardUntil(s,d=>d.Type=="minion") is not {} minion){Emit(s,"Fizzle","Defender of the Nine Realms found no minion.",id);return;}
        e.PutMinionIntoPlay(s,minion);
        s.Queue.Add(new(EffectKind.Chosen,id));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(s.Player.Status.Confused>0){s.Player.Status.Confused--;Emit(s,"Status","Confused replaced the thwart.",effect.SourceId);return;}
        e.Prepend(s,new Effect(EffectKind.Target,effect.SourceId,Amount:3,Detail:"scheme"));
    }
}
[Card("06004")]
internal sealed class ForAsgard : CardScript
{
    // Alter-Ego Action: search your deck and discard pile for an Asgard card and add it to your hand; shuffle.
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var found=Mjolnir.Searchable(s).Where(c=>c!=id&&e.HasTrait(s,c,"Asgard")).GroupBy(c=>s.Cards[c].DefinitionId).Select(g=>g.First()).ToList();
        if(found.Count==0){Shuffle(s,Zone.PlayerDeck,e.Rng);Emit(s,"Search","For Asgard! found no Asgard card.",id);return;}
        e.Pause(s,id,"For Asgard!: choose an Asgard card.",found.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){Move(s,effect.TargetId!,Zone.Hand);Shuffle(s,Zone.PlayerDeck,e.Rng);}
}
[Card("06005")]
internal sealed class HammerThrow : CardScript
{
    // Hero Action (attack): exhaust Mjolnir → deal 8 damage to an enemy and return Mjolnir to your hand. Overkill.
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>Mjolnir.InPlay(s) is {} hammer&&s.Cards[hammer].Ready;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(Mjolnir.InPlay(s) is {} hammer)Exhaust(s,hammer);
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned replaced the attack.",id);return;}
        e.QueueTarget(s,id,EffectKind.Damage,8,"attack-overkill",target);
        s.Queue.Add(new(EffectKind.Chosen,id,Detail:"return"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){if(Mjolnir.InPlay(s) is {} hammer)e.ReturnToHand(s,hammer);}
}
[Card("06006")]
internal sealed class LightningStrike : CardScript
{
    // Hero Action: spend X [energy] resources → deal X damage to the villain and each minion engaged
    // with you (ignoring tough while you have Aerial). X counts energy (or wild) resources paid
    // beyond the card's cost.
    public override string SpendXSymbol=>"Energy";
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var cost=s.Cards[id].Counters.GetValueOrDefault("internal:cost");s.Cards[id].Counters.Remove("internal:cost");
        var x=Math.Min(symbols.Count(v=>v==SpendXSymbol||v=="Wild"),Math.Max(0,symbols.Count-cost));
        Emit(s,"Spend",$"Lightning Strike: X is {x}.",id,amount:x);
        if(x==0)return;
        var detail=e.HasTrait(s,s.Player.IdentityId,"Aerial")?"damage-ignoring-tough":"damage";
        var targets=s.Zones[Zone.Minions].Where(m=>GameEngine.EngagedPlayer(s,m)==s.Player).Prepend(s.Villain.CardId).Where(t=>e.EnemyTargets(s).Contains(t));
        foreach(var t in targets.ToList())s.Queue.Add(new(EffectKind.Damage,id,t,x,Detail:detail));
    }
}
[Card("06007")]
internal sealed class Asgard : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&stat==Stat.HandSize?1:0;
}
[Card("06008")]
internal sealed class GodOfThunder : CardScript
{
    public override CardPresentation Presentation=>new(ResourceAbility:new("Energy","Exhaust to generate an energy resource.","Requires hero form and a ready God of Thunder."));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready?["Energy"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
}
[Card(Mjolnir.Code)]
internal sealed class MjolnirCard : CardScript
{
    // Restricted. Thor (hero form) gets +1 ATK and gains the Aerial trait.
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&stat==Stat.Attack?1:0;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero?["Aerial"]:[];
}
[Card("06010")]
internal sealed class ThorsHelmet : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&stat==Stat.HitPoints?5:0;
}
