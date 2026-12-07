using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ReactBattleArena.Domain.Teams;
using ReactBattleArena.Domain.Users;

namespace ReactBattleArena.Infrastructure.Persistence;

public sealed class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> builder)
    {
        builder.ToTable("Teams");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(100);
        builder.HasIndex(x => x.OwnerUserId);
        builder.HasIndex(x => new { x.MemberCount, x.PowerSum });
        // İndeks, dolu takımların güç sırasında duracağı yerdir. ABS(PowerSum - benimGücüm) tek indeksle zıplanamaz.
        // Gücü büyük eşit olanların ilki ve küçük olanların ilki. Uygulama o iki satırdan yakını seçer

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.OwnerUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}