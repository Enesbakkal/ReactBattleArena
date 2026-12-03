using ReactBattleArena.Domain.Battles;

namespace ReactBattleArena.Application.Battles;

// Simulator entity kullanmaz. Dövüş sırasında can iner; entity’yi her vuruşta mutate etmek istemeyiz. Bu yüzden küçük bir bellek sınıfı var:
public sealed class SimFighter
{
    public BattleSide Side { get; init; }
    public int SlotIndex { get; init; }
    public int BaseAttack { get; init; }
    public int BaseDefense { get; init; }
    public int BaseSpeed { get; init; }
    public int BaseTechnique { get; init; }
    public int BaseAccuracy { get; init; }
    public int BaseForesight { get; init; }
    public int CurrentHealth { get; set; }
    public bool IsAlive => CurrentHealth > 0;
}
//init olanlar dövüş boyunca değişmez.Değişen tek şey CurrentHealth.IsAlive sıfırdan büyük mü diye bakar; 0’a inen ne vurur ne hedef olur.

public sealed record SimEvent(
    int TurnNumber,
    int Sequence,
    BattleSide AttackerSide,
    int AttackerSlot,
    BattleSide TargetSide,
    int TargetSlot,
    StrikeKind StrikeKind,
    HitResult HitResult,
    int Damage,
    int TargetRemainingHealth,
    int Order);

public sealed record SimResult(
    BattleOutcome Outcome,
    int TurnCount,
    IReadOnlyList<SimEvent> Events);
//Çıktı iki tipte toplanır.SimEvent tek vuruştur (domain’deki BattleEvent ile aynı bilgi, henüz Guid yok). SimResult sonuç +tur sayısı + olay listesidir.Handler bunları tablo satırına çevirir.


public static class BattleSimulator
{
    public static SimResult Run(
        IReadOnlyList<SimFighter> initiators,
        IReadOnlyList<SimFighter> opponents)
    {
        var events = new List<SimEvent>();
        var turnCount = 0;
        for (var turn = 1; turn <= Battle.MaxTurns; turn++)
        {
            if (SideDown(initiators) || SideDown(opponents))
                break;
            turnCount = turn;
            var order = initiators.Concat(opponents)
                .Where(f => f.IsAlive)
                .OrderByDescending(f => f.BaseSpeed)
                .ThenBy(f => f.SlotIndex)
                .ThenBy(f => f.Side) // Initiator = 0, Opponent = 1 → başlatan önce
                .ToList();
            foreach (var attacker in order)
            {
                if (!attacker.IsAlive)
                    continue;
                var enemies = attacker.Side == BattleSide.Initiator ? opponents : initiators;
                if (SideDown(enemies))
                    break;
                Act(attacker, enemies, turn, events);
                if (SideDown(initiators) || SideDown(opponents))
                    break;
            }
        }
        var outcome = DecideOutcome(initiators, opponents);
        return new SimResult(outcome, turnCount, events);
    }

    private static void Act(
        SimFighter attacker,
        IReadOnlyList<SimFighter> enemies,
        int turn,
        List<SimEvent> events)
    {
        var sequence = 0;
        // Normal
        var target = PickTarget(attacker.SlotIndex, enemies);
        if (target is null)
            return;
        sequence++;
        ResolveStrike(
            attacker, target, turn, sequence,
            StrikeKind.Normal, attacker.BaseAttack, events);
        // Technique — hedef düştüyse yeni hedef
        if (!enemies.Any(e => e.IsAlive))
            return;
        target = target.IsAlive ? target : PickTarget(attacker.SlotIndex, enemies);
        if (target is null)
            return;
        sequence++;
        ResolveStrike(
            attacker, target, turn, sequence,
            StrikeKind.Technique, attacker.BaseTechnique, events);
    }

    private static SimFighter? PickTarget(int attackerSlot, IReadOnlyList<SimFighter> enemies)
    {
        var living = enemies.Where(e => e.IsAlive).ToList();
        if (living.Count == 0)
            return null;

        var same = living.FirstOrDefault(e => e.SlotIndex == attackerSlot);
        if (same is not null)
            return same;

        return living
            .OrderBy(e => Math.Abs(e.SlotIndex - attackerSlot))
            .ThenBy(e => e.SlotIndex)
            .First();
    }

    private static void ResolveStrike(
    SimFighter attacker,
    SimFighter target,
    int turn,
    int sequence,
    StrikeKind kind,
    int attackPower,
    List<SimEvent> events)
    {
        var hit = ResolveHit(attacker.BaseAccuracy, target.BaseForesight);
        var damage = ComputeDamage(attackPower, target.BaseDefense, hit);

        target.CurrentHealth = Math.Max(0, target.CurrentHealth - damage);

        events.Add(new SimEvent(
            turn,
            sequence,
            attacker.Side,
            attacker.SlotIndex,
            target.Side,
            target.SlotIndex,
            kind,
            hit,
            damage,
            target.CurrentHealth,
            events.Count + 1));
    }

    private static HitResult ResolveHit(int accuracy, int foresight)
    {
        if (accuracy >= foresight)
            return HitResult.FullHit;
        if (foresight >= accuracy * 2)
            return HitResult.FullDodge;
        return HitResult.PartialHit;
    }

    private static int ComputeDamage(int attack, int defense, HitResult hit)
    {
        if (hit == HitResult.FullDodge)
            return 0;
        var strike = hit == HitResult.PartialHit ? attack / 2 : attack;
        int damage;
        if (defense == 0)
            damage = strike;
        else
            damage = strike == 0 ? 0 : strike * strike / (strike + defense);
        // Değmiş vuruşta formül 0 verirse hasar 1
        if (damage == 0)
            damage = 1;
        return damage;
    }

    private static bool SideDown(IReadOnlyList<SimFighter> side)
        => side.All(f => !f.IsAlive);

    private static BattleOutcome DecideOutcome(
        IReadOnlyList<SimFighter> initiators,
        IReadOnlyList<SimFighter> opponents)
    {
        var initDown = SideDown(initiators);
        var oppDown = SideDown(opponents);
        if (initDown && !oppDown)
            return BattleOutcome.OpponentWin;
        if (oppDown && !initDown)
            return BattleOutcome.InitiatorWin;
        if (initDown && oppDown)
            return BattleOutcome.Draw;
        var initHp = initiators.Sum(f => f.CurrentHealth);
        var oppHp = opponents.Sum(f => f.CurrentHealth);
        if (initHp > oppHp)
            return BattleOutcome.InitiatorWin;
        if (oppHp > initHp)
            return BattleOutcome.OpponentWin;
        return BattleOutcome.Draw;
    }
}


