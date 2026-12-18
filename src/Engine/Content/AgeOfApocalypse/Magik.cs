using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.NextEvolution;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45030a")]
internal sealed class Magik : CardScript
{
    static string Limit(GameState s) => $"deck-play:{s.Player.Id}:{s.Phase}";
    internal static bool Icon(GameEngine e,GameState s,string symbol) =>
        s.Zones[Zone.PlayerDeck].FirstOrDefault() is {} top && e.Definition(s,top).Resources.Any(r => r.Symbol == symbol || r.Symbol == "Wild");
    public override bool RevealsDeckTop => true;
    public override bool PlaysDeckTop(GameState s) => !s.RoundUses.ContainsKey(Limit(s));
    public override void DeckTopPlayed(GameState s) => s.RoundUses[Limit(s)] = 1;
    public override int PlayCostModifier(GameEngine e,GameState s,string source,string card) =>
        source == s.Player.IdentityId && e.PlayableTop(s,card) ? -1 : 0;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.PlayerDeck].FirstOrDefault() is {} top && e.CanPlay(s,top,out _);
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Play the top card of your deck for 1 less";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        e.BeginPayment(s,new(CommandKind.InitiatePlay,s.Player.Id,s.Zones[Zone.PlayerDeck][0]));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.FormChanged && ev.SourceId == id && s.Player.Form == Form.Hero &&
            !s.RoundUses.ContainsKey($"spell:{id}:{s.Phase}") && s.Zones[Zone.PlayerDiscard].Any(c => e.HasTrait(s,c,"Spell")))
            yield return new(id,AbilityType.Interrupt,Offer:("Use Illyana Rasputin?","spell","Put a spell on top"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.TargetId is {} card)
        {
            s.RoundUses[$"spell:{x.SourceId}:{s.Phase}"] = 1;
            Luck.Top(s,card);
        }
        else
        {
            var spells = Luck.Choices(e,s,x.SourceId,s.Zones[Zone.PlayerDiscard].Where(c => e.HasTrait(s,c,"Spell")),"top");
            if (spells.Count > 0) e.Pause(s,x.SourceId,"Choose a spell.",spells);
        }
    }
}

[Card("45031")]
internal sealed class Colossus : CardScript
{
    public override bool PlayedByInterrupt => true;
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Activation is { Attack:true, DefenderSelected:false } a &&
        a.TargetId == s.Player.IdentityId && e.CanPutAlly(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if (s.Activation is not {Attack:true,DefenderSelected:false} a || a.TargetId != s.Player.IdentityId) return;
        a.DefenderSelected = true;
        a.DefenderId = a.TargetId = id;
    }
}

[Card("45032")]
internal sealed class Limbo : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Cards[id].Ready && s.Zones[Zone.Hand].Count > 0 && s.Zones[Zone.PlayerDeck].Count > 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.VillainPhaseBegan && CanUseAbility(e,s,id))
            yield return new(id,AbilityType.Response,Offer:("Exhaust Limbo to swap a card?","swap","Swap"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        e.Pause(s,id,"Choose a hand card to swap with the top card.",Luck.Choices(e,s,id,s.Zones[Zone.Hand],"swap"));
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.TargetId is {} card)
        {
            var top = s.Zones[Zone.PlayerDeck][0];
            Luck.Top(s,card);
            Move(s,top,Zone.Hand);
        }
        else if (CanUseAbility(e,s,x.SourceId))
        {
            Exhaust(s,x.SourceId);
            UseAbility(e,s,x.SourceId,null);
        }
    }
}

[Card("45033","45034","45035")]
internal sealed class MysticEquipment : CardScript
{
    static (Stat Stat,string Symbol,Keyword Keyword) Bonus(GameState s,string source) => s.Cards[source].DefinitionId switch
    {
        "45033" => (Stat.Thwart,"Mental",Keyword.Steady),
        "45034" => (Stat.Attack,"Physical",Keyword.Piercing),
        _ => (Stat.Defense,"Energy",Keyword.Retaliate)
    };
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && Controls(s,source) && stat == Bonus(s,source).Stat &&
        Magik.Icon(e,s,Bonus(s,source).Symbol) ? 1 : 0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && Controls(s,source) && keyword == Bonus(s,source).Keyword ? 1 : 0;
}

[Card("45036")]
internal sealed class Scrying : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var cards = s.Zones[Zone.PlayerDeck].Take(3).ToList();
        if (cards.Count > 0) e.Pause(s,id,"Draw one card.",cards.Select(c =>
            (c,e.TargetName(s,c),new List<Effect> { new(EffectKind.Chosen,id,c,Cards:cards) })).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.Cards is {} cards)
        {
            Luck.Top(s,x.TargetId!);
            e.DrawCards(s,1);
            var remaining = cards.Where(c => c != x.TargetId && s.Zones[Zone.PlayerDeck].Contains(c)).ToList();
            if (remaining.Count > 0) e.Pause(s,x.SourceId,"Discard one card.",Luck.Choices(e,s,x.SourceId,remaining,"discard"));
        }
        else
        {
            Luck.Top(s,x.TargetId!);
            e.DiscardTopOfDeck(s,1);
        }
    }
}

[Card("45037")]
internal sealed class SteppingDisc : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        Ready(s,s.Player.IdentityId);
        var cards = s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s,c).SetCode == e.Definition(s,id).SetCode && s.Cards[c].DefinitionId != "45037");
        var options = Luck.Choices(e,s,id,cards,"top");
        if (options.Count > 0) e.Pause(s,id,"Put a Magik card on top of your deck.",options);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x) => Luck.Top(s,x.TargetId!);
}

[Card("45038","45039")]
internal sealed class LimboSpell : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId == "45039" ? e.EnemyTargets(s,true) : e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if (e.CancelLabelled(s,id)) return;
        if (target != null) Resolve(e,s,id,target);
        else if (PlayTargets(e,s,id) is { Count: > 0 } options)
            e.Pause(s,id,"Choose a target.",Luck.Choices(e,s,id,options,"resolve"));
    }
    static void Resolve(GameEngine e, GameState s,string id,string target)
    {
        var attack = s.Cards[id].DefinitionId == "45039";
        e.Prepend(s,new Effect(attack ? EffectKind.Damage : EffectKind.RemoveThreat,id,target,4,Detail:attack ? "attack" : "scheme"),
            new(EffectKind.Chosen,id,attack ? target : s.Villain.CardId,Detail:attack ? "stun" : "confuse"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.Detail == "resolve") Resolve(e,s,x.SourceId,x.TargetId!);
        else if (e.EnemyTargets(s).Contains(x.TargetId!))
        {
            if (x.Detail == "stun" && Magik.Icon(e,s,"Physical")) Psylocke.PsiEnergy.StunEnemy(e,s,x.TargetId!);
            if (x.Detail == "confuse" && Magik.Icon(e,s,"Mental")) Psylocke.PsiEnergy.ConfuseEnemy(e,s,x.TargetId!);
        }
    }
}

[Card("45040")]
internal sealed class MagicBarrier : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && s.Activation is {Attack:true, DefenderSelected:false} attack &&
        (!attack.OnlyTargetDefends || attack.TargetId==s.Player.IdentityId);
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var a = s.Activation!;
        a.DefenderSelected = true;
        a.TargetId = a.DefenderId = s.Player.IdentityId;
        a.Defense += 3;
        if (Magik.Icon(e,s,"Energy")) e.Prepend(s,new Effect(EffectKind.Damage,id,a.EnemyId,3,Detail:"damage"));
        return false;
    }
}
