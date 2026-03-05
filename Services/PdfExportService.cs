using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DemonstrativoAferição.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DemonstrativoAferição.Services;

public class PdfExportService
{
    private readonly CalculationService _calc;
    private const int MaxMonthsPerPage = 12;

    public PdfExportService(CalculationService calc) => _calc = calc;

    public void Export(ProjectData data, string outputPath)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var ptBR = new CultureInfo("pt-BR");
        var header = data.Header;
        var items = data.Items;
        var vtp = header.ValorTotalPrevisto;
        var totalMeses = header.TotalMeses;
        var paTotal = _calc.CalculatePATotal(data) * 100m;

        Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(1.5f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontSize(8).FontFamily("Arial"));

                page.Header().Column(col =>
                {
                    col.Item().Text("DEMONSTRATIVO DE AFERIÇÃO DE REMANEJAMENTO ORÇAMENTÁRIO")
                        .Bold().FontSize(12).AlignCenter();
                    col.Item().PaddingTop(4).Table(t =>
                    {
                        t.ColumnsDefinition(c => { for (int i = 0; i < 6; i++) c.RelativeColumn(); });
                        AddHeaderCell(t, "Nome da OSC:", header.NomeOSC);
                        AddHeaderCell(t, "VTP (Valor Total Previsto):", $"R$ {header.ValorTotalPrevisto:N2}");
                        AddHeaderCell(t, "Início do Projeto:", header.DataInicio.ToString("dd/MM/yyyy"));
                        AddHeaderCell(t, "Nome do Projeto:", header.NomeProjeto);
                        AddHeaderCell(t, "Valor Total Repassado:", $"R$ {header.ValorTotalRepassado:N2}");
                        AddHeaderCell(t, "Fim do Projeto:", header.DataFim.ToString("dd/MM/yyyy"));
                        AddHeaderCell(t, "", "");
                        AddHeaderCell(t, "Valor de Aplicação (Rendimentos):", $"R$ {header.ValorAplicacao:N2}");
                        AddHeaderCell(t, "Total de Meses:", totalMeses.ToString());
                    });
                });

                page.Content().Column(col =>
                {
                    // Render tables in chunks of MaxMonthsPerPage months
                    int pages = (int)Math.Ceiling((double)totalMeses / MaxMonthsPerPage);
                    for (int p = 0; p < pages; p++)
                    {
                        int startMes = p * MaxMonthsPerPage;
                        int endMes = Math.Min(startMes + MaxMonthsPerPage, totalMeses);

                        // PREVISTO
                        col.Item().PaddingTop(8).Text($"PREVISTO — Meses {startMes + 1} a {endMes}").Bold().FontSize(9);
                        col.Item().Table(t => BuildMoneyTable(t, items, vtp, totalMeses, startMes, endMes, header, TableMode.Previsto, ptBR));

                        // EXECUTADO
                        col.Item().PaddingTop(6).Text($"EXECUTADO — Meses {startMes + 1} a {endMes}").Bold().FontSize(9);
                        col.Item().Table(t => BuildMoneyTable(t, items, vtp, totalMeses, startMes, endMes, header, TableMode.Executado, ptBR));

                        // % ALTERAÇÃO
                        col.Item().PaddingTop(6).Text($"% DE ALTERAÇÃO — Meses {startMes + 1} a {endMes}").Bold().FontSize(9);
                        col.Item().Table(t => BuildAlteracaoTable(t, items, vtp, totalMeses, startMes, endMes, header, paTotal, ptBR));

                        if (p < pages - 1)
                            col.Item().PageBreak();
                    }

                    // PA status
                    col.Item().PaddingTop(10).Background(paTotal <= 15 ? "#c8e6c9" : "#ffcdd2").Padding(6)
                        .Text(paTotal <= 15
                            ? $"✅ STATUS: AUTONOMIA — PA Acumulado = {paTotal:F2}%. Remanejamento dentro do limite de 15%."
                            : $"⛔ STATUS: BLOQUEIO — PA Acumulado = {paTotal:F2}%. Limite de 15% EXCEDIDO. Requer anuência da UG.")
                        .Bold().FontSize(9);

                    // Justificativas
                    var comPRA = items.Where(i => i.GetTotalPRA(vtp) > 0).ToList();
                    if (comPRA.Any())
                    {
                        col.Item().PaddingTop(8).Text("JUSTIFICATIVAS TÉCNICAS").Bold().FontSize(9);
                        foreach (var item in comPRA)
                        {
                            for (int j = 0; j < totalMeses; j++)
                            {
                                var pra = item.GetPRA(j, vtp) * 100m;
                                if (pra > 0)
                                {
                                    var label = header.GetMonthLabel(j);
                                    var just = j < item.Justificativas.Count ? item.Justificativas[j] : "";
                                    col.Item().PaddingLeft(4).Text(
                                        $"• {item.ItemDespesa} / {label}: PRA={pra:F2}% — " +
                                        (string.IsNullOrWhiteSpace(just) ? "⚠ JUSTIFICATIVA PENDENTE" : just))
                                        .FontSize(7);
                                }
                            }
                        }
                    }

                    // Rendimentos
                    if (header.ValorAplicacao > 0)
                    {
                        col.Item().PaddingTop(8).Text("LOG DE RENDIMENTOS FINANCEIROS").Bold().FontSize(9);
                        col.Item().PaddingLeft(4).Text(
                            $"Valor de Aplicação utilizado: R$ {header.ValorAplicacao:N2} — Impacto no cálculo de remanejamento: 0% " +
                            "(conforme Princípio da Não Sobreposição para rendimentos financeiros).")
                            .FontSize(7);
                    }

                    // Histórico de operações
                    if (data.Historico.Any())
                    {
                        col.Item().PaddingTop(8).Text("HISTÓRICO DE OPERAÇÕES").Bold().FontSize(9);
                        foreach (var op in data.Historico)
                        {
                            col.Item().PaddingLeft(4).Text(
                                $"• {op.DataOperacao:dd/MM/yyyy HH:mm} | {op.NomeOrigem} → {op.NomeDestino} | " +
                                $"PRA={op.PRASalvo * 100:F2}% | PA após={op.PASalvo * 100:F2}% | {op.Justificativa}")
                                .FontSize(7);
                        }
                    }
                });

