using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace DemonstrativoAferição.Models;

public class ExpenseItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    /// <summary>Categoria do elemento de despesa (ver ElementoDespesaOptions).</summary>
    public string ElementoDespesa { get; set; } = ElementoDespesaOptions.All[0];

    /// <summary>Quantidade de (informativo — ex: nº de profissionais). Não entra em cálculos financeiros.</summary>
    public int Quantidade { get; set; } = 1;

    public string ItemDespesa { get; set; } = string.Empty;

    /// <summary>Valores mensais previstos. Índice 0 = Mês 1, índice n-1 = Mês n.</summary>
    public List<decimal> ValoresPrevisto { get; set; } = new();

    /// <summary>Valores mensais executados. Índice 0 = Mês 1, índice n-1 = Mês n.</summary>
    public List<decimal> ValoresExecutado { get; set; } = new();

    /// <summary>Justificativas técnicas por mês quando PRA > 0.</summary>
    public List<string> Justificativas { get; set; } = new();

    /// <summary>Garante que os arrays têm o tamanho correto para o número de meses do projeto.</summary>
    public void EnsureMonthCapacity(int totalMeses)
    {
        while (ValoresPrevisto.Count < totalMeses) ValoresPrevisto.Add(0m);
        while (ValoresExecutado.Count < totalMeses) ValoresExecutado.Add(0m);
        while (Justificativas.Count < totalMeses) Justificativas.Add(string.Empty);
    }

    [JsonIgnore]
    public decimal TotalPrevisto => ValoresPrevisto.Sum();

    [JsonIgnore]
    public decimal TotalExecutado => ValoresExecutado.Sum();

    /// <summary>Retorna PRA para o mês j: max(0, (VEI_j - VPI_j) / VTP)</summary>
    public decimal GetPRA(int mesIndex, decimal vtp)
    {
        if (vtp == 0) return 0m;
        if (mesIndex >= ValoresExecutado.Count || mesIndex >= ValoresPrevisto.Count) return 0m;
        var diff = ValoresExecutado[mesIndex] - ValoresPrevisto[mesIndex];
        return diff > 0 ? diff / vtp : 0m;
    }

    /// <summary>PRA total do item (soma de todos os meses).</summary>
    public decimal GetTotalPRA(decimal vtp) =>
        ValoresPrevisto.Count == 0 ? 0m :
        Enumerable.Range(0, ValoresPrevisto.Count).Sum(i => GetPRA(i, vtp));

    /// <summary>True se o valor executado no mês j excede o previsto (células a destacar em amarelo).</summary>
    public bool IsOverrun(int mesIndex)
    {
        if (mesIndex >= ValoresExecutado.Count || mesIndex >= ValoresPrevisto.Count) return false;
        return ValoresExecutado[mesIndex] > ValoresPrevisto[mesIndex];
    }

    /// <summary>Detecta redistribuição entre meses sem alterar o total (Hard Block de cronograma).</summary>
    public bool HasCronogramaChange(ExpenseItem original)
    {
        if (original == null) return false;
        if (TotalExecutado != original.TotalExecutado) return false; // total mudou, não é só cronograma
        for (int i = 0; i < Math.Min(ValoresExecutado.Count, original.ValoresExecutado.Count); i++)
            if (ValoresExecutado[i] != original.ValoresExecutado[i]) return true;
        return false;
    }
}
