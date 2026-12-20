using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content;

// Swinging Web Kick (8 damage) and Haymaker (3 damage) share the hero-form attack event rules.
internal abstract class AttackEvent(int damage) : CardScript
{
    // OBSERVED: the live client tags these attack events' target choices as "Heal".
    public override CardPresentation Presentation => new(TargetChoiceEffectType: "Heal");
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); }
        else e.QueueAttack(s, id, Damage(e, s, id), Attack(symbols), target);
    }
    protected virtual int Damage(GameEngine e, GameState s, string id) => damage;
    protected virtual DamageSpec Attack(List<string> symbols) => new(DamageOrigin.Ability);
}
