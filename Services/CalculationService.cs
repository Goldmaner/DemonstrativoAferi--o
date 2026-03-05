using System.Collections.Generic;
using System.Linq;
using DemonstrativoAferição.Models;

namespace DemonstrativoAferição.Services;

public class CalculationService
{
    /// <summary>
    /// PRA de um item num mês específico.
    /// Princípio da Não Sobreposição: só conta excesso, sobra = 0%.
    /// </summary>
    public decimal CalculatePRA(decimal executado, decimal previsto, decimal vtp)
    {
        if (vtp == 0) return 0m;
        var diff = executado - previsto;
        return diff > 0 ? diff / vtp : 0m;
    }

    /// <summary>
    /// Calcula a matriz de % de Alteração para todos os itens e meses.
    /// Retorna [itemIndex, mesIndex] = PRA da célula.
    /// </summary>
    public decimal[,] CalculateAlteracaoMatrix(List<ExpenseItem> items, decimal vtp, int totalMeses)
    {
        var matrix = new decimal[items.Count, totalMeses];
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            item.EnsureMonthCapacity(totalMeses);
            for (int j = 0; j < totalMeses; j++)
                matrix[i, j] = CalculatePRA(item.ValoresExecutado[j], item.ValoresPrevisto[j], vtp);
        }
        return matrix;
    }

    /// <summary>
    /// PA atual da sessão: soma de todos os PRAs da matriz.
    /// </summary>
    public decimal CalculatePAAtual(List<ExpenseItem> items, decimal vtp, int totalMeses)
    {
        decimal pa = 0;
        foreach (var item in items)
        {
            item.EnsureMonthCapacity(totalMeses);
            for (int j = 0; j < totalMeses; j++)
                pa += CalculatePRA(item.ValoresExecutado[j], item.ValoresPrevisto[j], vtp);
        }
        return pa;
    }

    /// <summary>
    /// PA total acumulado = PA histórico (sessões anteriores) + PA atual.
    /// </summary>
    public decimal CalculatePATotal(ProjectData data)
    {
        var paAtual = CalculatePAAtual(data.Items, data.Header.ValorTotalPrevisto, data.Header.TotalMeses);
        return data.PAHistorico + paAtual;
    }

    /// <summary>
    /// Total executado de todos os itens (todos os meses).
    /// </summary>
    public decimal CalculateTotalExecutado(List<ExpenseItem> items) =>
        items.Sum(i => i.TotalExecutado);

    /// <summary>
    /// Total previsto de todos os itens (todos os meses).
    /// </summary>
    public decimal CalculateTotalPrevisto(List<ExpenseItem> items) =>
        items.Sum(i => i.TotalPrevisto);

    /// <summary>
    /// PRA por item (soma dos meses), para identificar quais itens precisam de justificativa.
    /// </summary>
    public Dictionary<Guid, decimal> GetPRAPerItem(List<ExpenseItem> items, decimal vtp, int totalMeses)
    {
        var result = new Dictionary<Guid, decimal>();
        foreach (var item in items)
        {
            item.EnsureMonthCapacity(totalMeses);
            result[item.Id] = item.GetTotalPRA(vtp);
        }
        return result;
    }
}
