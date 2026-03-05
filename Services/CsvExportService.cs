using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using DemonstrativoAferição.Models;

namespace DemonstrativoAferição.Services;

public class CsvExportService
{
    private readonly CalculationService _calc;
    public CsvExportService(CalculationService calc) => _calc = calc;

    public const string FileFilter = "Arquivo ZIP com CSVs (*.zip)|*.zip|Todos os arquivos (*.*)|*.*";

    /// <summary>
    /// Gera um ZIP contendo previsto.csv, executado.csv e alteracao.csv.
    /// </summary>
    public void ExportZip(ProjectData data, string zipPath)
    {
        if (File.Exists(zipPath)) File.Delete(zipPath);

        using var zip = ZipFile.Open(zipPath, ZipArchiveMode.Create);

        zip.CreateEntryFromBytes("previsto.csv", BuildMoneyCsv(data, TableMode.Previsto));
        zip.CreateEntryFromBytes("executado.csv", BuildMoneyCsv(data, TableMode.Executado));
        zip.CreateEntryFromBytes("alteracao.csv", BuildAlteracaoCsv(data));
    }

    private enum TableMode { Previsto, Executado }

    private byte[] BuildMoneyCsv(ProjectData data, TableMode mode)
    {
        var sb = new StringBuilder();
        var header = data.Header;
        var totalMeses = header.TotalMeses;

        // Column headers
        var cols = new List<string> { "Elemento de Despesa", "Quantidade", "Item de Despesa" };
        for (int j = 0; j < totalMeses; j++) cols.Add(header.GetMonthLabel(j));
        cols.Add("Total");
        sb.AppendLine(string.Join(";", cols));

        foreach (var item in data.Items)
        {
            item.EnsureMonthCapacity(totalMeses);
            var values = mode == TableMode.Previsto ? item.ValoresPrevisto : item.ValoresExecutado;
            var row = new List<string>
            {
                item.ElementoDespesa.ToString(),
                item.Quantidade.ToString(),
                $"\"{item.ItemDespesa}\""
            };
            for (int j = 0; j < totalMeses; j++)
                row.Add((j < values.Count ? values[j] : 0m).ToString("N2", new CultureInfo("pt-BR")));
            var total = mode == TableMode.Previsto ? item.TotalPrevisto : item.TotalExecutado;
            row.Add(total.ToString("N2", new CultureInfo("pt-BR")));
            sb.AppendLine(string.Join(";", row));
        }

        // Totals row
        var totRow = new List<string> { "TOTAL", "", "" };
        for (int j = 0; j < totalMeses; j++)
        {
            decimal colTotal = 0;
            foreach (var item in data.Items)
            {
                var values = mode == TableMode.Previsto ? item.ValoresPrevisto : item.ValoresExecutado;
                colTotal += j < values.Count ? values[j] : 0m;
            }
            totRow.Add(colTotal.ToString("N2", new CultureInfo("pt-BR")));
        }
        var grandTotal = mode == TableMode.Previsto
            ? data.Items.Sum(i => i.TotalPrevisto)
            : data.Items.Sum(i => i.TotalExecutado);
        totRow.Add(grandTotal.ToString("N2", new CultureInfo("pt-BR")));
        sb.AppendLine(string.Join(";", totRow));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }

    private byte[] BuildAlteracaoCsv(ProjectData data)
    {
        var sb = new StringBuilder();
        var header = data.Header;
        var vtp = header.ValorTotalPrevisto;
        var totalMeses = header.TotalMeses;

        var cols = new List<string> { "Elemento de Despesa", "Quantidade", "Item de Despesa" };
        for (int j = 0; j < totalMeses; j++) cols.Add(header.GetMonthLabel(j));
        cols.Add("Total Item (%)");
        sb.AppendLine(string.Join(";", cols));

        foreach (var item in data.Items)
        {
            item.EnsureMonthCapacity(totalMeses);
            var row = new List<string>
            {
                item.ElementoDespesa.ToString(),
                item.Quantidade.ToString(),
                $"\"{item.ItemDespesa}\""
            };
            for (int j = 0; j < totalMeses; j++)
                row.Add($"{item.GetPRA(j, vtp) * 100m:F2}%");
            row.Add($"{item.GetTotalPRA(vtp) * 100m:F2}%");
            sb.AppendLine(string.Join(";", row));
        }

        // PA row
        var paRow = new List<string> { "PA ACUMULADO", "", "" };
        for (int j = 0; j < totalMeses; j++)
        {
            decimal colPA = data.Items.Sum(i => i.GetPRA(j, vtp)) * 100m;
            paRow.Add($"{colPA:F2}%");
        }
        var paTotal = _calc.CalculatePATotal(data) * 100m;
        paRow.Add($"{paTotal:F2}%");
        sb.AppendLine(string.Join(";", paRow));

        return Encoding.UTF8.GetBytes(sb.ToString());
    }
}

internal static class ZipExtensions
{
    public static void CreateEntryFromBytes(this ZipArchive zip, string entryName, byte[] data)
    {
        var entry = zip.CreateEntry(entryName);
        using var stream = entry.Open();
        stream.Write(data, 0, data.Length);
    }
}
