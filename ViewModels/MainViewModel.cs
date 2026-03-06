using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DemonstrativoAferição.Models;
using DemonstrativoAferição.Services;
using Microsoft.Win32;

namespace DemonstrativoAferição.ViewModels;

public enum AppPage { Header, Instrucoes, ConciliacaoBancaria, Previsto, Executado, Alteracao }

public partial class MainViewModel : ObservableObject
{
    // ── Serviços ─────────────────────────────────────────────────────
    public readonly CalculationService Calc = new();
    private readonly JsonPersistenceService _json = new();
    private readonly ValidationService _validation;
    private readonly PdfExportService _pdf;
    private readonly CsvExportService _csv;

    // ── Estado geral ─────────────────────────────────────────────────
    [ObservableProperty] private AppPage _currentPage = AppPage.Header;
    [ObservableProperty] private int _selectedTabIndex;
    [ObservableProperty] private string _currentFilePath = string.Empty;
    [ObservableProperty] private bool _isDirty;

    partial void OnSelectedTabIndexChanged(int value) => CurrentPage = (AppPage)value;

    // ── Header (formulário) ──────────────────────────────────────────
    [ObservableProperty] private string _nomeOSC = string.Empty;
    [ObservableProperty] private string _nomeProjeto = string.Empty;
    [ObservableProperty] private string _numeroTermo = string.Empty;
    [ObservableProperty] private string _processoSEI = string.Empty;
    [ObservableProperty] private decimal _valorTotalPrevisto;
    [ObservableProperty] private decimal _valorTotalRepassado;
    [ObservableProperty] private decimal _valorAplicacao;
    [ObservableProperty] private DateTime _dataInicio = new(DateTime.Today.Year, 1, 1);
    [ObservableProperty] private DateTime _dataFim = new(DateTime.Today.Year, 12, 31);

    // Total de meses calculado
    public int TotalMeses
    {
        get
        {
            var m = ((DataFim.Year - DataInicio.Year) * 12) + DataFim.Month - DataInicio.Month + 1;
            return Math.Max(1, m);
        }
    }

    /// <summary>True quando todos os campos obrigatórios do cabeçalho estão preenchidos.</summary>
    public bool IsHeaderComplete =>
        !string.IsNullOrWhiteSpace(NomeOSC) &&
        !string.IsNullOrWhiteSpace(NomeProjeto) &&
        ValorTotalPrevisto > 0 &&
        DataFim > DataInicio;

    // ── Paginação de meses ───────────────────────────────────────────
    private const int MonthsPerPage = 12;
    [ObservableProperty] private int _monthPageIndex;

    public int TotalMonthPages => (int)Math.Ceiling((double)TotalMeses / MonthsPerPage);
    public bool CanGoNextMonth => MonthPageIndex < TotalMonthPages - 1;
    public bool CanGoPrevMonth => MonthPageIndex > 0;
    public string MonthPageLabel => $"Meses {MonthPageIndex * MonthsPerPage + 1}–{Math.Min((MonthPageIndex + 1) * MonthsPerPage, TotalMeses)} de {TotalMeses}";

    // ── Cabeçalhos de coluna visíveis ────────────────────────────────
    public List<string> VisibleMonthHeaders
    {
        get
        {
            var header = BuildHeader();
            var start = MonthPageIndex * MonthsPerPage;
            var end = Math.Min(start + MonthsPerPage, TotalMeses);
            var list = new List<string>();
            for (int j = start; j < end; j++)
                list.Add(header.GetMonthLabel(j));
            return list;
        }
    }

    // ── Linhas das tabelas ───────────────────────────────────────────
    public ObservableCollection<BudgetRowViewModel> PrevistoRows { get; } = new();
    public ObservableCollection<BudgetRowViewModel> ExecutadoRows { get; } = new();
    public ObservableCollection<AlteracaoRowViewModel> AlteracaoRows { get; } = new();

