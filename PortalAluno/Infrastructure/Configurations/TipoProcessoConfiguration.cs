using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalAluno.Domain;

namespace PortalAluno.Infrastructure.Configurations;

public class TipoProcessoConfiguration : IEntityTypeConfiguration<TipoProcesso>
{
    public void Configure(EntityTypeBuilder<TipoProcesso> builder)
    {
        builder.ToTable("tipos_processo");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Nome).IsRequired().HasMaxLength(100);
        builder.Property(t => t.Descricao).HasMaxLength(255);

        // Seed: Tipos de Processo iniciais
        builder.HasData(
            new TipoProcesso { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), Nome = "Atividades Complementares", Descricao = "Registro de horas extracurriculares", RequerDocumento = true },
            new TipoProcesso { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), Nome = "Trancamento de Matrícula", Descricao = "Solicitação de trancamento", RequerDocumento = false }
        );
    }
}