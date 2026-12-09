using System.Runtime.CompilerServices;

namespace ReactBattleArena.Domain.Teams;

public sealed class Team
{
    public const int SlotCount = 5;

    private Team()
    {
    }

    public Guid Id { get; private set; }
    public Guid OwnerUserId { get; private set; }
    public string Name { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }
    public int MemberCount { get; private set; }
    public int PowerSum { get; private set; }

    public void AddMemberPower(int power)
    {
        MemberCount++;
        PowerSum += power;
    }

    public void RemoveMemberPower(int power)
    {
        MemberCount--;
        PowerSum -= power;
    }
    // Create bu alanlara dokunmaz. Yeni takım 0 üye ve 0 güçle başlar. power parametresi üç kolonun toplamıdır: BaseHealth + BaseAttack + BaseTechnique.
    // Team karakter satırını tanımaz. Handler karakteri okur, toplamı bu metoda verir. 

    public void AdjustPowerSum(int delta)
    {
        PowerSum += delta;
        // delta yeni güç eksi eski güçtür. Saldırı 10 artarsa delta 10’dur. 10 azalırsa delta -10’dur.
        // AddMemberPower burada kullanılmaz. O metot MemberCount değerini de bir artırır.
    }

    public static Team Create(Guid ownerUserId, string name, DateTime utcNow)
    {
        return new Team
        {
            Id = Guid.NewGuid(),
            OwnerUserId = ownerUserId,
            Name = name,
            CreatedAtUtc = utcNow,
        };
    }

    public void Rename(string name)
    {
        Name = name;
    }
}