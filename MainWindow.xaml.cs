using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Collections.Generic;
using System.ComponentModel;
using DemonstrativoAferição.ViewModels;
using QuestPDF.Infrastructure;

namespace DemonstrativoAferição;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;

    // Mapeia os 12 slots de coluna para os DataGridTextColumn de Previsto, Executado e Alteração
    private List<DataGridTextColumn> _prevCols = [];
    private List<DataGridTextColumn> _execCols = [];
    private List<DataGridTextColumn> _altCols = [];

    public MainWindow()
    {
        // Licença QuestPDF Community
        QuestPDF.Settings.License = LicenseType.Community;

        InitializeComponent();

        _vm = new MainViewModel();
        DataContext = _vm;

        // Coletar as 12 colunas de meses de cada grid (offset 3 = após Elemento, Qtd, Item)
        for (int i = 0; i < 12; i++)
        {
            _prevCols.Add((DataGridTextColumn)PrevistoGrid.Columns[3 + i]);
            _execCols.Add((DataGridTextColumn)ExecutadoGrid.Columns[3 + i]);
            _altCols.Add((DataGridTextColumn)AlteracaoGrid.Columns[3 + i]);
        }

        // Registrar handlers de colar do Excel
        PrevistoGrid.PreviewKeyDown  += DataGrid_PasteFromExcel;
        ExecutadoGrid.PreviewKeyDown += DataGrid_PasteFromExcel;

        // Ouvir mudanças no ViewModel para atualizar cabeçalhos de coluna
        _vm.PropertyChanged += OnVmPropertyChanged;

        // Inicializar cabeçalhos
        UpdateMonthColumnHeaders();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.MonthPageIndex)
                           or nameof(MainViewModel.DataInicio)
                           or nameof(MainViewModel.DataFim))
        {
            UpdateMonthColumnHeaders();
        }

        // Após mover ou inserir linha, re-seleciona a linha no grid Previsto
        if (e.PropertyName == nameof(MainViewModel.RowToSelect) && _vm.RowToSelect != null)
        {
            Dispatcher.InvokeAsync(() =>
            {
                PrevistoGrid.SelectedItem = _vm.RowToSelect;
                PrevistoGrid.ScrollIntoView(_vm.RowToSelect);
            }, System.Windows.Threading.DispatcherPriority.Background);
        }
    }

    // ── Colar do Excel (Ctrl+V) ──────────────────────────────────────
    private void DataGrid_PasteFromExcel(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.V || (Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        if (sender is not DataGrid dg) return;

        var text = Clipboard.GetText();
        if (string.IsNullOrEmpty(text)) return;

        // Excel copia valores como TSV (Tab-Separated Values)
        var rows = text.TrimEnd('\r', '\n').Split('\n');
        int startRow = dg.SelectedIndex;
        if (startRow < 0) return;

        // Achar o índice da coluna selecionada dentro de DataGrid.Columns
        var currentCol = dg.CurrentCell.Column;
        if (currentCol == null) return;
        int startColIdx = dg.Columns.IndexOf(currentCol);

        var items = dg.ItemsSource as ObservableCollection<BudgetRowViewModel>;
        if (items == null) return;

        var ptBR = new CultureInfo("pt-BR");

        for (int r = 0; r < rows.Length && (startRow + r) < items.Count; r++)
        {
            var cells = rows[r].TrimEnd('\r').Split('\t');
            var rowVm = items[startRow + r];

            for (int c = 0; c < cells.Length; c++)
            {
                int colIdx = startColIdx + c;
                var cellText = cells[c].Trim();
                if (string.IsNullOrEmpty(cellText)) continue;

                // Coluna 0 = Elemento, 1 = Qtd, 2 = Item de Despesa
                if (colIdx == 0) { rowVm.ElementoDespesa = cellText; continue; }
                if (colIdx == 1) { if (int.TryParse(cellText, out int q)) rowVm.Quantidade = q; continue; }
                if (colIdx == 2) { rowVm.ItemDespesa = cellText; continue; }

                // Colunas de meses começam no índice 3 (após Elemento, Qtd, Item)
                int monthSlot = colIdx - 3; // 0-based dentro da página atual
                if (monthSlot < 0 || monthSlot > 11) continue;

                // Tenta pt-BR (vírgula como decimal) e depois invariant (ponto como decimal)
                if (!decimal.TryParse(cellText, NumberStyles.Number, ptBR, out decimal val))
                    decimal.TryParse(cellText, NumberStyles.Number, CultureInfo.InvariantCulture, out val);

                rowVm.PasteToMonthSlot(monthSlot, val);
            }
        }

        e.Handled = true;
    }

    private void UpdateMonthColumnHeaders()
    {
        var headers = _vm.VisibleMonthHeaders;
        for (int i = 0; i < 12; i++)
        {
            string header = i < headers.Count ? headers[i] : string.Empty;
            var vis = i < headers.Count ? Visibility.Visible : Visibility.Collapsed;

            _prevCols[i].Header = header;
            _prevCols[i].Visibility = vis;

            _execCols[i].Header = header;
            _execCols[i].Visibility = vis;

            _altCols[i].Header = header;
            _altCols[i].Visibility = vis;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (_vm.IsDirty)
        {
            var result = MessageBox.Show(
                "Há alterações não salvas. Deseja sair sem salvar?",
                "Sair", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.No)
                e.Cancel = true;
        }
        base.OnClosing(e);
    }
}
