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

        var opponentTeamName = "System";
        if (opponentTeamId is Guid namedOppTeamId)
        {
            opponentTeamName = await _db.Teams
                .Where(t => t.Id == namedOppTeamId)
                .Select(t => t.Name)
                .FirstAsync(cancellationToken);
        }

        return new CreateBattleResult(
            CreateBattleStatus.Ok,
            ToDetailDto(battle, myMembers, myChars, opponentLineup, sim, team.Name, opponentTeamName));
    }

    #region Rakip seçimi — Teams.PowerSum
    // Aday Teams satırıdır. MemberCount 5 ve sahip başkası.
    // İki TOP 1: PowerSum >= myPower olanın en küçüğü, PowerSum < myPower olanın en büyüğü.
    // Küçük |PowerSum - myPower| kazanır. Eşitlikte küçük TeamId.
    // Üye ve karakter sorgusu yalnız kazanan takım için çalışır.
    #endregion
    private async Task<(Guid TeamId, Guid OwnerUserId, List<(int Slot, Character Char)> Lineup)?> FindClosestOpponentTeamAsync(
    Guid initiatorUserId,
    int myPower,
    CancellationToken cancellationToken)
    {
        // Güç Teams.PowerSum kolonunda. Üyelik JOIN'i bu seçimde yok.
        // ORDER BY ABS(PowerSum - myPower) indeksi kullanamaz. İki okuma yapılır.
        // higher: benim gücüme eşit veya üstündekilerin en küçüğü.
        // lower: benim gücümün altındakilerin en büyüğü.
        // İkisi de TOP 1. Karar bu iki satırın farkıyla verilir.
        var fullTeams = _db.Teams
            .Where(t => t.OwnerUserId != initiatorUserId && t.MemberCount == Team.SlotCount);

        var higher = await fullTeams
            .Where(t => t.PowerSum >= myPower)
            .OrderBy(t => t.PowerSum)
            .ThenBy(t => t.Id)
            .Select(t => new { TeamId = t.Id, t.OwnerUserId, t.PowerSum })
            .FirstOrDefaultAsync(cancellationToken);

        var lower = await fullTeams
            .Where(t => t.PowerSum < myPower)
            .OrderByDescending(t => t.PowerSum)
            .ThenBy(t => t.Id)
            .Select(t => new { TeamId = t.Id, t.OwnerUserId, t.PowerSum })
            .FirstOrDefaultAsync(cancellationToken);

        var closest = higher ?? lower;
        if (higher is not null && lower is not null)
        {
            var higherDiff = Math.Abs(higher.PowerSum - myPower);
            var lowerDiff = Math.Abs(lower.PowerSum - myPower);
            if (lowerDiff < higherDiff || (lowerDiff == higherDiff && lower.TeamId.CompareTo(higher.TeamId) < 0))
                closest = lower;
        }

        // closest bu sorgunun satır tipi. Aday grup yoksa null.
        // return null, metodun (TeamId, OwnerUserId, Lineup)? dönüşünü boş bırakır.
        // Handle’da opponentPick is not null false olur ve sistem dizilimi kurulur.
        if (closest is null)
            return null;

        // İkinci sorgu. WHERE TeamId = kazanan. ORDER BY SlotIndex yer numarasını 0..4 dizer.
        // Join yok. Tek takımın üyelik satırları.
        var members = await _db.TeamMembers
            .Where(m => m.TeamId == closest.TeamId)
            .OrderBy(m => m.SlotIndex)
            .ToListAsync(cancellationToken);

        // Üçüncü sorgu LoadCharactersAsync içinde. WHERE Id IN (bu beş CharacterId).
        // Dönüş Dictionary<Guid, Character>. Anahtar CharacterId.
        var chars = await LoadCharactersAsync(
            members.Select(m => m.CharacterId),
            cancellationToken);

        // Seçim MemberCount = 5 ile yapıldı. Arada üye silindiyse dövüş kurulmaz.
        // Handle bu null’u sistem dizilimi sanır.
        if (chars.Count != Team.SlotCount)
            return null;

        // (SlotIndex, Character) çifti. Handle oppFighters’ı bu listeden kurar.
        var lineup = members
            .Select(m => (m.SlotIndex, chars[m.CharacterId]))
            .ToList();

        return (closest.TeamId, closest.OwnerUserId, lineup);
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
        c.BaseTechnique, c.BaseAccuracy, c.BaseForesight,
        c.ImageUrl);

    private static BattleDetailDto ToDetailDto(
        Battle battle,
        List<TeamMember> myMembers,
        Dictionary<Guid, Character> myChars,
        List<(int Slot, Character Char)> opponentLineup,
        SimResult sim, 
        string initiatorTeamName,
        string opponentTeamName)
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
            events,
            initiatorTeamName,
            opponentTeamName,
            battle.IsHighlighted);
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
        c.BaseForesight,
        c.ImageUrl);
}