                page.Footer().Row(row =>
                {
                    row.RelativeItem().Text($"Gerado em: {DateTime.Now:dd/MM/yyyy HH:mm}").FontSize(7);
                    row.RelativeItem().AlignRight().Text(x =>
                    {
                        x.Span("Página ").FontSize(7);
                        x.CurrentPageNumber().FontSize(7);
                        x.Span(" de ").FontSize(7);
                        x.TotalPages().FontSize(7);
                    });
                });
            });
        }).GeneratePdf(outputPath);
    }

    private enum TableMode { Previsto, Executado }

    private void BuildMoneyTable(TableDescriptor t, List<ExpenseItem> items, decimal vtp, int totalMeses,
        int startMes, int endMes, ProjectHeader header, TableMode mode, CultureInfo ptBR)
    {
        int cols = endMes - startMes;
        t.ColumnsDefinition(c =>
        {
            c.ConstantColumn(70); // Elemento
            c.ConstantColumn(20); // Qtd
            c.RelativeColumn(2); // Item
            for (int j = 0; j < cols; j++) c.RelativeColumn();
            c.RelativeColumn(); // Total
        });

        // Header row
        t.Header(h =>
        {
            h.Cell().Background("#1565C0").Text("Elemento").Bold().FontColor("#FFFFFF").FontSize(7);
            h.Cell().Background("#1565C0").Text("Qtd").Bold().FontColor("#FFFFFF").FontSize(7);
            h.Cell().Background("#1565C0").Text("Item de Despesa").Bold().FontColor("#FFFFFF").FontSize(7);
            for (int j = startMes; j < endMes; j++)
                h.Cell().Background("#1565C0").Text(header.GetMonthLabel(j)).Bold().FontColor("#FFFFFF").FontSize(7).AlignCenter();
            h.Cell().Background("#1565C0").Text("Total").Bold().FontColor("#FFFFFF").FontSize(7).AlignCenter();
        });

        // Data rows
        foreach (var item in items)
        {
            item.EnsureMonthCapacity(totalMeses);
            var values = mode == TableMode.Previsto ? item.ValoresPrevisto : item.ValoresExecutado;

            t.Cell().Text(item.ElementoDespesa.ToString()).FontSize(7);
            t.Cell().Text(item.Quantidade.ToString()).FontSize(7).AlignCenter();
            t.Cell().Text(item.ItemDespesa).FontSize(7);

            for (int j = startMes; j < endMes; j++)
            {
                var val = j < values.Count ? values[j] : 0m;
                bool overrun = mode == TableMode.Executado && item.IsOverrun(j);
                t.Cell().Background(overrun ? "#FFEB3B" : "#FFFFFF").Text($"R$ {val:N2}").FontSize(7).AlignRight();
            }

            var total = mode == TableMode.Previsto ? item.TotalPrevisto : item.TotalExecutado;
            t.Cell().Text($"R$ {total:N2}").FontSize(7).AlignRight().Bold();
        }

        // Totals row
        t.Cell().ColumnSpan(3).Background("#E3F2FD").Text("TOTAL").Bold().FontSize(7);
        for (int j = startMes; j < endMes; j++)
        {
            decimal colTotal = 0;
            foreach (var item in items)
            {
                var values = mode == TableMode.Previsto ? item.ValoresPrevisto : item.ValoresExecutado;
                colTotal += j < values.Count ? values[j] : 0m;
            }
            t.Cell().Background("#E3F2FD").Text($"R$ {colTotal:N2}").Bold().FontSize(7).AlignRight();
        }
        decimal grandTotal = mode == TableMode.Previsto
            ? items.Sum(i => i.TotalPrevisto)
            : items.Sum(i => i.TotalExecutado);
        t.Cell().Background("#E3F2FD").Text($"R$ {grandTotal:N2}").Bold().FontSize(7).AlignRight();
    }

    private void BuildAlteracaoTable(TableDescriptor t, List<ExpenseItem> items, decimal vtp, int totalMeses,
        int startMes, int endMes, ProjectHeader header, decimal paTotal, CultureInfo ptBR)
    {
        int cols = endMes - startMes;
        t.ColumnsDefinition(c =>
        {
            c.ConstantColumn(70);
            c.ConstantColumn(20);
            c.RelativeColumn(2);
            for (int j = 0; j < cols; j++) c.RelativeColumn();
            c.RelativeColumn();
        });

        t.Header(h =>
        {
            h.Cell().Background("#4A148C").Text("Elemento").Bold().FontColor("#FFFFFF").FontSize(7);
            h.Cell().Background("#4A148C").Text("Qtd").Bold().FontColor("#FFFFFF").FontSize(7);
            h.Cell().Background("#4A148C").Text("Item de Despesa").Bold().FontColor("#FFFFFF").FontSize(7);
            for (int j = startMes; j < endMes; j++)
                h.Cell().Background("#4A148C").Text(header.GetMonthLabel(j)).Bold().FontColor("#FFFFFF").FontSize(7).AlignCenter();
            h.Cell().Background("#4A148C").Text("Total").Bold().FontColor("#FFFFFF").FontSize(7).AlignCenter();
        });

        foreach (var item in items)
        {
            item.EnsureMonthCapacity(totalMeses);
            t.Cell().Text(item.ElementoDespesa.ToString()).FontSize(7);
            t.Cell().Text(item.Quantidade.ToString()).FontSize(7).AlignCenter();
            t.Cell().Text(item.ItemDespesa).FontSize(7);

            for (int j = startMes; j < endMes; j++)
            {
                var pra = item.GetPRA(j, vtp) * 100m;
                t.Cell().Background(pra > 0 ? "#FFF9C4" : "#FFFFFF").Text(pra > 0 ? $"{(int)Math.Round(pra)}%" : "0%").FontSize(7).AlignCenter();
            }

            var totalPRA = item.GetTotalPRA(vtp) * 100m;
            t.Cell().Text(totalPRA > 0 ? $"{(int)Math.Round(totalPRA)}%" : "0%").Bold().FontSize(7).AlignCenter();
        }

        // Total row with PA
        bool isEndPage = endMes == totalMeses;
        var totalBg = isEndPage ? (paTotal <= 15 ? "#c8e6c9" : "#ffcdd2") : "#E8EAF6";
        t.Cell().ColumnSpan(3).Background(totalBg).Text("TOTAL").Bold().FontSize(7);
        for (int j = startMes; j < endMes; j++)
        {
            decimal colPA = items.Sum(i => i.GetPRA(j, vtp)) * 100m;
            t.Cell().Background(totalBg).Text(colPA > 0 ? $"{(int)Math.Round(colPA)}%" : "0%").Bold().FontSize(7).AlignCenter();
        }

        if (isEndPage)
            t.Cell().Background(totalBg).Text($"{(int)Math.Round(paTotal)}%").Bold().FontSize(7).AlignCenter();
        else
            t.Cell().Background(totalBg).Text("").FontSize(7);
    }

    private static void AddHeaderCell(TableDescriptor t, string label, string value)
    {
        t.Cell().Text(label).Bold().FontSize(7);
        t.Cell().Text(value).FontSize(7);
    }
}