    // ── Totais por coluna visível (para rodapé das tabelas) ──────────
    [ObservableProperty] private ObservableCollection<string> _previstoColTotals = new();
    [ObservableProperty] private ObservableCollection<string> _executadoColTotals = new();
    [ObservableProperty] private ObservableCollection<string> _alteracaoColTotals = new();
    [ObservableProperty] private string _previstoGrandTotal = "R$ 0,00";
    [ObservableProperty] private string _executadoGrandTotal = "R$ 0,00";
    [ObservableProperty] private string _alteracaoGrandTotal = "0%";
    // ── Re-seleção de linha após operações de grid ─────────────────
    [ObservableProperty] private BudgetRowViewModel? _rowToSelect;
    // ── PA e alertas ─────────────────────────────────────────────────
    [ObservableProperty] private decimal _paTotal;
    [ObservableProperty] private string _paMessage = string.Empty;
    [ObservableProperty] private ValidationStatus _paStatus = ValidationStatus.Ok;
    [ObservableProperty] private string _validationWarnings = string.Empty;
    [ObservableProperty] private bool _hasWarnings;

    public MainViewModel()
    {
        _validation = new ValidationService(Calc);
        _pdf = new PdfExportService(Calc);
        _csv = new CsvExportService(Calc);
    }

    // ── Comandos de navegação entre páginas ──────────────────────────

    [RelayCommand]
    private void GoToPage(string page)
    {
        if (page == nameof(AppPage.Previsto) && CurrentPage == AppPage.Header)
            ApplyHeaderToModel();
        CurrentPage = Enum.Parse<AppPage>(page);
        SelectedTabIndex = (int)CurrentPage;
    }

    [RelayCommand]
    private void NextMonthPage()
    {
        if (!CanGoNextMonth) return;
        MonthPageIndex++;
        RefreshPageOnAllRows();
    }

    [RelayCommand]
    private void PrevMonthPage()
    {
        if (!CanGoPrevMonth) return;
        MonthPageIndex--;
        RefreshPageOnAllRows();
    }

    partial void OnMonthPageIndexChanged(int value)
    {
        OnPropertyChanged(nameof(CanGoNextMonth));
        OnPropertyChanged(nameof(CanGoPrevMonth));
        OnPropertyChanged(nameof(MonthPageLabel));
        OnPropertyChanged(nameof(VisibleMonthHeaders));
    }

    partial void OnDataInicioChanged(DateTime value) => RefreshDateDependencies(false);
    partial void OnDataFimChanged(DateTime value)    => RefreshDateDependencies(true);

