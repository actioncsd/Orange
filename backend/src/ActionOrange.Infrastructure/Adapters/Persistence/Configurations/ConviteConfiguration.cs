using ActionOrange.Domain.Entities;
using ActionOrange.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ActionOrange.Infrastructure.Adapters.Persistence.Configurations;

public class ConviteConfiguration : IEntityTypeConfiguration<Convite>
{
    public void Configure(EntityTypeBuilder<Convite> builder)
    {
        builder.ToTable("convites");
        builder.HasKey(x => x.Id);
        builder.Ignore(x => x.Condicoes);

        builder.Property(x => x.OrganizacaoId).IsRequired();

        builder.Property(x => x.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasColumnName("email")
            .HasMaxLength(Email.TamanhoMaximo)
            .IsRequired();

        builder.Property(x => x.Perfil).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Funcao).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.TipoContrato).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.CustoHora).HasColumnType("numeric(16,2)");
        builder.Property(x => x.ProjetoId);
        builder.Property(x => x.HorasPlanejadas);
        builder.Property(x => x.CustoHoraEspecifico).HasColumnType("numeric(16,2)");
        builder.Property(x => x.ParceiroExistenteId);
        builder.Property(x => x.ConvidadoPorUsuarioId);
        builder.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.DataEnvio).IsRequired();
        builder.Property(x => x.DataExpiracao).IsRequired();
        builder.Property(x => x.UsuarioId);
        builder.Property(x => x.ParceiroId);

        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => x.OrganizacaoId);
        builder.HasIndex(x => new { x.OrganizacaoId, x.Email });
    }
}
