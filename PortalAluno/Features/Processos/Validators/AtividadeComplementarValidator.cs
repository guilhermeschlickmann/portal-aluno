using System.Text.Json;

namespace PortalAluno.Features.Processos.Validators;

public class AtividadeComplementarValidator : IProcessoValidator
{
    public List<string> Validar(JsonElement dados)
    {
        var erros = new List<string>();

        if (!dados.TryGetProperty("cargaHoraria", out var carga) || carga.GetInt32() <= 0)
            erros.Add("A carga horária é obrigatória e deve ser maior que zero.");

        if (!dados.TryGetProperty("nomeAtividade", out var nome) || string.IsNullOrWhiteSpace(nome.GetString()))
            erros.Add("O nome da atividade é obrigatório.");

        if (!dados.TryGetProperty("dataAtividade", out _))
            erros.Add("A data da atividade é obrigatória.");

        if (!dados.TryGetProperty("localExecucao", out var local) || string.IsNullOrWhiteSpace(local.GetString()))
            erros.Add("O local de execução é obrigatório.");

        return erros;
    }
}