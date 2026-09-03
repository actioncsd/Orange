using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class ConviteParceiroConfiguration : IEntityTypeConfiguration<ConviteParceiro>
{
    public void Configure(EntityTypeBuilder<ConviteParceiro> builder)
    {
        builder.ToTable("convites_parceiro");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.OrganizacaoId).IsRequired();
        builder.Property(x => x.ProjetoId).IsRequired();

        builder.Property(x => x.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasColumnName("email")
            .HasMaxLength(Email.TamanhoMaximo)
            .IsRequired();

        builder.Property(x => x.Token).HasColumnName("token").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.DataEnvio).IsRequired();
        builder.Property(x => x.DataExpiracao).IsRequired();
        builder.Property(x => x.ParceiroId);

        builder.HasIndex(x => x.Token).IsUnique();
        builder.HasIndex(x => x.OrganizacaoId);
        builder.HasIndex(x => new { x.ProjetoId, x.Email });
    }
}
