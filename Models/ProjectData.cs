using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;

namespace DemonstrativoAferição.Models;

/// <summary>
/// Raiz do arquivo .daf.json — agrega todos os dados persistidos da parceria.
/// </summary>
public class ProjectData
{
    public int Version { get; set; } = 1;
    public ProjectHeader Header { get; set; } = new();
    public List<ExpenseItem> Items { get; set; } = new();

    /// <summary>
    /// Histórico de operações de remanejamento registradas.
    /// O PA acumulado de sessões anteriores é derivado desta lista.
    /// </summary>
    public List<RemanejoOperation> Historico { get; set; } = new();

    /// <summary>
    /// PA histórico: soma dos PRAs de todas as operações finalizadas anteriores.
    /// O PA atual da sessão somado a este valor forma o PA total acumulado.
    /// </summary>
    [JsonIgnore]
    public decimal PAHistorico => Historico.Sum(op => op.PRASalvo);

    /// <summary>Garante que todos os itens têm arrays com o tamanho correto do projeto.</summary>
    public void SyncMonthCapacity()
    {
        int meses = Header.TotalMeses;
        foreach (var item in Items)
            item.EnsureMonthCapacity(meses);
    }
}
