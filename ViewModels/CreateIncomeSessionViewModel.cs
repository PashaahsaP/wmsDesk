using ExcelFileParser;
using Microsoft.Win32;
using Newtonsoft.Json;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using WmsDesk.Classes;
using WmsDesk.Converter;
using WmsDesk.Enums;
using WmsDesk.Windows;


namespace WmsDesk.ViewModels
{
    internal class CreateIncomeSessionViewModel : INotifyPropertyChanged, IState
    {
        public Filter Filter { get; set; } = new Filter(new List<IncomeItemEntity>(), new List<Barcode>());
        private readonly Window _window;
        private static readonly Client _client = new Client();
        private readonly string _ip;

        private string _tbText = "";
        private bool _isSupplierSelected;
        private bool _isBusy;
        private bool _hasBatches;
        private bool _hasExpirationDates;
        private bool _hasTE;
        private bool _forceShowExtraColumns;
        private bool _showManualTE;
        private bool _showManualBatch;
        private bool _showManualExpDate;
        private ObservableCollection<IncomeItemVm> _catalogItems = new();
        private ObservableCollection<Supplier> _suppliers = new();
        private ObservableCollection<IncomeLineVm> _items = new();
        private Supplier _selectedSupplier;
        private Cell _selectedCell;
        private IncomeLineVm _selectedLine;
        private DateTime? _date;

        public string TbText
        {
            get => _tbText;
            set
            {
                _tbText = value;
                Filter.Sort = _tbText;
                _catalogItems = Filter.Apply();
                OnPropertyChanged();
                OnPropertyChanged(nameof(CatalogItems));
            }
        }
        public bool ForceShowExtraColumns
        {
            get => _forceShowExtraColumns;
            set
            {
                _forceShowExtraColumns = value;
                OnPropertyChanged();
                UpdateDynamicColumnsVisibility();
            }
        }
        public ObservableCollection<IncomeLineVm> Items
        {
            get => _items;
            set { _items = value; OnPropertyChanged(); }
        }

        public ObservableCollection<IncomeItemVm> CatalogItems
        {
            get => _catalogItems;
            set { _catalogItems = value; OnPropertyChanged(); }
        }
         

        public List<IncomeItemEntity> CatalogData { get; set; } = new();

        public ObservableCollection<Supplier> Suppliers
        {
            get => _suppliers;
            set { _suppliers = value; OnPropertyChanged(); }
        }

        public Supplier SelectedSupplier
        {
            get => _selectedSupplier;
            set
            {
                _selectedSupplier = value;
                if (value == null)
                {
                    IsSupplierSelected = false;
                    OnPropertyChanged();
                    return;
                }

                var isEnabled = Suppliers.Any(item => item.Id == value.Id);
                if (isEnabled)
                {
                    var selectedItems = CatalogData.Where(item => item.SupplierId == value.Id).ToList();
                    CatalogItems = new ObservableCollection<IncomeItemVm>(selectedItems.ToVmList());
                }
                IsSupplierSelected = isEnabled;
                OnPropertyChanged();
            }
        }

        public Cell SelectedCell
        {
            get => _selectedCell;
            set { _selectedCell = value; OnPropertyChanged(); }
        }

        public IncomeLineVm SelectedLine
        {
            get => _selectedLine;
            set { _selectedLine = value; OnPropertyChanged(); }
        }

        public DateTime? Date
        {
            get => _date;
            set { _date = value; OnPropertyChanged(); }
        }

        public List<Cell> Cells { get; set; } = new();
        public List<CellTypes> ParsedCellTypes { get; set; } = new();
        public List<Barcode> Barcodes { get; set; } = new();

        public bool IsSupplierSelected
        {
            get => _isSupplierSelected;
            set { _isSupplierSelected = value; OnPropertyChanged(); }
        }

        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }

        public bool HasBatches
        {
            get => _hasBatches;
            set { _hasBatches = value; OnPropertyChanged(); }
        }

        public bool HasExpirationDates
        {
            get => _hasExpirationDates;
            set { _hasExpirationDates = value; OnPropertyChanged(); }
        }

