using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using DemonstrativoAferição.Models;
using DemonstrativoAferição.Services;

namespace DemonstrativoAferição.ViewModels;

/// <summary>Read-only ViewModel para a linha de % de Alteração.</summary>
public partial class AlteracaoRowViewModel : ObservableObject
{
    private readonly ExpenseItem _model;
    private readonly CalculationService _calc;
    private decimal _vtp;
    private int _pageOffset;

    public AlteracaoRowViewModel(ExpenseItem model, CalculationService calc, decimal vtp)
    {
        _model = model;
        _calc = calc;
        _vtp = vtp;
    }

    public Guid Id => _model.Id;
    public string ElementoDespesa => _model.ElementoDespesa;
    public int Quantidade => _model.Quantidade;
    public string ItemDespesa => _model.ItemDespesa;

    private decimal GetPRA(int slot)
    {
        int idx = _pageOffset + slot;
        return _model.GetPRA(idx, _vtp);
    }

    public string C01 => FormatPRA(GetPRA(0));
    public string C02 => FormatPRA(GetPRA(1));
    public string C03 => FormatPRA(GetPRA(2));
    public string C04 => FormatPRA(GetPRA(3));
    public string C05 => FormatPRA(GetPRA(4));
    public string C06 => FormatPRA(GetPRA(5));
    public string C07 => FormatPRA(GetPRA(6));
    public string C08 => FormatPRA(GetPRA(7));
    public string C09 => FormatPRA(GetPRA(8));
    public string C10 => FormatPRA(GetPRA(9));
    public string C11 => FormatPRA(GetPRA(10));
    public string C12 => FormatPRA(GetPRA(11));

    // True quando a célula tem PRA > 0 (para destacar fundo levemente amarelo)
    public bool HasPRA01 => GetPRA(0) > 0;
    public bool HasPRA02 => GetPRA(1) > 0;
    public bool HasPRA03 => GetPRA(2) > 0;
    public bool HasPRA04 => GetPRA(3) > 0;
    public bool HasPRA05 => GetPRA(4) > 0;
    public bool HasPRA06 => GetPRA(5) > 0;
    public bool HasPRA07 => GetPRA(6) > 0;
    public bool HasPRA08 => GetPRA(7) > 0;
    public bool HasPRA09 => GetPRA(8) > 0;
    public bool HasPRA10 => GetPRA(9) > 0;
    public bool HasPRA11 => GetPRA(10) > 0;
    public bool HasPRA12 => GetPRA(11) > 0;

    public string Total => FormatPRA(_model.GetTotalPRA(_vtp));

    public void SetPage(int pageOffset)
    {
        _pageOffset = pageOffset;
        for (int i = 1; i <= 12; i++)
        {
            OnPropertyChanged($"C{i:D2}");
            OnPropertyChanged($"HasPRA{i:D2}");
        }
        OnPropertyChanged(nameof(Total));
    }

    public void Refresh(decimal vtp)
    {
        _vtp = vtp;
        SetPage(_pageOffset);
    }

    private static string FormatPRA(decimal pra) =>
        pra > 0 ? $"{(int)Math.Round(pra * 100)}%" : "0%";
}
