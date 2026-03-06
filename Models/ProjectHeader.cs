using System;
using System.Text.Json.Serialization;

namespace DemonstrativoAferição.Models;

public class ProjectHeader
{
    public string NomeOSC { get; set; } = string.Empty;
    public string NomeProjeto { get; set; } = string.Empty;
    public string NumeroTermo { get; set; } = string.Empty;
    public string ProcessoSEI { get; set; } = string.Empty;

    /// <summary>VTP — Valor Total da Parceria. Denominador constante para todos os cálculos de %.</summary>
    public decimal ValorTotalPrevisto { get; set; }

    /// <summary>Teto de execução: usuário não pode inserir execução superior a este valor (excluindo rendimentos).</summary>
    public decimal ValorTotalRepassado { get; set; }

    /// <summary>Rendimentos de aplicação financeira. PRA = 0% mas registrado no log.</summary>
    public decimal ValorAplicacao { get; set; }

    public DateTime DataInicio { get; set; } = new DateTime(DateTime.Today.Year, 1, 1);
    public DateTime DataFim { get; set; } = new DateTime(DateTime.Today.Year, 12, 31);

    /// <summary>Número de meses do projeto, calculado a partir das datas.</summary>
    [JsonIgnore]
    public int TotalMeses
    {
        get
        {
            var months = ((DataFim.Year - DataInicio.Year) * 12) + DataFim.Month - DataInicio.Month + 1;
            return Math.Max(1, months);
        }
    }

    /// <summary>Retorna o nome do mês relativo (ex: mês 1 = "Jan/2026").</summary>
    public string GetMonthLabel(int mesIndex)
    {
        var date = DataInicio.AddMonths(mesIndex);
        return date.ToString("MMM/yyyy", new System.Globalization.CultureInfo("pt-BR"));
    }
}
