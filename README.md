# Demonstrativo de Aferição de Remanejamento Orçamentário

Aplicação desktop Windows para geração e controle do **Demonstrativo de Aferição de Remanejamento Orçamentário** de OSCs (Organizações da Sociedade Civil) conveniadas com a Prefeitura de São Paulo.

---

## Funcionalidades

- **Cabeçalho**: registro dos dados do projeto (OSC, nome, VTP, valor repassado, rendimentos e período)
- **Tabela Previsto**: lançamento dos valores mensais planejados por elemento e item de despesa
- **Tabela Executado**: lançamento dos valores mensais realizados (espelha o Previsto; itens extras aparecem em verde)
- **% de Alteração**: cálculo automático de PRA e PA com destaque visual e alerta de limite de 15%
- **Exportação PDF**: demonstrativo paginado (máx. 12 meses/página), com justificativas e log de rendimentos
- **Exportação CSV**: arquivo ZIP com três planilhas (previsto, executado, alteração)
- **Persistência**: salvar/abrir projetos no formato `.daf.json`
- **Colar do Excel**: suporte a `Ctrl+V` direto das células do Excel nas tabelas

---

## Regras de negócio principais

| Conceito | Definição |
|---|---|
| **VTP** | Valor Total Previsto — denominador constante de todos os cálculos |
| **PRA** | Percentual de Remanejamento do período: `max(0, (Executado − Previsto) / VTP)` |
| **PA** | Percentual Acumulado: soma dos PRAs de todos os itens e meses |
| **Limite de autonomia** | PA ≤ 15% — acima disso é necessário Termo Aditivo |
| **Rendimentos** | Valor de aplicação financeira; PRA = 0% (não entra no cálculo) |

---

## Requisitos

- **Windows 10 ou superior** (aplicação WPF)
- **.NET 8 SDK** — [download](https://dotnet.microsoft.com/download/dotnet/8.0) (necessário apenas para compilar/desenvolver)

---

## Como executar

### Modo desenvolvimento (terminal)

```powershell
$env:PATH = [System.Environment]::GetEnvironmentVariable("PATH","Machine")
dotnet run --project ".\DemonstrativoAferição"
```

### Gerar executável `.exe` standalone

```powershell
$env:PATH = [System.Environment]::GetEnvironmentVariable("PATH","Machine")
dotnet publish ".\DemonstrativoAferição" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o ".\publish"
```

O arquivo `DemonstrativoAferição.exe` será gerado em `.\publish\`. Basta dar duplo clique — não exige .NET instalado na máquina do usuário final.

---

## Estrutura do projeto

```
DemonstrativoAferição/
├── Models/
│   ├── Enums.cs                  # ElementoDespesaOptions, ValidationStatus
│   ├── ExpenseItem.cs            # Linha de despesa (previsto + executado por mês)
│   ├── ProjectData.cs            # Raiz do arquivo .daf.json
│   ├── ProjectHeader.cs          # Cabeçalho do projeto
│   └── RemanejoOperation.cs      # Log de operações PA (auditoria)
├── Services/
│   ├── CalculationService.cs     # Fórmulas PRA e PA
│   ├── ValidationService.cs      # Regras de validação (15%, cronograma, zeragem)
│   ├── JsonPersistenceService.cs # Salvar/abrir .daf.json
│   ├── PdfExportService.cs       # Exportação PDF paginado (QuestPDF)
│   └── CsvExportService.cs       # Exportação CSV em ZIP (CsvHelper)
├── ViewModels/
│   ├── MainViewModel.cs          # Orquestrador principal (MVVM)
│   ├── BudgetRowViewModel.cs     # Linha das tabelas Previsto/Executado
│   └── AlteracaoRowViewModel.cs  # Linha da tabela % de Alteração (read-only)
├── Views/
│   └── HeaderFormView.xaml(.cs)  # UserControl do formulário de cabeçalho
├── Converters/                   # Value converters XAML
├── MainWindow.xaml(.cs)          # Janela principal com TabControl
├── App.xaml(.cs)                 # Startup, cultura pt-BR, recursos globais
└── DemonstrativoAferição.csproj
```

---

## Dependências NuGet

| Pacote | Versão | Uso |
|---|---|---|
| `CommunityToolkit.Mvvm` | 8.3.2 | MVVM com source generators |
| `QuestPDF` | 2024.10.4 | Exportação PDF |
| `CsvHelper` | 33.0.1 | Exportação CSV |

---

## Formato do arquivo de projeto (`.daf.json`)

O arquivo salvo é um JSON com a seguinte estrutura raiz:

```json
{
  "Header": { "NomeOSC": "...", "NomeProjeto": "...", "ValorTotalPrevisto": 0.0, ... },
  "Items": [
    {
      "Id": "...",
      "ElementoDespesa": "Pessoal",
      "Quantidade": 1,
      "ItemDespesa": "...",
      "ValoresPrevisto": [0.0, ...],
      "ValoresExecutado": [0.0, ...],
      "Justificativas": ["", ...]
    }
  ]
}
```

---

## Licença

Uso interno — Fundo de Apoio à Família (FAF) / Prefeitura de São Paulo.
