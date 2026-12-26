using MediatR;
using Microsoft.EntityFrameworkCore;
using ReactBattleArena.Application.Abstractions;
using static System.Net.Mime.MediaTypeNames;

namespace ReactBattleArena.Application.Dashboard.Queries;

public sealed class GetDashboardLeadersQueryHandler
    : IRequestHandler<GetDashboardLeadersQuery, DashboardLeadersDto>
{
    private readonly IApplicationDbContext _db;

    public GetDashboardLeadersQueryHandler(IApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardLeadersDto> Handle(
        GetDashboardLeadersQuery request,
        CancellationToken cancellationToken)
    {
        var rows = await (
            from battleEvent in _db.BattleEvents.AsNoTracking()
            join fighter in _db.BattleFighters.AsNoTracking()
                on new
                {
                    battleEvent.BattleId,
                    Side = battleEvent.AttackerSide,
                    Slot = battleEvent.AttackerSlot
                }
                equals new
                {
                    fighter.BattleId,
                    fighter.Side,
                    Slot = fighter.SlotIndex
                }
            where fighter.CharacterId != null
            group new { battleEvent, fighter } by fighter.CharacterId into grouped
            select new
            {
                CharacterId = grouped.Key!.Value,
                Name = grouped.Max(x => x.fighter.Name)!,
                Damage = grouped.Sum(x => x.battleEvent.Damage),
                Kills = grouped.Count(x => x.battleEvent.TargetRemainingHealth == 0)
            })
            .ToListAsync(cancellationToken);

        #region Leaders sorgusu
        // var rows sorgunun sonucunu tutar. Tipi sen yazmadın; derleyici select new içinden çıkarır. Her elemanda CharacterId, Name, Damage, Kills vardır. await SQL bitene kadar Handle metodunu bekletir. ASP.NET’te bu, action’ın await ile repository çağırmasına benzer.
        //
        // from battleEvent in _db.BattleEvents kaynağı seçer. SQL’deki FROM BattleEvents budur. battleEvent her turda bir olay satırıdır: kim vurdu, kaç hasar, hedefte kaç can kaldı. AsNoTracking() EF’ye “bu satırları değiştirmeyeceğim” der. Okuma sorgusunda change tracker boşuna kopya tutmaz. GetDashboardMapQueryHandler pin okurken de aynı çağrıyı yapar.
        //
        // join fighter in _db.BattleFighters ikinci tabloyu bağlar. Olay satırı karakter kimliği taşımaz. Yalnız BattleId, AttackerSide ve AttackerSlot vardır. Karakter adı ve CharacterId fighter satırındadır. join olmadan “bu vuruşu hangi katalog karakteri attı” bilinmez.
        //
        // on new { ... } equals new { ... } birleşik anahtardır. Üç alan birden eşit olmalıdır. battleEvent.BattleId ile fighter.BattleId aynı dövüşü seçer. Side = battleEvent.AttackerSide ile fighter.Side saldıranın cephesini seçer. Slot = battleEvent.AttackerSlot ile Slot = fighter.SlotIndex o cephedeki yuvayı seçer. Anonim nesnede adlar iki tarafta aynı olmalıdır. Bu yüzden olay tarafında Side ve Slot takma adı yazıldı. Fighter tarafında SlotIndex adı farklı olduğu için orada da Slot dendi.
        //
        // Yalnız yuva ile birleştirmek yanlış satırı getirir. Bir dövüşte başlatan tarafta yuva 0 Luffy olabilir, rakip tarafta yuva 0 Law olabilir. AttackerSide bu iki satırı ayırır. BattleFighterConfiguration anahtarı da bu yüzden (BattleId, Side, SlotIndex) üçlüsüdür.
        //
        // where fighter.CharacterId != null katalog bağı olmayan dövüşçüyü atar. CharacterId nullable’dır. Sistem dizilimi katalogdan karakter seçmediyse alan boş kalır. Boş kimlikle gruplanacak bir karakter yoktur.
        //
        // group new { battleEvent, fighter } by fighter.CharacterId into grouped aynı karakterin bütün vuruşlarını bir yığına koyar. SQL’deki GROUP BY CharacterId budur. new { battleEvent, fighter } her yığın elemanında hem olayı hem fighter’ı tutar. grouped o karakterin bütün çiftleridir. Law 57 öldürdüyse, Law’un yığınında birçok olay vardır.
        //
        // select new her yığından bir özet satırı üretir. grouped.Key gruplama anahtarıdır, yani CharacterId. Alan Guid? olduğu için !.Value yazıldı. where zaten boşları eledi; ! derleyiciye bunu söyler.
        //
        // grouped.Max(x => x.fighter.Name) o karakterin fighter satırlarındaki addan birini alır. Aynı katalog karakteri her dövüşte kopyalanır; ad genelde aynıdır. Max SQL’in istediği toplama kuralına uyar: gruplanan sorguda ad, GROUP BY dışında tek başına duramaz. Sondaki ! adın null olmayacağını söyler.
        //
        // grouped.Sum(x => x.battleEvent.Damage) o karakterin bütün vuruşlarındaki hasarı toplar. Senin cevapta Law için value: 12896 bu toplamdır. Iska vuruşun hasarı 0’dır; toplama 0 ekler, satırı silmez.
        //
        // grouped.Count(x => x.battleEvent.TargetRemainingHealth == 0) koşulu doğru olan olayları sayar. Vuruştan sonra hedefin canı 0 ise bu bir öldürmedir. Law için value: 57 bu sayıdir. Count burada Where artı saymak gibidir: yalnız kalan canı 0 olan olaylar artar.
        //
        // .ToListAsync(cancellationToken) sorguyu SQL’e çevirir, çalıştırır, sonucu bellekte liste yapar. Bundan sonraki OrderByDescending, Take(10) ve ikinci liste artık C# içinde çalışır. İstek iptal edilirse cancellationToken sorguyu keser.
        //
        // Bu sorgu GET /api/dashboard/leaders gelince çalışır. Frontend henüz bu ucu çağırmıyor. Bir sonraki parça DashboardPage içinde o çağrıyı atacak.
        //
        // Sık hata, join anahtarından AttackerSide çıkarmaktır. O zaman yuva 0’daki iki dövüşçü birbirine karışır. İkinci hata, öldürmeyi hedef fighter’a yazmaktır. Count saldıranın olaylarını saymalıdır.
        //
        // Şimdi sayfa. Üç dosya. DashboardPage parent kalır. Harita ve iki liste child olur. Yeni kavramlar: Bootstrap row / col-lg-*, ve setInterval ile 5 saniyede bir yenileme. Çubuk, Arena’daki progress ile aynıdır.
        #endregion

        var damage = rows
            .OrderByDescending(x => x.Damage)
            .ThenBy(x => x.Name)
            .Take(10)
            .Select(x => new DashboardLeaderDto(x.CharacterId, x.Name, x.Damage))
            .ToList();

        var kills = rows
            .Where(x => x.Kills > 0)
            .OrderByDescending(x => x.Kills)
            .ThenBy(x => x.Name)
            .Take(10)
            .Select(x => new DashboardLeaderDto(x.CharacterId, x.Name, x.Kills))
            .ToList();

        return new DashboardLeadersDto(damage, kills);
    }
}

// GetDashboardMapQueryHandler tek tabloyu okur. Bu handler iki tabloyu birleştirir. join eşlemesi şudur:
// olayın saldıran tarafı ve yuvası, fighter satırındaki Side ve SlotIndex ile aynı olmalıdır. Yalnız SlotIndex yetmez. Aynı dövüşte iki tarafta da yuva 0 vardır.
//group by fighter.CharacterId aynı katalog karakterinin bütün vuruşlarını tek satırda toplar.Sum(Damage) hasardır.Count içinde TargetRemainingHealth == 0 öldürmedir.
//Hedefin kalan canı 0’a indiyse o vuruş saldırana yazılır.
//SQL sonucu belleğe alınır.Aynı satır kümesinden iki sıralama çıkar. Hasar listesi en yüksek 10 hasarı alır.
//Öldürme listesi sıfır öldürmesi olanı dışarıda bırakır, sonra en yüksek 10’u alır. Eşitlikte ad sıralanır.
//MediatR bu handler’ı ayrıca kaydetmez.DependencyInjection.cs içindeki RegisterServicesFromAssembly Application derlemesindeki handler’ları zaten tarar.