    private void RefreshDateDependencies(bool checkTruncation)
    {
        int newTotal = TotalMeses;

        // Garante que todas as linhas existentes tenham capacidade para o novo total
        foreach (var r in PrevistoRows)  r.GetModel().EnsureMonthCapacity(newTotal);
        foreach (var r in ExecutadoRows) r.GetModel().EnsureMonthCapacity(newTotal);

        // Corrige o índice de página se for além do novo total
        if (MonthPageIndex >= TotalMonthPages)
            MonthPageIndex = Math.Max(0, TotalMonthPages - 1);

        // Notifica as propriedades derivadas
        OnPropertyChanged(nameof(TotalMeses));
        OnPropertyChanged(nameof(TotalMonthPages));
        OnPropertyChanged(nameof(CanGoNextMonth));
        OnPropertyChanged(nameof(CanGoPrevMonth));
        OnPropertyChanged(nameof(MonthPageLabel));
        OnPropertyChanged(nameof(VisibleMonthHeaders));
        OnPropertyChanged(nameof(IsHeaderComplete));

        // Avisa se há dados preenchidos além do novo limite
        if (checkTruncation && PrevistoRows.Count > 0)
        {
            bool hasDataBeyond = PrevistoRows
                .Select(r => r.GetModel())
                .Any(m =>
                    (m.ValoresPrevisto.Count  > newTotal && m.ValoresPrevisto.Skip(newTotal).Any(v => v != 0m)) ||
                    (m.ValoresExecutado.Count > newTotal && m.ValoresExecutado.Skip(newTotal).Any(v => v != 0m)));

            if (hasDataBeyond)
                MessageBox.Show(
                    $"⚠ Atenção: há valores preenchidos nos meses além do mês {newTotal}.\n\n" +
                    "Esses dados não serão excluídos, mas ficarão fora do intervalo visível.\n" +
                    "Para acessá-los novamente, restaure o período original.",
                    "Dados fora do período",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void RefreshPageOnAllRows()
    {
        int offset = MonthPageIndex * MonthsPerPage;
        foreach (var r in PrevistoRows) r.SetPage(offset);
        foreach (var r in ExecutadoRows) r.SetPage(offset);
        foreach (var r in AlteracaoRows) r.SetPage(offset);
        RecalculateTotals();
    }

    // ── Gerenciamento de linhas ──────────────────────────────────────

    [RelayCommand]
    private void AddItem()
    {
        var item = new ExpenseItem();
        item.EnsureMonthCapacity(TotalMeses);

        var prevRow = new BudgetRowViewModel(item, false, OnExecutadoChanged);
        prevRow.LoadFromModel();
        PrevistoRows.Add(prevRow);

        var execRow = new BudgetRowViewModel(item, true, OnExecutadoChanged);
        execRow.LoadFromModel();
        ExecutadoRows.Add(execRow);

        var altRow = new AlteracaoRowViewModel(item, Calc, ValorTotalPrevisto);
        AlteracaoRows.Add(altRow);

        int offset = MonthPageIndex * MonthsPerPage;
        prevRow.SetPage(offset);
        execRow.SetPage(offset);
        altRow.SetPage(offset);
        IsDirty = true;
    }

    /// <summary>Adiciona item apenas na aba Executado (linha em verde — não existe em Previsto).</summary>
    [RelayCommand]
    private void AddExecutadoItem()
    {
        var item = new ExpenseItem();
        item.EnsureMonthCapacity(TotalMeses);

        var execRow = new BudgetRowViewModel(item, true, OnExecutadoChanged) { IsExecutadoOnly = true };
        execRow.LoadFromModel();
        ExecutadoRows.Add(execRow);

        var altRow = new AlteracaoRowViewModel(item, Calc, ValorTotalPrevisto);
        AlteracaoRows.Add(altRow);

        int offset = MonthPageIndex * MonthsPerPage;
        execRow.SetPage(offset);
        altRow.SetPage(offset);
        IsDirty = true;
    }

    // ── Mover linhas para cima/baixo e inserir entre linhas ──────────

    [RelayCommand]
    private void MoveItemUp(BudgetRowViewModel? row)
    {
        if (row == null) return;
        MoveRow(row, -1);
    }

    [RelayCommand]
    private void MoveItemDown(BudgetRowViewModel? row)
    {
        if (row == null) return;
        MoveRow(row, +1);
    }

    private void MoveRow(BudgetRowViewModel row, int direction)
    {
        int pIdx = IndexById(PrevistoRows, row.Id);
        int eIdx = IndexById(ExecutadoRows, row.Id);

        if (pIdx >= 0)
        {
            int newP = pIdx + direction;
            if (newP < 0 || newP >= PrevistoRows.Count) return;
            PrevistoRows.Move(pIdx, newP);
        }
        if (eIdx >= 0)
        {
            int newE = eIdx + direction;
            if (newE < 0 || newE >= ExecutadoRows.Count) return;
            ExecutadoRows.Move(eIdx, newE);
        }

        // AlteracaoRows segue a mesma ordem de Executado
        var aIdx = -1;
        for (int i = 0; i < AlteracaoRows.Count; i++)
            if (AlteracaoRows[i].Id == row.Id) { aIdx = i; break; }
        if (aIdx >= 0)
        {
            int newA = aIdx + direction;
            if (newA >= 0 && newA < AlteracaoRows.Count)
                AlteracaoRows.Move(aIdx, newA);
        }

        // Sinaliza a View para re-selecionar esta linha
        RowToSelect = null;
        RowToSelect = row;

        IsDirty = true;
    }

    [RelayCommand]
    private void InsertItemBefore(BudgetRowViewModel? row)
    {
        int insertIdx = row != null ? IndexById(PrevistoRows, row.Id) : PrevistoRows.Count;
        if (insertIdx < 0) insertIdx = PrevistoRows.Count;

        var item = new ExpenseItem();
        item.EnsureMonthCapacity(TotalMeses);
        int offset = MonthPageIndex * MonthsPerPage;

        var prevRow = new BudgetRowViewModel(item, false, OnExecutadoChanged);
        prevRow.LoadFromModel();
        prevRow.SetPage(offset);
        PrevistoRows.Insert(insertIdx, prevRow);

        int eInsert = row != null ? IndexById(ExecutadoRows, row.Id) : ExecutadoRows.Count;
        if (eInsert < 0) eInsert = ExecutadoRows.Count;
        var execRow = new BudgetRowViewModel(item, true, OnExecutadoChanged);
        execRow.LoadFromModel();
        execRow.SetPage(offset);
        ExecutadoRows.Insert(eInsert, execRow);

        int aInsert = eInsert < AlteracaoRows.Count ? eInsert : AlteracaoRows.Count;
        var altRow = new AlteracaoRowViewModel(item, Calc, ValorTotalPrevisto);
        altRow.SetPage(offset);
        AlteracaoRows.Insert(aInsert, altRow);

        // Sinaliza a View para selecionar a nova linha
        RowToSelect = null;
        RowToSelect = prevRow;

        IsDirty = true;
    }

    private static int IndexById(ObservableCollection<BudgetRowViewModel> list, Guid id)
    {
        for (int i = 0; i < list.Count; i++)
            if (list[i].Id == id) return i;
        return -1;
    }

    [RelayCommand]
    private void RemoveItem(BudgetRowViewModel? row)
    {
        if (row == null) return;

        if (row.IsExecutadoOnly)
        {
            // Remove apenas de Executado e Alteração
            var eRow = ExecutadoRows.FirstOrDefault(r => r.Id == row.Id);
            if (eRow != null) ExecutadoRows.Remove(eRow);
            var aRow = AlteracaoRows.FirstOrDefault(r => r.Id == row.Id);
            if (aRow != null) AlteracaoRows.Remove(aRow);
        }
        else
        {
            // Remove de todas as três tabelas
            int idx = -1;
            for (int i = 0; i < PrevistoRows.Count; i++)
                if (PrevistoRows[i].Id == row.Id) { idx = i; break; }
            if (idx < 0) return;

            PrevistoRows.RemoveAt(idx);
            var eRow2 = ExecutadoRows.FirstOrDefault(r => r.Id == row.Id);
            if (eRow2 != null) ExecutadoRows.Remove(eRow2);
            var aRow2 = AlteracaoRows.FirstOrDefault(r => r.Id == row.Id);
            if (aRow2 != null) AlteracaoRows.Remove(aRow2);
        }

        RecalculateTotals();
        IsDirty = true;
    }

    // ── Callback de alteração nos executados ─────────────────────────

    private void OnExecutadoChanged()
    {
        // Atualiza overruns nas linhas executado
        foreach (var r in ExecutadoRows) r.SetPage(MonthPageIndex * MonthsPerPage);
        // Recalcula % de alteração
        foreach (var r in AlteracaoRows) r.Refresh(ValorTotalPrevisto);
        RecalculateTotals();
        RunValidations();
        IsDirty = true;
    }

    // ── Cálculo de totais das colunas ────────────────────────────────

    private void RecalculateTotals()
    {
        int start = MonthPageIndex * MonthsPerPage;
        int end = Math.Min(start + MonthsPerPage, TotalMeses);
        var vtp = ValorTotalPrevisto;
        var models = PrevistoRows.Select(r => r.GetModel()).ToList();

        PrevistoColTotals.Clear();
        ExecutadoColTotals.Clear();
        AlteracaoColTotals.Clear();

        for (int j = start; j < end; j++)
        {
            decimal pCol = models.Sum(m => j < m.ValoresPrevisto.Count ? m.ValoresPrevisto[j] : 0m);
            decimal eCol = models.Sum(m => j < m.ValoresExecutado.Count ? m.ValoresExecutado[j] : 0m);
            decimal aCol = models.Sum(m => m.GetPRA(j, vtp));
            PrevistoColTotals.Add($"R$ {pCol:N2}");
            ExecutadoColTotals.Add($"R$ {eCol:N2}");
            AlteracaoColTotals.Add(aCol > 0 ? $"{(int)Math.Round(aCol * 100)}%" : "0%");
        }

        PrevistoGrandTotal = $"R$ {models.Sum(m => m.TotalPrevisto):N2}";
        ExecutadoGrandTotal = $"R$ {models.Sum(m => m.TotalExecutado):N2}";

        var data = BuildProjectData();
        PaTotal = Calc.CalculatePATotal(data);
        var palabel = $"{PaTotal * 100:F2}%";
        AlteracaoGrandTotal = $"{(int)Math.Round(PaTotal * 100)}%";

        var paVal = _validation.ValidatePALimit(data);
        PaStatus = paVal.Status;
        PaMessage = paVal.Message;
    }

    // ── Validações ───────────────────────────────────────────────────

    private void RunValidations()
    {
        var data = BuildProjectData();
        var errors = _validation.ValidateAll(data);
        var warnings = string.Join("\n", errors.Select(e => $"• {e.Message}"));
        ValidationWarnings = warnings;
        HasWarnings = errors.Count > 0;
    }

    // ── Arquivos: Novo / Abrir / Salvar ─────────────────────────────

    [RelayCommand]
    private void NewProject()
    {
        if (IsDirty && MessageBox.Show(
            "Há alterações não salvas. Deseja descartar?",
            "Novo Projeto", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;

        ClearAll();
        CurrentPage = AppPage.Header;
    }

    [RelayCommand]
    private async Task OpenProject()
    {
        var dlg = new OpenFileDialog
        {
            Title = "Abrir Demonstrativo de Aferição",
            Filter = JsonPersistenceService.FileFilter
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var data = await _json.LoadAsync(dlg.FileName);
            LoadFromProjectData(data);
            CurrentFilePath = dlg.FileName;
            IsDirty = false;
            CurrentPage = AppPage.Previsto;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao abrir arquivo:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task SaveProject()
    {
        if (string.IsNullOrEmpty(CurrentFilePath))
        {
            await SaveProjectAs();
            return;
        }
        try
        {
            var data = BuildProjectData();
            await _json.SaveAsync(data, CurrentFilePath);
            IsDirty = false;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao salvar:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private async Task SaveProjectAs()
    {
        var dlg = new SaveFileDialog
        {
            Title = "Salvar Demonstrativo de Aferição",
            Filter = JsonPersistenceService.FileFilter,
            FileName = string.IsNullOrEmpty(NomeProjeto) ? "demonstrativo" : NomeProjeto
        };
        if (dlg.ShowDialog() != true) return;
        CurrentFilePath = dlg.FileName;
        await _json.SaveAsync(BuildProjectData(), dlg.FileName);
        IsDirty = false;
    }

    // ── Exportação ───────────────────────────────────────────────────

    [RelayCommand]
    private void ExportPdf()
    {
        var missing = _validation.GetMissingJustificativas(
            PrevistoRows.Select(r => r.GetModel()).ToList(),
            ValorTotalPrevisto, TotalMeses).ToList();

        if (missing.Any())
        {
            var msg = "Existem justificativas pendentes:\n" + string.Join("\n", missing.Take(5));
            if (MessageBox.Show(msg + "\n\nExportar mesmo assim?",
                "Justificativas Pendentes", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
        }

        var dlg = new SaveFileDialog
        {
            Title = "Exportar PDF",
            Filter = "PDF (*.pdf)|*.pdf",
            FileName = string.IsNullOrEmpty(NomeProjeto) ? "demonstrativo" : NomeProjeto
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            _pdf.Export(BuildProjectData(), dlg.FileName);
            MessageBox.Show("PDF exportado com sucesso!", "Exportação", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao exportar PDF:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void ExportCsv()
    {
        if (!IsHeaderComplete)
        {
            MessageBox.Show(
                "Preencha todos os campos do Cabeçalho antes de exportar o CSV.\n\nCampos obrigatórios: Nome da OSC, Nome do Projeto, Valor Total Previsto (> 0) e datas válidas.",
                "Cabeçalho Incompleto", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new SaveFileDialog
        {
            Title = "Exportar CSV (ZIP)",
            Filter = CsvExportService.FileFilter,
            FileName = string.IsNullOrEmpty(NomeProjeto) ? "demonstrativo" : NomeProjeto
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            _csv.ExportZip(BuildProjectData(), dlg.FileName);
            MessageBox.Show("CSV exportado com sucesso!", "Exportação", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Erro ao exportar CSV:\n{ex.Message}", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    // ── Helpers ──────────────────────────────────────────────────────

    private ProjectHeader BuildHeader() => new()
    {
        NomeOSC = NomeOSC,
        NomeProjeto = NomeProjeto,
        NumeroTermo = NumeroTermo,
        ProcessoSEI = ProcessoSEI,
        ValorTotalPrevisto = ValorTotalPrevisto,
        ValorTotalRepassado = ValorTotalRepassado,
        ValorAplicacao = ValorAplicacao,
        DataInicio = DataInicio,
        DataFim = DataFim
    };

    private ProjectData BuildProjectData()
    {
        var data = new ProjectData { Header = BuildHeader() };
        data.Items = PrevistoRows.Select(r => r.GetModel()).ToList();
        return data;
    }

    private void ApplyHeaderToModel()
    {
        // Garante que todas as linhas têm meses suficientes após alterar datas
        foreach (var r in PrevistoRows) r.GetModel().EnsureMonthCapacity(TotalMeses);
        foreach (var r in ExecutadoRows) r.GetModel().EnsureMonthCapacity(TotalMeses);
        OnPropertyChanged(nameof(TotalMeses));
        OnPropertyChanged(nameof(TotalMonthPages));
        OnPropertyChanged(nameof(MonthPageLabel));
        OnPropertyChanged(nameof(VisibleMonthHeaders));
        RecalculateTotals();
    }

    private void LoadFromProjectData(ProjectData data)
    {
        ClearAll();

        NomeOSC = data.Header.NomeOSC;
        NomeProjeto = data.Header.NomeProjeto;
        NumeroTermo = data.Header.NumeroTermo;
        ProcessoSEI = data.Header.ProcessoSEI;
        ValorTotalPrevisto = data.Header.ValorTotalPrevisto;
        ValorTotalRepassado = data.Header.ValorTotalRepassado;
        ValorAplicacao = data.Header.ValorAplicacao;
        DataInicio = data.Header.DataInicio;
        DataFim = data.Header.DataFim;

        int totalMeses = data.Header.TotalMeses;
        foreach (var item in data.Items)
        {
            item.EnsureMonthCapacity(totalMeses);
            var prev = new BudgetRowViewModel(item, false, OnExecutadoChanged);
            prev.LoadFromModel();
            prev.SetPage(0);
            PrevistoRows.Add(prev);

            var exec = new BudgetRowViewModel(item, true, OnExecutadoChanged);
            exec.LoadFromModel();
            exec.SetPage(0);
            ExecutadoRows.Add(exec);

            var alt = new AlteracaoRowViewModel(item, Calc, data.Header.ValorTotalPrevisto);
            alt.SetPage(0);
            AlteracaoRows.Add(alt);
        }

        MonthPageIndex = 0;
        RecalculateTotals();
        RunValidations();
    }

    private void ClearAll()
    {
        PrevistoRows.Clear();
        ExecutadoRows.Clear();
        AlteracaoRows.Clear();
        NomeOSC = string.Empty;
        NomeProjeto = string.Empty;
        NumeroTermo = string.Empty;
        ProcessoSEI = string.Empty;
        ValorTotalPrevisto = 0;
        ValorTotalRepassado = 0;
        ValorAplicacao = 0;
        DataInicio = new DateTime(DateTime.Today.Year, 1, 1);
        DataFim = new DateTime(DateTime.Today.Year, 12, 31);
        MonthPageIndex = 0;
        PaTotal = 0;
        PaMessage = string.Empty;
        ValidationWarnings = string.Empty;
        HasWarnings = false;
        CurrentFilePath = string.Empty;
        IsDirty = false;
    }
}