        public bool HasTE
        {
            get => _hasTE;
            set { _hasTE = value; OnPropertyChanged(); }
        }
        public bool ShowManualTE
        {
            get => _showManualTE;
            set { _showManualTE = value; OnPropertyChanged(); UpdateDynamicColumnsVisibility(); }
        }
        public bool ShowManualBatch
        {
            get => _showManualBatch;
            set { _showManualBatch = value; OnPropertyChanged(); UpdateDynamicColumnsVisibility(); }
        }
        public bool ShowManualExpDate
        {
            get => _showManualExpDate;
            set { _showManualExpDate = value; OnPropertyChanged(); UpdateDynamicColumnsVisibility(); }
        }
        public PageStates PageState => PageStates.CreateIncomeSessionPage;
        public ICommand toggleExtraColumns { get; }
        public ICommand clearItems { get; }
        public ICommand createSession { get; }
        public ICommand loadFile { get; }
        public ICommand removeLine { get; }
        public ICommand refreshCommand { get; }

        public CreateIncomeSessionViewModel(string catalogAndSuppliers, string suppliers, string barcodes, string incomeCells, string cellTypes, Window window)
        {
            var jsonIp = File.ReadAllText("config.json");
            var setting = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonIp);
            _ip = setting["Ip"].Trim();
            _window = window;

            clearItems = new RelayCommand(o =>
            {
                Items.Clear();
                UpdateDynamicColumnsVisibility();
            });

            removeLine = new RelayCommand(o =>
            {
                if (o is IncomeLineVm line)
                {
                    Items.Remove(line);
                    UpdateDynamicColumnsVisibility();
                }
            });
            toggleExtraColumns = new RelayCommand(o => ForceShowExtraColumns = !ForceShowExtraColumns);
            createSession = new RelayCommand(async o => await CommitSessionAsync());
            loadFile = new RelayCommand(async o => await LoadFileAsync());
            refreshCommand = new RelayCommand(async o => await RefreshCatalogAsync());

