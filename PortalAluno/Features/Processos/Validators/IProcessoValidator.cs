using System.Text.Json;

namespace PortalAluno.Features.Processos.Validators;

public interface IProcessoValidator
{
    List<string> Validar(JsonElement dados);
}