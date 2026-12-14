using MassTransit;
using Microsoft.EntityFrameworkCore;
using PortalAluno.Features.Processos.Events;
using PortalAluno.Infrastructure;
using Serilog;

namespace PortalAluno.Features.Processos;

public class ProcessoAbertoConsumer : IConsumer<ProcessoAbertoEvent>
{
    private readonly AppDbContext _context;

    public ProcessoAbertoConsumer(AppDbContext context)
    {
        _context = context;
    }

    public async Task Consume(ConsumeContext<ProcessoAbertoEvent> context)
    {
        var evento = context.Message;
        Log.Information("Gerando ticket para o processo {ProcessoId} ({Tipo})", evento.ProcessoId, evento.TipoProcessoNome);

        var processo = await _context.ProcessosAluno.FirstOrDefaultAsync(p => p.Id == evento.ProcessoId);

        if (processo == null)
        {
            Log.Warning("Processo {ProcessoId} não encontrado para gerar o ticket.", evento.ProcessoId);
            return;
        }

        // Gera o ticket no formato PRC-AAAA-XXXX
        var parteUnica = processo.Id.ToString().Substring(0, 4).ToUpper();
        var ticketCode = $"PRC-{DateTime.UtcNow.Year}-{parteUnica}";

        processo.TicketCode = ticketCode;
        _context.ProcessosAluno.Update(processo);
        await _context.SaveChangesAsync();

        Log.Information("Ticket {TicketCode} gerado com sucesso para o processo {ProcessoId}.", ticketCode, processo.Id);
    }
}