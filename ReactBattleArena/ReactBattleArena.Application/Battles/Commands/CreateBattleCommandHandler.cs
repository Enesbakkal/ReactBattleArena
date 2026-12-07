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

    #region Rakip seçimi — tek SELECT
    // İlk await tek SELECT olur. Join üç tabloyu bağlar.
    // Where senin takımlarını eler. GroupBy aynı TeamId satırlarını bir grup yapar.
    // Alttaki Where(g => g.Count() == 5) SQL’de HAVING COUNT(*) = 5 olur.
    // Sum, PowerSum ile aynı üç kolonu toplar: BaseHealth + BaseAttack + BaseTechnique.
    // OrderBy(Math.Abs(...)) sunucuda ORDER BY ABS(toplam - @myPower) olur.
    // FirstOrDefaultAsync buna TOP 1 ekler. closest null ise Handle sistem dizilimini kurar.
    //
    // Eski metot fark eşitse listede ilk gördüğünü tutuyordu. O sıra ORDER BY olmadığı için sabit değildi.
    // ThenBy(x => x.TeamId) eşitlikte küçük Guid’i seçer. Güçler farklıysa sonuç değişmez.
    // Şu anki veride zoro’nun tek rakibi robin’dir. teamId 3058bfea-c5bc-4f82-8c64-8f87ba531959 gider.
    //
    // İkinci ve üçüncü sorgu yalnız kazananın üyelerini ve karakterlerini okur.
    // Soru sayısı takım sayısıyla artmaz. Üç sorguda kalır.
    // LoadCharactersAsync ve PowerSum durur. myPower Handle içinde hesaplanır, sorguya parametre iner.
    #endregion
    private async Task<(Guid TeamId, Guid OwnerUserId, List<(int Slot, Character Char)> Lineup)?> FindClosestOpponentTeamAsync(
    Guid initiatorUserId,
    int myPower,
    CancellationToken cancellationToken)
    {
        // Tek SQL: üyelik + karakter + takım join, 5 kişilik grup, güç toplamı,
        // |toplam - benimGücüm| artan, eşitlikte küçük TeamId.
        // FirstOrDefault uygulamaya yalnız kazanan satırı taşır. Aday yoksa null.
        // Join satır üretir, gruplamaz. TeamMembers solda, Characters sağda.
        // Anahtarlar m.CharacterId ve c.Id. Eşit olanlar eşleşir.
        // (m, c) => new { m, c }: eşleşen üye ve karakter tek satırda durur.
        // Karakteri silinmiş üye eşleşmez, satır düşer. Bu iç join’dir.
        var closest = await _db.TeamMembers
            .Join(
                _db.Characters,
                m => m.CharacterId,
                c => c.Id,
                (m, c) => new { m, c })
            // Bu satırın tipi { m, c }. İkinci Join onu x diye alır.
            // x.m.TeamId ile Teams.Id eşleşir. Takım satırı t olur.
            // new { x.m, x.c, t } üç parçayı düzler. Sonraki Where x.t.OwnerUserId okur.
            // Bir takımın 5 üyesi burada 5 satırdır. GroupBy onları TeamId ile toplar.
            .Join(
                _db.Teams,
                x => x.m.TeamId,
                t => t.Id,
                (x, t) => new { x.m, x.c, t })
            // OwnerUserId JWT’deki kullanıcıya eşit olan satırlar elenir.
            // Kendi takımların aday olmaz. Başkasının 5 satırı durur.
            .Where(x => x.t.OwnerUserId != initiatorUserId)
            // Grup anahtarı TeamId + OwnerUserId. Aynı takımın 5 satırı tek grup olur.
            // g.Key bu iki alanı taşır. g’nin elemanları hâlâ { m, c, t } satırlarıdır.
            .GroupBy(x => new { TeamId = x.m.TeamId, x.t.OwnerUserId })
            // Grup oluştuktan sonraki Where, SQL’de HAVING’dir. WHERE satırı eler, HAVING grubu eler.
            // Count 5 değilse takım eksiktir, yarışa girmez. Team.SlotCount sabiti 5’tir.
            .Where(g => g.Count() == Team.SlotCount)
            // Her gruptan tek satır çıkar. Power, o gruptaki karakterlerin üç kolonunun toplamıdır.
            // PowerSum ile aynı ifade: BaseHealth + BaseAttack + BaseTechnique.
            // x.c, grubun içindeki satırın karakteridir. g.Sum o satırları toplar.
            .Select(g => new
            {
                g.Key.TeamId,
                g.Key.OwnerUserId,
                Power = g.Sum(x => x.c.BaseHealth + x.c.BaseAttack + x.c.BaseTechnique)
            })
            // myPower Handle’da senin takımından hesaplandı, buraya parametre geldi.
            // Abs farkın eksi olmasını engeller. 90 ile 110, 100’e aynı uzaklıktadır.
            // ThenBy eşit farkta küçük TeamId’yi seçer. Eski döngünün “ilk gördüğüm” sırası sabit değildi.
            .OrderBy(x => Math.Abs(x.Power - myPower))
            .ThenBy(x => x.TeamId)
            // TOP 1. Hiç grup kalmadıysa closest null olur. Handle o zaman sistem dizilimini kurar.
            .FirstOrDefaultAsync(cancellationToken);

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

        // İlk SELECT 5 saymıştı. Arada karakter silindiyse sözleşme bozulur, yine null.
        // Handle bu null’u da sistem dizilimi sanır.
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
