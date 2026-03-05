namespace DemonstrativoAferição.Models;

/// <summary>Opções fixas para o campo Elemento de Despesa.</summary>
public static class ElementoDespesaOptions
{
    public static readonly string[] All =
    [
        "Pessoal",
        "Materiais",
        "Administrativas",
        "Serviços de Terceiros",
        "Outras Despesas",
        "Imobilizado",
        "Implantação"
    ];
}

public enum ValidationStatus
{
    Autonomia,   // PA <= 15%
    Bloqueio,    // PA > 15%
    Cronograma,  // Alteração de cronograma detectada
    Ok
}
