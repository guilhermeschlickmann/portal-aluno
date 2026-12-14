namespace PortalAluno.Features.Processos.DTOs;

public class ProcessoUploadRequest
{
    public Guid TipoProcessoId { get; set; }
    public string Descricao { get; set; } = string.Empty;

    // O frontend envia o JSON como string (para o FormData funcionar)
    public string DadosFormularioJson { get; set; } = string.Empty;

    public IFormFile? Arquivo { get; set; }
}