using ExcelFileParser;
using Microsoft.Win32;
using Newtonsoft.Json;
using Serilog;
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
    public enum LineStatus
    {
        Ready,              // Всё ок, товар зарезервирован в плане
        InsufficientStock,  // Не хватает на складе или в указанной ТЕ (красная строка)
        NotFoundInCatalog   // Нет в каталоге по SKU/ШК (красная строка)
    }

    // Универсальная строка в нижнем списке заявки (предпросмотр)
    public class AssemblyLineVm : INotifyPropertyChanged
    {
        private int _requiredCount;
        private bool _isSelected;
        private LineStatus _status;
        private string _message;

        public string GoodsId { get; set; }      // Заполнено, если выбрана конкретная запись goods
        public string CatalogId { get; set; }
        public string Sku { get; set; }
        public string Barcode { get; set; }
        public string Name { get; set; }
        public string CellId { get; set; }
        public string CellName { get; set; }     // Ячейка или ТЕ
        public string TE { get; set; }
        public string Batch { get; set; }        // Из goods.other (если есть)
        public string ExpirationDate { get; set; } // Из goods.other (если есть)
        public Dictionary<string, object> ParsedOther { get; set; } = new();
        public int RequiredCount
        {
            get => _requiredCount;
            set { _requiredCount = value; OnPropertyChanged(); }
        }

        public LineStatus Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsError)); }
        }

        public bool IsError => Status != LineStatus.Ready;

        public string Message
        {
            get => _message;
            set { _message = value; OnPropertyChanged(); }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }
        public string OtherSummary => ParsedOther == null || ParsedOther.Count == 0
            ? string.Empty
            : string.Join(", ", ParsedOther
        .Where(kv => kv.Key != "batch" && kv.Key != "expirationDate" && kv.Value != null)
        .Select(kv => $"{kv.Key}: {kv.Value}"));
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    // Строка в модальном окне ручного выбора остатков (PickStockDialog)
    public class AvailableStockVm : INotifyPropertyChanged
    {
        private int _takeCount;

        public string Id { get; set; }           // goods.id
        public string CatalogId { get; set; }
        public string CellId { get; set; }
        public string CellName { get; set; }     // Название ячейки или ТЕ
        public string TeName { get; set; }
        public int Amount { get; set; }          // Доступно на остатке
        public string Batch { get; set; }
        public string ExpirationDate { get; set; }

        public int TakeCount
        {
            get => _takeCount;
            set
            {
                // Не даем взять больше, чем есть в ячейке, и меньше 0
                _takeCount = Math.Max(0, Math.Min(value, Amount));
                OnPropertyChanged();
            }
        }
        [JsonProperty("parsedOther")]
        public Dictionary<string, object> ParsedOther { get; set; } = new();

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    public class SessionItem
    {
        public string Id { get; set; }
        public string SessionId { get; set; }
        public string GoodsId { get; set; }
        public string CellId { get; set; }
        public int Status { get; set; }
        public long StartedAt { get; set; }
        public long FinishedAt { get; set; }
        public long CreatedAt { get; set; }

        // Конструктор для инициализации всех полей
        public SessionItem(
            string id,
            string sessionId,
            string goodsId,
            string cellId,
            int status,
            long startedAt,
            long finishedAt,
            long createdAt)
        {
            Id = id;
            SessionId = sessionId;
            GoodsId = goodsId;
            CellId = cellId;
            Status = status;
            StartedAt = startedAt;
            FinishedAt = finishedAt;
            CreatedAt = createdAt;
        }
    }

    internal class CreateAssemblySessionViewModel : INotifyPropertyChanged, IState
    {
        public Filter Filter { get; set; } = new Filter(new List<IncomeItemEntity>(), new List<Barcode>());
        private Window _window;
        private int _supplier;
        private static readonly Client _client = new Client();
        private readonly string _ip;
        private string _tbText = "";
        private bool _isSupplierSelected = false;
        private ObservableCollection<IncomeItemVm> _borkItems = new ObservableCollection<IncomeItemVm>();
        private ObservableCollection<Supplier> _suppliers = new ObservableCollection<Supplier>();
        private ObservableCollection<AssemblyLineVm> _items;
        private Supplier _selectedSupplier;
        private DateTime? _date = new DateTime?();
        private bool _isBusy;
        private bool _hasBatches;
        private bool _hasExpirationDates;
        private AssemblyLineVm _selectedLine;

        private MainViewModel vm;

        public string TbText
        {
            get
            {
                return _tbText;
            }
            set
            {
                _tbText = value;
                Filter.Sort = _tbText;
                _borkItems = Filter.Apply();
                OnPropertyChanged(nameof(TbText));
                OnPropertyChanged(nameof(CatalogItems));

            }
        }
        public int Supplier { get => _supplier; set { _supplier = value; } }
        public ObservableCollection<AssemblyLineVm> Items
        {
            get => _items;
            set
            {
                _items = value;
                OnPropertyChanged(nameof(Items));
            }
        }
        public List<CatalogItemBase> CatalogBorkItems { get; set; }
        public List<Batch> Batches { get; set; } = new List<Batch>();
        public List<CellTypes> ParsedCellTypes { get; set; } = new List<CellTypes>();
        public ObservableCollection<IncomeItemVm> CatalogItems
        {
            get
            {
                return _borkItems;
            }
            set
            {
                _borkItems = value;
                OnPropertyChanged(nameof(CatalogItems));
            }
        }
        public List<IncomeItemEntity> CatalogData { get; set; } = new List<IncomeItemEntity>();
        public ObservableCollection<Supplier> Suppliers
        {
            get
            {
                return _suppliers;
            }
            set
            {
                _suppliers = value;
                OnPropertyChanged(nameof(Suppliers));
            }
        }
        public Supplier SelectedSupplier
        {
            get
            {
                return _selectedSupplier;
            }
            set
            {
                _selectedSupplier = value;
                var isEnabled = Suppliers.Any(item =>
                    item.Name == value.Name
                );
                if (isEnabled)
                {
                    var selectedItems = CatalogData.Where(item => item.SupplierId == value.Id).ToList();
                    CatalogItems = new ObservableCollection<IncomeItemVm>(selectedItems.ToVmList());
                }
                IsSupplierSelected = isEnabled;
                OnPropertyChanged(nameof(SelectedSupplier));
            }
        }
         
        public Cell SelectedCell { get; set; }
        public DateTime? Date
        {
            get
            {
                return _date;
            }
            set
            {
                _date = value;
                OnPropertyChanged(nameof(Date));
            }
        }
        public List<Cell> IncomeCells { get; set; } = new List<Cell>();
        public List<Cell> Cells { get; set; } = new List<Cell>();
        public List<Cell> AllCells { get; set; } = new List<Cell>();
        public List<Barcode> Barcodes { get; set; } = new List<Barcode>();
        public bool IsSupplierSelected
        {
            get
            {
                return _isSupplierSelected;
            }
            set
            {
                _isSupplierSelected = value;
                OnPropertyChanged(nameof(IsSupplierSelected));
            }
        }
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                _isBusy = value;
                OnPropertyChanged(nameof(IsBusy));
            }
        }
        public AssemblyLineVm SelectedLine
        {
            get => _selectedLine;
            set { _selectedLine = value; OnPropertyChanged(nameof(SelectedLine)); }
        }
        public bool HasBatches
        {
            get => _hasBatches;
            set
            {
                _hasBatches = value;
                OnPropertyChanged(nameof(HasBatches));
            }
        }

        public bool HasExpirationDates
        {
            get => _hasExpirationDates;
            set
            {
                _hasExpirationDates = value;
                OnPropertyChanged(nameof(HasExpirationDates));
            }
        }
        public PageStates PageState => PageStates.CreateAssemblySessionPage;



        public ICommand RemoveLineCommand { get; }

        public ICommand clearItems { get; set; }
        public ICommand createSession { get; set; }
        public ICommand loadFile { get; set; }
        public ICommand removeLine { get; set; }



        public CreateAssemblySessionViewModel(string catalogAndSuppliers, string suppliers, string barcodes, string outcomeCells, string batches, string cellTypes, Window window, string cells)
        {
            var jsonIp = File.ReadAllText("config.json");
            var setting = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonIp);
            _ip = setting["Ip"].Trim();
            _window = window;
            Items = new ObservableCollection<AssemblyLineVm>();
            
            RemoveLineCommand = new RelayCommand(o =>
            {
                if (o is AssemblyLineVm line)
                {
                    Items.Remove(line);
                    UpdateDynamicColumnsVisibility();
                }
            });
            clearItems = new RelayCommand(o =>
            {
                Items.Clear();
                UpdateDynamicColumnsVisibility();
            });
            createSession = new RelayCommand(async o => await CommitSessionAsync());
            loadFile = new RelayCommand(async o =>
            {
                OpenFileDialog dialog = new OpenFileDialog();
                bool? result = dialog.ShowDialog();

                if (result == true)
                {
                    string path = dialog.FileName;
                    var reader = new FileReader(path);
                    var innerDialog = new CreateSessionByExcelFile(
                        new CreateSessionByExcelFileViewModel(reader.Tables[0].FileType),
                        reader);
                    innerDialog.Owner = _window;

                    bool? innerResult = innerDialog.ShowDialog();
                    if (innerResult == true && innerDialog.Result != null)
                    {
                        IsBusy = true;
                        try
                        {
                            // Превращаем распарсенные строки в легкий DTO для сервера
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

                            // Сервер сам подбирает остатки по FEFO и возвращает готовый план предпросмотра
                            var previewLines = await _client.PreviewAssemblySessionAsync(SelectedSupplier.Id, linesToPreview, _ip);
                            Items = new ObservableCollection<AssemblyLineVm>(previewLines);
                            UpdateDynamicColumnsVisibility();
                        }
                        finally
                        {
                            IsBusy = false;
                        }
                    }
                }
            });
            removeLine = new RelayCommand(o =>
            {
                if (o is AssemblyLineVm line)
                {
                    Items.Remove(line);
                    UpdateDynamicColumnsVisibility();
                }
            });
            //parse suppliers
            var supplierData = JsonConvert.DeserializeObject<ObservableCollection<Supplier>>(suppliers);
            foreach (var item in supplierData)
            { Suppliers.Add(item); }

            //parse cells
            var parsedOutcomeCells = JsonConvert.DeserializeObject<List<Cell>>(outcomeCells);
            foreach (var item in parsedOutcomeCells)
            {
                Cells.Add(item);

            }
            var parsedCells = JsonConvert.DeserializeObject<List<Cell>>(cells);
            foreach (var item in parsedCells)
            {
                AllCells.Add(item);

            }

            Filter.Cells = Cells;
            //parse cellTypes
            ParsedCellTypes = JsonConvert.DeserializeObject<List<CellTypes>>(cellTypes);
            var parsedData = JsonConvert.DeserializeObject<ObservableCollection<IncomeItemEntity>>(catalogAndSuppliers);
            IncomeItemEntity temp = new IncomeItemEntity();

            foreach (var item in parsedData)
            {

                var sup = Suppliers.FirstOrDefault(inner => inner.Id == item.SupplierId);
                if (Enum.IsDefined(typeof(ClientType), sup.SupplierType))
                {
                    ClientType currentStatus = (ClientType)sup.SupplierType;

                    switch (currentStatus)
                    {
                        case ClientType.Base:
                            temp = new IncomeItemEntity()
                            {
                                Name = item.Name,
                                Sku = item.Sku,
                                CatalogId = item.CatalogId,
                                SupplierId = sup.Id,
                                SupplierName = sup.Name,
                                Other = item.Other
                            };
                            break;
                        case ClientType.WithDate:
                            temp = new IncomeItemWithDateEntity()
                            {
                                Name = item.Name,
                                Sku = item.Sku,
                                CatalogId = item.CatalogId,
                                SupplierId = sup.Id,
                                SupplierName = sup.Name,
                                Other = item.Other,
                                Date = "10.10.2024"
                            };
                            break;
                        case ClientType.WithBatch:
                            temp = new IncomeItemWithBatchEntity()
                            {
                                Name = item.Name,
                                Sku = item.Sku,
                                CatalogId = item.CatalogId,
                                SupplierId = sup.Id,
                                SupplierName = sup.Name,
                                Other = item.Other,
                                Batches = "234"
                            };
                            break;
                    }
                }

                CatalogData.Add(temp);
                CatalogItems.Add(temp.ToVm());

            }
            Filter.Items = parsedData.ToList();


            //parse barcodes
            var parsedBarcodes = JsonConvert.DeserializeObject<ObservableCollection<Barcode>>(barcodes);
            foreach (var item in parsedBarcodes)
            {
                Barcodes.Add(item);

            }

            //parse batches
            var parsedBatches = JsonConvert.DeserializeObject<ObservableCollection<Batch>>(batches);
            foreach (var item in parsedBatches)
            {
                Batches.Add(item);
            }

        }

       


        private bool IsTE(Cell cell, List<CellTypes> list)
        {
            var t = list.Any(cellType =>
            {
                var mask = cellType.Mask;
                if (mask == null)
                    return false;

                return mask.Length == cell.Name.Length &&
                       mask.Select((c, i) => new { MaskChar = c, Index = i })
                           .All(x =>
                           {
                               switch (x.MaskChar)
                               {
                                   case '#':
                                       return char.IsDigit(cell.Name[x.Index]);

                                   default:
                                       return x.MaskChar == cell.Name[x.Index];
                               }
                           });
            });

            return t;
        }
        private CellTypes GetCellType(string name, List<CellTypes> list)
        {
            var t = list.FirstOrDefault(cellType =>
            {
                var mask = cellType.Mask;
                if (mask == null)
                    return false;

                return mask.Length == name.Length &&
                       mask.Select((c, i) => new { MaskChar = c, Index = i })
                           .All(x =>
                           {
                               switch (x.MaskChar)
                               {
                                   case '#':
                                       return char.IsDigit(name[x.Index]);
                                   case '*':
                                       return char.IsLetter(name[x.Index]);
                                   default:
                                       return x.MaskChar == name[x.Index];
                               }
                           });
            });

            return t;
        }

        public static async Task<CreateAssemblySessionViewModel> CreateAsync(Window window)
        {
            var jsonIp = File.ReadAllText("config.json");
            var setting = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonIp);
            var ip = setting["Ip"].Trim();
            var catalogAndSuppliers = await _client.GetAllCatalogsWithSuppliers(ip, 0);
            var suppliers = await _client.GetSuppliers(ip);
            var batches = await _client.GetBatches(ip);
            var barcodes = await _client.GetBarcodes(ip);
            var outcomeCells = await _client.GetOutcomeCells(ip);
            var cells = await _client.GetCells(ip);
            var cellTypes = await _client.GetCellTypes(ip);
            return new CreateAssemblySessionViewModel(catalogAndSuppliers, suppliers, barcodes, outcomeCells, batches, cellTypes, window, cells);
        }


        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        public async Task OnCatalogItemClickedAsync(IncomeItemEntity catalogItem)
        {
            if (catalogItem == null) return;

            var dialog = new PickStockDialog(
                catalogItem.CatalogId, 
                catalogItem.Name, 
                neededCount: 0, 
                Items,
                AllCells,
                ParsedCellTypes,
                _client, 
                _ip);

            if (dialog.ShowDialog() == true)
            {
                foreach (var picked in dialog.SelectedStocks)
                {
                    // Проверяем, нет ли уже строки с этим конкретным GoodsId в заявке
                    var existingRow = Items.FirstOrDefault(x => x.GoodsId == picked.Id && !x.IsError);
                    if (existingRow != null)
                    {
                        existingRow.RequiredCount += picked.TakeCount;
                    }
                    else
                    {
                        Items.Add(new AssemblyLineVm
                        {
                            GoodsId = picked.Id,
                            CatalogId = catalogItem.CatalogId,
                            Sku = catalogItem.Sku,
                            Name = catalogItem.Name,
                            CellId = picked.CellId,
                            CellName = picked.CellName,
                            TE = picked.TeName,
                            Batch = picked.Batch,
                            ExpirationDate = picked.ExpirationDate,
                            RequiredCount = picked.TakeCount,
                            Status = LineStatus.Ready,
                            ParsedOther = picked.ParsedOther
                        });
                    }
                }
                UpdateDynamicColumnsVisibility();
            }
        }

        // 2. Двойной клик по красной строке в нижнем списке (решение проблемы нехватки)
        public async Task OnLineDoubleClickedAsync(AssemblyLineVm line)
        {
            if (line == null || !line.IsError) return;

            if (line.Status == LineStatus.NotFoundInCatalog)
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
                    line.Status = LineStatus.InsufficientStock;
                }
                else return;
            }

            // Открываем PickStockDialog, показывая сколько штук нужно добрать
            var dialog = new PickStockDialog(
                line.CatalogId, 
                line.Name, 
                line.RequiredCount, 
                Items,
                AllCells,
                ParsedCellTypes,
                _client,
                _ip
                );
            if (dialog.ShowDialog() == true)
            {
                Items.Remove(line); // Убираем красную строку
                foreach (var picked in dialog.SelectedStocks)
                {
                    Items.Add(new AssemblyLineVm
                    {
                        GoodsId = picked.Id,
                        CatalogId = line.CatalogId,
                        Sku = line.Sku,
                        Name = line.Name,
                        CellId = picked.CellId,
                        CellName = picked.CellName,
                        TE = picked.TeName,
                        Batch = picked.Batch,
                        ExpirationDate = picked.ExpirationDate,
                        RequiredCount = picked.TakeCount,
                        Status = LineStatus.Ready
                    });
                }
                UpdateDynamicColumnsVisibility();
            }
        }

        // 3. Финальное сохранение заявки (быстро и без фризов UI)
        private async Task CommitSessionAsync()
        {
            if (SelectedCell == null)
            {
                MessageBox.Show("Выберите ячейку отгрузки.");
                return;
            }
            if (Items.Count == 0 || Items.Any(x => x.IsError))
            {
                MessageBox.Show("Исправьте все красные строки перед созданием заявки.");
                return;
            }

            IsBusy = true; // Показываем индикатор загрузки и блокируем кнопку "Создать"
            try
            {
                var payloadItems = Items.Select(x => new
                {
                    goodsId = x.GoodsId,
                    cellId = x.CellId,
                    catalogId = x.CatalogId,
                    takeCount = x.RequiredCount
                }).ToList();

                var result = await _client.CommitAssemblySessionAsync(SelectedSupplier.Id, SelectedCell.Id, payloadItems, _ip);
                if (result.Success)
                {
                    MessageBox.Show("Заявка на сборку успешно создана!");
                    Items.Clear();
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

        // Управляем видимостью колонок Партия / Срок годности в зависимости от реальных данных
        private void UpdateDynamicColumnsVisibility()
        {
            HasBatches = Items.Any(x => !string.IsNullOrWhiteSpace(x.Batch));
            HasExpirationDates = Items.Any(x => !string.IsNullOrWhiteSpace(x.ExpirationDate));
        }
    }
}
