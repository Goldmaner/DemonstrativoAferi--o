using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using DemonstrativoAferição.Models;

namespace DemonstrativoAferição.ViewModels;

/// <summary>
/// ViewModel de uma linha da tabela Previsto/Executado.
/// Expõe as 12 colunas visíveis da página atual (C01–C12) como propriedades observáveis.
/// Projeto interno usa os arrays completos ValoresPrevisto/ValoresExecutado.
/// </summary>
public partial class BudgetRowViewModel : ObservableObject
{
    private readonly ExpenseItem _model;
    private int _pageOffset;
    private readonly bool _isExecutado;
    private Action? _onValueChanged;

    /// <summary>Lista estática de opções para o campo Elemento de Despesa.</summary>
    public static readonly IReadOnlyList<string> ElementoDespesaOptions =
        Models.ElementoDespesaOptions.All;

    public BudgetRowViewModel(ExpenseItem model, bool isExecutado, Action? onValueChanged = null)
    {
        _model = model;
        _isExecutado = isExecutado;
        _onValueChanged = onValueChanged;
    }

    public Guid Id => _model.Id;

    /// <summary>True quando este item foi adicionado diretamente em Executado (não existe em Previsto).</summary>
    public bool IsExecutadoOnly { get; init; }

    public string ElementoDespesa
    {
        get => _model.ElementoDespesa;
        set
        {
            if (_model.ElementoDespesa == value) return;
            _model.ElementoDespesa = value;
            OnPropertyChanged();
        }
    }

    [ObservableProperty] private int _quantidade;
    partial void OnQuantidadeChanged(int value) => _model.Quantidade = value;

    [ObservableProperty] private string _itemDespesa = string.Empty;
    partial void OnItemDespesaChanged(string value) => _model.ItemDespesa = value;

    public void LoadFromModel()
    {
        Quantidade = _model.Quantidade;
        ItemDespesa = _model.ItemDespesa;
    }

    // ── 12 colunas visíveis (C01–C12) ──────────────────────────────
    private List<decimal> ActiveValues =>
        _isExecutado ? _model.ValoresExecutado : _model.ValoresPrevisto;

    private decimal GetC(int slot) // slot 0–11 dentro da página
    {
        int idx = _pageOffset + slot;
        return idx < ActiveValues.Count ? ActiveValues[idx] : 0m;
    }

    private void SetC(int slot, decimal value)
    {
        int idx = _pageOffset + slot;
        while (ActiveValues.Count <= idx) ActiveValues.Add(0m);
        ActiveValues[idx] = value;
        NotifySlot(slot);
        OnPropertyChanged(nameof(Total));
        _onValueChanged?.Invoke();
    }

    private void NotifySlot(int slot) =>
        OnPropertyChanged($"C{(slot + 1):D2}");

    public decimal C01 { get => GetC(0); set => SetC(0, value); }
    public decimal C02 { get => GetC(1); set => SetC(1, value); }
    public decimal C03 { get => GetC(2); set => SetC(2, value); }
    public decimal C04 { get => GetC(3); set => SetC(3, value); }
    public decimal C05 { get => GetC(4); set => SetC(4, value); }
    public decimal C06 { get => GetC(5); set => SetC(5, value); }
    public decimal C07 { get => GetC(6); set => SetC(6, value); }
    public decimal C08 { get => GetC(7); set => SetC(7, value); }
    public decimal C09 { get => GetC(8); set => SetC(8, value); }
    public decimal C10 { get => GetC(9); set => SetC(9, value); }
    public decimal C11 { get => GetC(10); set => SetC(10, value); }
    public decimal C12 { get => GetC(11); set => SetC(11, value); }

    public decimal Total =>
        _isExecutado ? _model.ValoresExecutado.Sum() : _model.ValoresPrevisto.Sum();

    public bool IsOverrun(int slot) => _isExecutado && _model.IsOverrun(_pageOffset + slot);

    // Quais colunas de slot são overrun (para highlight visual)
    public bool Over01 => IsOverrun(0);
    public bool Over02 => IsOverrun(1);
    public bool Over03 => IsOverrun(2);
    public bool Over04 => IsOverrun(3);
    public bool Over05 => IsOverrun(4);
    public bool Over06 => IsOverrun(5);
    public bool Over07 => IsOverrun(6);
    public bool Over08 => IsOverrun(7);
    public bool Over09 => IsOverrun(8);
    public bool Over10 => IsOverrun(9);
    public bool Over11 => IsOverrun(10);
    public bool Over12 => IsOverrun(11);

    /// <summary>Muda a página (primeiro mês visível) e notifica todas as colunas.</summary>
    public void SetPage(int pageOffset)
    {
        _pageOffset = pageOffset;
        for (int i = 0; i < 12; i++)
        {
            NotifySlot(i);
            OnPropertyChanged($"Over{(i + 1):D2}");
        }
        OnPropertyChanged(nameof(Total));
    }

    public string Justificativa01 { get => GetJust(0); set => SetJust(0, value); }
    public string Justificativa02 { get => GetJust(1); set => SetJust(1, value); }
    public string Justificativa03 { get => GetJust(2); set => SetJust(2, value); }
    public string Justificativa04 { get => GetJust(3); set => SetJust(3, value); }
    public string Justificativa05 { get => GetJust(4); set => SetJust(4, value); }
    public string Justificativa06 { get => GetJust(5); set => SetJust(5, value); }
    public string Justificativa07 { get => GetJust(6); set => SetJust(6, value); }
    public string Justificativa08 { get => GetJust(7); set => SetJust(7, value); }
    public string Justificativa09 { get => GetJust(8); set => SetJust(8, value); }
    public string Justificativa10 { get => GetJust(9); set => SetJust(9, value); }
    public string Justificativa11 { get => GetJust(10); set => SetJust(10, value); }
    public string Justificativa12 { get => GetJust(11); set => SetJust(11, value); }

    private string GetJust(int slot)
    {
        int idx = _pageOffset + slot;
        return idx < _model.Justificativas.Count ? _model.Justificativas[idx] : string.Empty;
    }
    private void SetJust(int slot, string value)
    {
        int idx = _pageOffset + slot;
        while (_model.Justificativas.Count <= idx) _model.Justificativas.Add(string.Empty);
        _model.Justificativas[idx] = value;
    }

    /// <summary>Cola um valor (decimal) diretamente em um slot de mês visível (0-based na página atual).</summary>
    public void PasteToMonthSlot(int slot, decimal value) => SetC(slot, value);

    public ExpenseItem GetModel() => _model;
}
