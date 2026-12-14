using MassTransit;
using PortalAluno.Domain;
using PortalAluno.Features.Matriculas.Events;
using PortalAluno.Infrastructure;

namespace PortalAluno.Features.Matriculas;

public class MatriculaCriadaConsumer : IConsumer<MatriculaCriadaEvent>
{
    private readonly AppDbContext _context;
    private readonly ILogger<MatriculaCriadaConsumer> _logger;

    public MatriculaCriadaConsumer(AppDbContext context, ILogger<MatriculaCriadaConsumer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<MatriculaCriadaEvent> context)
    {
        var evento = context.Message;

        _logger.LogInformation("Processando matrícula {MatriculaId} para gerar mensalidade...", evento.MatriculaId);

        // Linha temporária de teste:
        if (evento.ValorCurso == 0) throw new Exception("Simulando falha no processamento da mensagem!");

        var mensalidade = new Mensalidade
        {
            Id = Guid.NewGuid(),
            MatriculaCursoId = evento.MatriculaId,
            Valor = evento.ValorCurso,
            DataVencimento = DateTime.UtcNow.AddDays(30).Date,
            Status = StatusMensalidade.Pendente
        };

        _context.Mensalidades.Add(mensalidade);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Mensalidade {MensalidadeId} gerada com sucesso!", mensalidade.Id);
    }
}