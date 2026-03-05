using System.Collections.Generic;
using System.Linq;
using DemonstrativoAferição.Models;

namespace DemonstrativoAferição.Services;

public record ValidationResult(bool IsValid, ValidationStatus Status, string Message);

public class ValidationService
{
    private readonly CalculationService _calc;
    public ValidationService(CalculationService calc) => _calc = calc;

    /// <summary>
    /// Valida o status de PA: Autonomia (≤15%) ou Bloqueio (>15%).
    /// </summary>
    public ValidationResult ValidatePALimit(ProjectData data)
    {
        var pa = _calc.CalculatePATotal(data) * 100m;
        if (pa <= 15m)
            return new ValidationResult(true, ValidationStatus.Autonomia,
                $"Remanejamento dentro do limite de autonomia ({pa:F2}%). " +
                "Registre a justificativa no Demonstrativo de Aferição.");

        return new ValidationResult(false, ValidationStatus.Bloqueio,
            $"ATENÇÃO: Limite de 15% excedido ({pa:F2}%). " +
            "Requer consulta e anuência prévia da Unidade Gestora.");
    }

    /// <summary>
    /// Hard Block: detecta redistribuição entre meses sem alterar o total do item.
    /// </summary>
    public ValidationResult ValidateCronograma(ExpenseItem itemAtual, ExpenseItem itemOriginal)
    {
        if (itemOriginal == null)
            return new ValidationResult(true, ValidationStatus.Ok, string.Empty);

        if (itemAtual.HasCronogramaChange(itemOriginal))
            return new ValidationResult(false, ValidationStatus.Cronograma,
                "Alteração detectada no Cronograma de Desembolso. Necessário Termo Aditivo, " +
                "independentemente do percentual de remanejamento.");

        return new ValidationResult(true, ValidationStatus.Ok, string.Empty);
    }

    /// <summary>
    /// Hard Block: impede zeramento de item sem justificativa explícita.
    /// </summary>
    public ValidationResult ValidateItemZeroing(ExpenseItem item)
    {
        if (item.TotalExecutado == 0 && item.TotalPrevisto > 0)
            return new ValidationResult(false, ValidationStatus.Bloqueio,
                $"Vedação de Exclusão: o item '{item.ItemDespesa}' foi zerado. " +
                "É proibido zerar um item sem anuência expressa da Unidade Gestora.");

        return new ValidationResult(true, ValidationStatus.Ok, string.Empty);
    }

    /// <summary>
    /// Valida que o total executado não ultrapassa Valor Repassado + Rendimentos.
    /// </summary>
    public ValidationResult ValidateGlobalBudget(ProjectData data)
    {
        var totalExec = _calc.CalculateTotalExecutado(data.Items);
        var teto = data.Header.ValorTotalRepassado + data.Header.ValorAplicacao;
        if (totalExec > teto)
            return new ValidationResult(false, ValidationStatus.Bloqueio,
                $"Total executado (R$ {totalExec:N2}) excede o limite disponível " +
                $"(Repassado R$ {data.Header.ValorTotalRepassado:N2} + " +
                $"Rendimentos R$ {data.Header.ValorAplicacao:N2} = R$ {teto:N2}).");

        return new ValidationResult(true, ValidationStatus.Ok, string.Empty);
    }

    /// <summary>
    /// Valida que o total previsto não ultrapassa o VTP.
    /// </summary>
    public ValidationResult ValidateTotalPrevisto(ProjectData data)
    {
        var totalPrev = _calc.CalculateTotalPrevisto(data.Items);
        if (totalPrev > data.Header.ValorTotalPrevisto)
            return new ValidationResult(false, ValidationStatus.Bloqueio,
                $"Total previsto (R$ {totalPrev:N2}) excede o VTP " +
                $"(R$ {data.Header.ValorTotalPrevisto:N2}).");

        return new ValidationResult(true, ValidationStatus.Ok, string.Empty);
    }

    /// <summary>
    /// Valida que todos os itens com PRA > 0 têm justificativa preenchida.
    /// </summary>
    public IEnumerable<string> GetMissingJustificativas(List<ExpenseItem> items, decimal vtp, int totalMeses)
    {
        foreach (var item in items)
        {
            item.EnsureMonthCapacity(totalMeses);
            for (int j = 0; j < totalMeses; j++)
            {
                var pra = item.GetPRA(j, vtp);
                if (pra > 0 && string.IsNullOrWhiteSpace(item.Justificativas[j]))
                    yield return $"Justificativa pendente: {item.ItemDespesa} — Mês {j + 1}";
            }
        }
    }

    /// <summary>
    /// Executa todas as validações e retorna a lista de problemas encontrados.
    /// </summary>
    public List<ValidationResult> ValidateAll(ProjectData data, List<ExpenseItem>? originais = null)
    {
        var results = new List<ValidationResult>();

        results.Add(ValidatePALimit(data));
        results.Add(ValidateGlobalBudget(data));
        results.Add(ValidateTotalPrevisto(data));

        foreach (var item in data.Items)
        {
            results.Add(ValidateItemZeroing(item));
            if (originais != null)
            {
                var original = originais.FirstOrDefault(o => o.Id == item.Id);
                if (original != null)
                    results.Add(ValidateCronograma(item, original));
            }
        }

        return results.Where(r => !r.IsValid).ToList();
    }
}