            InitData(catalogAndSuppliers, suppliers, barcodes, incomeCells, cellTypes);
        }
            private void InitData(string catalogAndSuppliers, string suppliers, string barcodes, string incomeCells, string cellTypes)
        {
            var supplierData = JsonConvert.DeserializeObject<ObservableCollection<Supplier>>(suppliers) ?? new();
            foreach (var item in supplierData) Suppliers.Add(item);

            var parsedIncomeCells = JsonConvert.DeserializeObject<List<Cell>>(incomeCells) ?? new();
            Cells.AddRange(parsedIncomeCells);
            Filter.Cells = Cells;

            ParsedCellTypes = JsonConvert.DeserializeObject<List<CellTypes>>(cellTypes) ?? new();

            var parsedData = JsonConvert.DeserializeObject<ObservableCollection<IncomeItemEntity>>(catalogAndSuppliers) ?? new();
            foreach (var item in parsedData)
            {
                var sup = Suppliers.FirstOrDefault(inner => inner.Id == item.SupplierId);
                if (sup != null) item.SupplierName = sup.Name;

                CatalogData.Add(item);
                CatalogItems.Add(item.ToVm());
            }
            Filter.Items = CatalogData.ToList();

            var parsedBarcodes = JsonConvert.DeserializeObject<ObservableCollection<Barcode>>(barcodes) ?? new();
            Barcodes.AddRange(parsedBarcodes);
        }
        private void UpdateDynamicColumnsVisibility()
        {
            HasBatches = ShowManualBatch || Items.Any(x => !string.IsNullOrWhiteSpace(x.Batch));
            HasExpirationDates = ShowManualExpDate || Items.Any(x => !string.IsNullOrWhiteSpace(x.ExpirationDate));
            HasTE = ShowManualTE || Items.Any(x => !string.IsNullOrWhiteSpace(x.TE));
        }
        private async Task RefreshCatalogAsync()
        {
            var lastTime = CatalogData.Count > 0 ? CatalogData.Max(item => item.UpdatedAt) : 0;
            var result = await _client.GetAllCatalogsWithSuppliers(_ip, lastTime);
            var parsedResult = JsonConvert.DeserializeObject<ObservableCollection<IncomeItemEntity>>(result) ?? new();

            foreach (var item in parsedResult)
            {
                var sup = Suppliers.FirstOrDefault(inner => inner.Id == item.SupplierId);
                if (sup != null) item.SupplierName = sup.Name;

                CatalogData.Add(item);
                CatalogItems.Add(item.ToVm());
            }

            Filter.Items = CatalogData.ToList();
            Filter.Sort = _tbText;
            CatalogItems = Filter.Apply();
        }

        // 1. Загрузка файла и серверная валидация одним запросом
        private async Task LoadFileAsync()
        {
            if (SelectedSupplier == null)
            {
                MessageBox.Show("Сначала выберите поставщика.");
                return;
            }

            var dialog = new OpenFileDialog();
            if (dialog.ShowDialog() != true) return;

            var reader = new FileReader(dialog.FileName);
            var innerDialog = new CreateSessionByExcelFile(new CreateSessionByExcelFileViewModel(reader.Tables[0].FileType), reader);
            innerDialog.Owner = _window;

            if (innerDialog.ShowDialog() == true && innerDialog.Result != null)
            {
                IsBusy = true;
                try
                {
                    var linesToPreview = innerDialog.Result.Select(item => new
                    {
                        sku = item.Sku,
                        barcode = item.Barcode,
                        name = item.Name,
                        te = item.TE,
                        batch = item.Batch,
                        expirationDate = item.ExpirationDate?.ToString("yyyy-MM-dd") ?? "",
                        count = item.Count
                    }).ToList();

                    var previewLines = await _client.PreviewIncomeSessionAsync(SelectedSupplier.Id, linesToPreview, _ip);
                    Items = new ObservableCollection<IncomeLineVm>(previewLines);
                    UpdateDynamicColumnsVisibility();
                }
                finally
                {
                    IsBusy = false;
                }
            }
        }

        // 2. Ручное добавление товара из списка каталога
        public void OnCatalogItemClicked(IncomeItemEntity catalogItem)
        {
            if (catalogItem == null) return;

            // Если в catalog.other заданы настройки учёта — автоматически показываем колонки
            if (!string.IsNullOrWhiteSpace(catalogItem.Other))
            {
                if (catalogItem.Other.Contains("batch", StringComparison.OrdinalIgnoreCase)) ShowManualBatch = true;
                if (catalogItem.Other.Contains("expiration", StringComparison.OrdinalIgnoreCase)) ShowManualExpDate = true;
                if (catalogItem.Other.Contains("te", StringComparison.OrdinalIgnoreCase)) ShowManualTE = true;
            }

            // Не схлопываем строки, если у существующей строки уже заполнены ТЕ, партия, срок годности или доп. поля
            var existing = Items.FirstOrDefault(x =>
                x.CatalogId == catalogItem.CatalogId &&
                string.IsNullOrEmpty(x.TE) &&
                string.IsNullOrEmpty(x.Batch) &&
                string.IsNullOrEmpty(x.ExpirationDate) &&
                (x.OtherFields == null || x.OtherFields.Count == 0) &&
                !x.IsError);

            if (existing != null)
            {
                existing.Count += 1;
            }
            else
            {
                Items.Add(new IncomeLineVm
                {
                    CatalogId = catalogItem.CatalogId,
                    Sku = catalogItem.Sku,
                    Name = catalogItem.Name,
                    Count = 1,
                    Status = IncomeLineStatus.Ready
                });
            }
            UpdateDynamicColumnsVisibility();

        }

        // 3. Двойной клик по красной строке (ручная привязка ненайденного товара)
        public void OnLineDoubleClicked(IncomeLineVm line)
        {
            if (line == null || !line.IsError) return;

            if (line.Status == IncomeLineStatus.NotFoundInCatalog)
            {
                var catalogDialog = new AddItemWindow(
                    new ObservableCollection<IncomeItemEntity>(CatalogItems.ToEntityList(CatalogData)),
                    CatalogData);
                catalogDialog.Owner = _window;

                if (catalogDialog.ShowDialog() == true && catalogDialog.orderItem != null)
                {
                    line.CatalogId = catalogDialog.orderItem.CatalogId;
                    line.Sku = catalogDialog.orderItem.Sku;
                    line.Name = catalogDialog.orderItem.Name;
                    line.Status = IncomeLineStatus.Ready;
                    line.Message = string.Empty;
                }
            }
        }

        // 4. Финальное атомарное сохранение приёмки
        private async Task CommitSessionAsync()
        {
            if (SelectedSupplier == null)
            {
                MessageBox.Show("Выберите поставщика.");
                return;
            }
            if (SelectedCell == null)
            {
                MessageBox.Show("Выберите ячейку приёмки.");
                return;
            }
            if (Items.Count == 0 || Items.Any(x => x.IsError))
            {
                MessageBox.Show("Исправьте все красные строки перед созданием заявки.");
                return;
            }

            IsBusy = true;
            try
            {
                var payloadItems = Items.Select(x => new
                {
                    catalogId = x.CatalogId,
                    count = x.Count,
                    te = x.TE,
                    batch = x.Batch,
                    expirationDate = x.ExpirationDate,
                    other = x.OtherFields // Dictionary<string, string> — попадёт напрямую в goods.other
                }).ToList();

                var result = await _client.CommitIncomeSessionAsync(SelectedSupplier.Id, SelectedCell.Id, payloadItems, _ip);
                if (result.Success)
                {
                    MessageBox.Show("Заявка на приёмку успешно создана!");
                    Items.Clear();
                    SelectedCell = null;
                    Date = null;
                    UpdateDynamicColumnsVisibility();
                }
                else
                {
                    MessageBox.Show($"Не удалось создать заявку: {result.Error}");
                }
            }
            finally
            {
                IsBusy = false;
            }
        }

        

        public static async Task<CreateIncomeSessionViewModel> CreateAsync(Window window)
        {
            var jsonIp = File.ReadAllText("config.json");
            var setting = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonIp);
            var ip = setting["Ip"].Trim();

            var catalogAndSuppliers = await _client.GetAllCatalogsWithSuppliers(ip, 0);
            var suppliers = await _client.GetSuppliers(ip);
            var barcodes = await _client.GetBarcodes(ip);
            var incomeCells = await _client.GetIncomeCells(ip);
            var cellTypes = await _client.GetCellTypes(ip);

            return new CreateIncomeSessionViewModel(catalogAndSuppliers, suppliers, barcodes, incomeCells, cellTypes, window);
        }

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged([CallerMemberName] string propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
      
    }
}

