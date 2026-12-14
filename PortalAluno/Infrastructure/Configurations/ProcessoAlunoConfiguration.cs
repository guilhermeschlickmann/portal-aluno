using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PortalAluno.Domain;

namespace PortalAluno.Infrastructure.Configurations;

public class ProcessoAlunoConfiguration : IEntityTypeConfiguration<ProcessoAluno>
{
    public void Configure(EntityTypeBuilder<ProcessoAluno> builder)
    {
        builder.ToTable("processos_aluno");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Descricao).IsRequired().HasMaxLength(500);
        builder.Property(p => p.UrlDocumento).HasMaxLength(500);
        builder.Property(p => p.TicketCode).HasMaxLength(20);
        builder.Property(p => p.ParecerAtendente).HasMaxLength(500);

        // 👇 Mapeia a string JSON para o tipo jsonb do Postgres
        builder.Property(p => p.DadosFormularioJson).HasColumnType("jsonb");

        builder.Property(p => p.Status).HasConversion<int>();

        builder.HasOne(p => p.Aluno).WithMany().HasForeignKey(p => p.AlunoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.TipoProcesso).WithMany().HasForeignKey(p => p.TipoProcessoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Atendente).WithMany().HasForeignKey(p => p.AtendenteId).OnDelete(DeleteBehavior.SetNull);
    }
}