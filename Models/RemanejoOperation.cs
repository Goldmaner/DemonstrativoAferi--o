using System;

namespace DemonstrativoAferição.Models;

/// <summary>
/// Registro auditável de uma operação de remanejamento.
/// Persiste no JSON para garantir acumulatividade do PA entre sessões.
/// </summary>
public class RemanejoOperation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime DataOperacao { get; set; } = DateTime.Now;

    /// <summary>Item de origem (fonte dos recursos remanejados).</summary>
    public Guid? IdOrigem { get; set; }
    public string NomeOrigem { get; set; } = string.Empty;

    /// <summary>Item de destino (receptor dos recursos).</summary>
    public Guid? IdDestino { get; set; }
    public string NomeDestino { get; set; } = string.Empty;

    /// <summary>PRA da operação específica (% desta alteração).</summary>
    public decimal PRASalvo { get; set; }

    /// <summary>PA acumulado no momento em que esta operação foi registrada.</summary>
    public decimal PASalvo { get; set; }

    public string Justificativa { get; set; } = string.Empty;

    /// <summary>Se usou rendimentos financeiros, registra o valor absoluto (PRA = 0%).</summary>
    public decimal ValorRendimentosUtilizados { get; set; }

    /// <summary>Data em que a Unidade Gestora foi notificada (boa prática).</summary>
    public DateTime? DataNotificacaoUG { get; set; }
}
