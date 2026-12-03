using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;
using ReactBattleArena.Domain.Battles;
using ReactBattleArena.Domain.Characters;
using ReactBattleArena.Domain.Teams;

namespace ReactBattleArena.Application.Battles.Commands;

public sealed class CreateBattleCommandHandler
    : IRequestHandler<CreateBattleCommand, CreateBattleResult>
{
    private readonly IApplicationDbContext _db;

    public CreateBattleCommandHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<CreateBattleResult> Handle(
        CreateBattleCommand request,
        CancellationToken cancellationToken)
    {
        // Takım hem id hem sahip ile okunur. Başkasının teamId’si veya yok id → null → TeamNotFound (404).
        var team = await _db.Teams.FirstOrDefaultAsync(
            t => t.Id == request.TeamId && t.OwnerUserId == request.InitiatorUserId,
            cancellationToken);

        if (team is null)
            return new CreateBattleResult(CreateBattleStatus.TeamNotFound, null);

        // O takımın üyelik satırları slot sırasıyla. 5’ten azsa boş yer var → TeamIncomplete (400).
        var myMembers = await _db.TeamMembers
            .Where(m => m.TeamId == team.Id)
            .OrderBy(m => m.SlotIndex)
            .ToListAsync(cancellationToken);

        if (myMembers.Count != Team.SlotCount)
            return new CreateBattleResult(CreateBattleStatus.TeamIncomplete, null);

        // Üyelerdeki CharacterId’lerle katalog satırları. Eksik karakter (silinmiş vb.) yine incomplete.
        var myChars = await LoadCharactersAsync(
            myMembers.Select(m => m.CharacterId),
            cancellationToken);

        if (myChars.Count != Team.SlotCount)
            return new CreateBattleResult(CreateBattleStatus.TeamIncomplete, null);

        // Rakip eşlemesi için güç: Health + Attack + Technique toplamı.
        var myPower = PowerSum(myMembers.Select(m => myChars[m.CharacterId]));
        // myChars tipi Dictionary<Guid, Character>.Anahtar CharacterId, değer Character.
        // myChars[m.CharacterId] = bu üyenin CharacterId anahtarıyla Dictionary’den Character kaydını al.

        Guid? opponentUserId = null;
        Guid? opponentTeamId = null;
        var isSystem = false;

        // Value tuple listesi: her eleman (Slot, Char) çiftidir.
        // Ayrı OpponentSlot[] + Character[] tutmak yerine tek listede yer numarası ile karakter bağlı kalır.
        // C# 7+; “yeni dil özelliği” gibi durur ama sınıf yazmaya gerek yok diye tuple kullandık.
        List<(int Slot, Character Char)> opponentLineup;

        var opponentPick = await FindClosestOpponentTeamAsync(
            request.InitiatorUserId,
            myPower,
            cancellationToken);

        if (opponentPick is not null)
        {
            // Başka kullanıcının 5’li takımı bulundu — güç farkı en küçük olan.
            // Tüm adaylar senden güçlü olsa bile yine en yakını seçilir; sisteme düşülmez.
            // Sistem dizilimi yalnız hiç aday yokken (başka 5’li takım yokken) kurulur.
            opponentUserId = opponentPick.Value.OwnerUserId;
            opponentTeamId = opponentPick.Value.TeamId;
            opponentLineup = opponentPick.Value.Lineup;
        }
        else
        {
            var systemChars = await _db.Characters
                .OrderBy(c => c.Id)
                .Take(Team.SlotCount)
                .ToListAsync(cancellationToken);

            if (systemChars.Count < Team.SlotCount)
                return new CreateBattleResult(CreateBattleStatus.CatalogTooSmall, null);

            isSystem = true;

            // Select((c, i) => ...): c = listedeki Character, i = 0-tabanlı sıra indeksi.
            // Her karakteri (Slot: i, Char: c) tuple’ına çevirir → slot 0,1,2,3,4 dolar.
            // ToList() IEnumerable’i List<(int Slot, Character Char)> yapar.
            opponentLineup = systemChars
                .Select((c, i) => (Slot: i, Char: c))
                .ToList();
        }

        // ToSim bellek fighter üretir (can buradan iner). Array değil List: uzunluk sabit 5 olsa da
        // LINQ Select/ToList ile üretmek TeamMember/lineup akışına uyuyor; BattleSimulator zaten IReadOnlyList ister.
        var initFighters = myMembers
            .Select(m => ToSim(BattleSide.Initiator, m.SlotIndex, myChars[m.CharacterId]))
            .ToList();

        var oppFighters = opponentLineup
            .Select(x => ToSim(BattleSide.Opponent, x.Slot, x.Char))
            .ToList();

        var sim = BattleSimulator.Run(initFighters, oppFighters);
        var utcNow = DateTime.UtcNow;

        var battle = Battle.Create(
            request.InitiatorUserId,
            team.Id,
            opponentUserId,
            opponentTeamId,
            isSystem,
            sim.Outcome,
            sim.TurnCount,
            utcNow);

        _db.Battles.Add(battle);

        foreach (var m in myMembers)
        {
            var c = myChars[m.CharacterId];
            _db.BattleFighters.Add(ToEntity(battle.Id, BattleSide.Initiator, m.SlotIndex, c));
        }

        // foreach (var (slot, c) in ...): tuple deconstruction.
        // Her turda opponentLineup elemanının Slot’u → slot, Char’ı → c olur. İki ayrı değişken.
        foreach (var (slot, c) in opponentLineup)
            _db.BattleFighters.Add(ToEntity(battle.Id, BattleSide.Opponent, slot, c));

        foreach (var e in sim.Events)
        {
            _db.BattleEvents.Add(BattleEvent.Create(
                battle.Id,
                e.TurnNumber,
                e.Sequence,
                e.AttackerSide,
                e.AttackerSlot,
                e.TargetSide,
                e.TargetSlot,
                e.StrikeKind,
                e.HitResult,
                e.Damage,
                e.TargetRemainingHealth,
                e.Order));
        }

        if (!isSystem) // sistem kullanıcısı değilse burası true oluyor
        {
            var initiator = await _db.Users.FirstAsync(
                u => u.Id == request.InitiatorUserId, cancellationToken);

            if (sim.Outcome == BattleOutcome.InitiatorWin)
                initiator.AddPoints(100);
            else if (sim.Outcome == BattleOutcome.OpponentWin && opponentUserId is Guid oppId)
            {
                var opponent = await _db.Users.FirstAsync(u => u.Id == oppId, cancellationToken);
                opponent.AddPoints(100);
            }
            else if (sim.Outcome == BattleOutcome.Draw && opponentUserId is Guid drawOppId)
            {
                initiator.AddPoints(25);
                var opponent = await _db.Users.FirstAsync(u => u.Id == drawOppId, cancellationToken);
                opponent.AddPoints(25);
            }
        }

        await _db.SaveChangesAsync(cancellationToken);

        return new CreateBattleResult(
            CreateBattleStatus.Ok,
            ToDetailDto(battle, myMembers, myChars, opponentLineup, sim));
    }

    private async Task<(Guid TeamId, Guid OwnerUserId, List<(int Slot, Character Char)> Lineup)?> FindClosestOpponentTeamAsync(
        Guid initiatorUserId,
        int myPower,
        CancellationToken cancellationToken)
    {
        // GroupBy: aynı TeamId’ye sahip üyelik satırları bir grup olur.
        // g = bir grubun kendisi (IGrouping<Guid, TeamMember>): g.Key = TeamId, g.Count() = üye sayısı.
        // Yalnız 5 üyeli takım id’leri kalır.
        var fullTeamIds = await _db.TeamMembers
            .GroupBy(m => m.TeamId)
            .Where(g => g.Count() == Team.SlotCount)
            .Select(g => g.Key)
            .ToListAsync(cancellationToken);

        var teams = await _db.Teams
            .Where(t => t.OwnerUserId != initiatorUserId && fullTeamIds.Contains(t.Id))
            .ToListAsync(cancellationToken);

        // best: nullable value tuple. Tip = (TeamId, OwnerUserId, Lineup, Diff)?
        // Başta null = henüz aday yok. Her daha yakın güç farkında (Diff küçük) üzerine yazılır.
        // Metot dönüşü Lineup’lı üçlü; Diff yalnız seçim içindir, dışarı dönmez.
        (Guid TeamId, Guid OwnerUserId, List<(int Slot, Character Char)> Lineup, int Diff)? best = null;

        foreach (var t in teams)
        {
            var members = await _db.TeamMembers
                .Where(m => m.TeamId == t.Id)
                .OrderBy(m => m.SlotIndex)
                .ToListAsync(cancellationToken);

            var chars = await LoadCharactersAsync(
                members.Select(m => m.CharacterId),
                cancellationToken);

            if (chars.Count != Team.SlotCount)
                continue;

            var power = PowerSum(members.Select(m => chars[m.CharacterId]));
            // chars tipi Dictionary<Guid, Character>.Anahtar CharacterId, değer Character.
            // chars[m.CharacterId] = bu üyenin CharacterId anahtarıyla Dictionary’den Character kaydını al.
            var diff = Math.Abs(power - myPower);
            var lineup = members.Select(m => (m.SlotIndex, chars[m.CharacterId])).ToList();

            // best nasıl seçilir:
            // best null iken (ilk geçerli takım) koşul true → best bu takım olur.
            // Sonraki takımda diff < best.Value.Diff ise best bu yenisiyle değişir.
            // Örnek: myPower 100; A Diff=40, B Diff=10, C Diff=25 → sırayla A, sonra B (10<40), C atlanır (25<10 değil) → best = B.
            // Diff eşitse < false → eski best kalır.
            if (best is null || diff < best.Value.Diff)
                best = (t.Id, t.OwnerUserId, lineup, diff);
        }

        // Hiç geçerli takım yoksa best null kaldı → sistem dizilimi.
        if (best is null)
            return null;

        return (best.Value.TeamId, best.Value.OwnerUserId, best.Value.Lineup);
    }

    private async Task<Dictionary<Guid, Character>> LoadCharactersAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken)
    {
        var idList = ids.ToList();
        return await _db.Characters
            .Where(c => idList.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);
    }

    private static int PowerSum(IEnumerable<Character> chars)
        => chars.Sum(c => c.BaseHealth + c.BaseAttack + c.BaseTechnique);

    private static SimFighter ToSim(BattleSide side, int slot, Character c)
        => new()
        {
            Side = side,
            SlotIndex = slot,
            BaseAttack = c.BaseAttack,
            BaseDefense = c.BaseDefense,
            BaseSpeed = c.BaseSpeed,
            BaseTechnique = c.BaseTechnique,
            BaseAccuracy = c.BaseAccuracy,
            BaseForesight = c.BaseForesight,
            CurrentHealth = c.BaseHealth,
        };

    private static BattleFighter ToEntity(Guid battleId, BattleSide side, int slot, Character c)
        => BattleFighter.Create(
            battleId, side, slot, c.Id,
            c.Name, c.Universe, c.Rarity,
            c.BaseAttack, c.BaseDefense, c.BaseSpeed, c.BaseHealth,
            c.BaseTechnique, c.BaseAccuracy, c.BaseForesight);

    private static BattleDetailDto ToDetailDto(
        Battle battle,
        List<TeamMember> myMembers,
        Dictionary<Guid, Character> myChars,
        List<(int Slot, Character Char)> opponentLineup,
        SimResult sim)
    {
        var fighters = new List<BattleFighterDto>();

        foreach (var m in myMembers)
            fighters.Add(ToFighterDto(BattleSide.Initiator, m.SlotIndex, myChars[m.CharacterId]));

        foreach (var (slot, c) in opponentLineup)
            fighters.Add(ToFighterDto(BattleSide.Opponent, slot, c));

        string NameOf(string side, int slot) =>
        fighters.First(f => f.Side == side && f.SlotIndex == slot).Name;

        var events = sim.Events.Select(e => new BattleEventDto(
            e.TurnNumber,
            e.Sequence,
            e.AttackerSide.ToString(),
            e.AttackerSlot,
            e.TargetSide.ToString(),
            e.TargetSlot,
            e.StrikeKind.ToString(),
            e.HitResult.ToString(),
            e.Damage,
            e.TargetRemainingHealth,
            NameOf(e.AttackerSide.ToString(), e.AttackerSlot),
            NameOf(e.TargetSide.ToString(), e.TargetSlot),
            e.Order)).ToList();

        // Domain BattleOutcome → API BattleOutcomeDto.
        // İki ayrı enum; sayısal değerler aynı (0/1/2). (int) ile sayıya, sonra DTO enum’a cast.
        return new BattleDetailDto(
            battle.Id,
            (BattleOutcomeDto)(int)sim.Outcome,
            sim.TurnCount,
            battle.IsSystemOpponent,
            fighters,
            events);
    }

    // Character + side/slot → JSON’a gidecek BattleFighterDto record’u.
    // new(...) primary constructor; side.ToString() "Initiator"/"Opponent" string yazar.
    private static BattleFighterDto ToFighterDto(BattleSide side, int slot, Character c)
        => new(
            side.ToString(),
            slot,
            c.Id,
            c.Name,
            c.Universe,
            c.Rarity,
            c.BaseAttack,
            c.BaseDefense,
            c.BaseSpeed,
            c.BaseHealth,
            c.BaseTechnique,
            c.BaseAccuracy,
            c.BaseForesight);
}