/*
 * Это если добавилось новое поле серийный номер к примеру в свойство other
Шаг	Слой / Файл	Что нужно сделать
1. Парсер файлов	FileReader.cs (или диалог маппинга колонок CreateSessionByExcelFile)	Сам FileReader читает все колонки автоматически. Новое поле нужно добавить только в маппинг колонок в CreateSessionByExcelFileViewModel (чтобы пользователь мог сопоставить колонку из Excel/PDF с новым полем) и в модель результата innerDialog.Result.
2. Модель строки (WPF)	IncomeLineVm.cs	Добавить новое свойство (например, public string SerialNumber { get; set; }) с вызовом OnPropertyChanged(), если поле редактируется в интерфейсе.
3. ViewModel страницы (WPF)	CreateIncomeSessionViewModel.cs	1. Добавить флаг видимости колонки: HasSerialNumbers и переключатель ShowManualSerialNumber.
2. Обновить условие в UpdateDynamicColumnsVisibility().
3. Добавить проверку на пустоту в OnCatalogItemClicked() (чтобы строки с разными значениями нового поля не объединялись).
4. Передать новое поле в запросах LoadFileAsync() (для /preview) и CommitSessionAsync() (для /commit).
4. Разметка интерфейса (WPF)	CreateIncomeSessionPage.xaml	1. Добавить колонку <DataGridTextColumn Header="..." Binding="{Binding SerialNumber, UpdateSourceTrigger=PropertyChanged}" Visibility="{Binding Data.HasSerialNumbers, Source={StaticResource Proxy}, Converter={StaticResource BoolToVis}}"/>.
2. Добавить <CheckBox Content="..." IsChecked="{Binding ShowManualSerialNumber}"/> для ручного включения колонки.
5. API предпросмотра (Node.js)	server.js -> POST /income_session/preview	Пробросить поле из входного line в каждый возвращаемый объект previewResult (во все 4 ветки return: NotFoundInCatalog, InvalidTE, TeAlreadyInUse, Ready), чтобы оно не затёрлось после валидации.
6. API сохранения (Node.js)	server.js -> POST /income_session/commit	Добавить сохранение нового поля в объект otherObj перед вставкой в таблицу goods.
7. Чтение остатков (Node.js)	server.js -> getAvailableGoods() (опционально)	Если новое поле понадобится при сборке/инвентаризации — достать его из parsedOther (например, `serialNumber: parsedOther.serialNumber

 */