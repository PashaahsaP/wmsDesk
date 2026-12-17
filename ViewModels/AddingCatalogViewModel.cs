using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Windows.Input;
using WmsDesk.Enums;

namespace WmsDesk.ViewModels
{
    public class AddingCatalogViewModel : INotifyPropertyChanged, IState
    {
        private static readonly Client client = new Client();
        private static string ip = "192.168.0.11";

        private string _tbText = "";
        private string _tbBarcode = "";
        private string _tblockError = "";
        private bool _isEnabledAppend = true;
        private bool _isEnabledSave = false;

        private ObservableCollection<OrderItem> _items = new ObservableCollection<OrderItem>();
        private ObservableCollection<CatalogItemBase> _catalogItems = new ObservableCollection<CatalogItemBase>();
        private ObservableCollection<Supplier> _suppliers = new ObservableCollection<Supplier>();
        private ObservableCollection<Supplier> _mainSuppliers = new ObservableCollection<Supplier>();

        private Supplier _selectedSupplier = new Supplier() { Id = -1, Name = "" };
        private Supplier _mainSelectedSupplier;
        private CatalogItemBase _selectedCatalogItem = new CatalogItemBase();
        private ObservableCollection<Barcode> _selectedBarcodes = new ObservableCollection<Barcode>();
        private ObservableCollection<CustomProperty> _extraFields = new ObservableCollection<CustomProperty>();

        public string TbText
        {
            get => _tbText;
            set
            {
                _tbText = value;
                Filter.Sort = _tbText;
                RefreshItemsList();
                OnPropertyChanged(nameof(TbText));
            }
        }

        public string TbBarcode
        {
            get => _tbBarcode;
            set { _tbBarcode = value; OnPropertyChanged(nameof(TbBarcode)); }
        }

        public string TblockError
        {
            get => _tblockError;
            set { _tblockError = value; OnPropertyChanged(nameof(TblockError)); }
        }

        public bool IsEnabledAppend
        {
            get => _isEnabledAppend;
            set { _isEnabledAppend = value; OnPropertyChanged(nameof(IsEnabledAppend)); }
        }

        public bool IsEnabledSave
        {
            get => _isEnabledSave;
            set { _isEnabledSave = value; OnPropertyChanged(nameof(IsEnabledSave)); }
        }

        public CatalogFilter Filter { get; set; } = new CatalogFilter(new List<CatalogItemBase>(), new List<Barcode>());

        public CatalogItemBase SelectedCatalogItem
        {
            get => _selectedCatalogItem;
            set
            {
                _selectedCatalogItem = value ?? new CatalogItemBase();
                LoadExtraFieldsFromOther(_selectedCatalogItem.Other);
                OnPropertyChanged(nameof(SelectedCatalogItem));
            }
        }

        public Supplier MainSelectedSupplier
        {
            get => _mainSelectedSupplier;
            set
            {
                _mainSelectedSupplier = value;
                if (SelectedCatalogItem == null)
                    SelectedCatalogItem = new CatalogItemBase();

                if (_mainSelectedSupplier != null)
                    SelectedCatalogItem.SupplierId = _mainSelectedSupplier.Id;

                OnPropertyChanged(nameof(MainSelectedSupplier));
            }
        }

        public Supplier SelectedSupplier
        {
            get => _selectedSupplier;
            set
            {
                _selectedSupplier = value;
                Filter.Supplier = _selectedSupplier;
                RefreshItemsList();
                OnPropertyChanged(nameof(SelectedSupplier));
            }
        }

        public List<Barcode> Barcodes { get; set; } = new List<Barcode>();

        public ObservableCollection<Barcode> SelectedBarcodes
        {
            get => _selectedBarcodes;
            set { _selectedBarcodes = value; OnPropertyChanged(nameof(SelectedBarcodes)); }
        }

        public ObservableCollection<CustomProperty> ExtraFields
        {
            get => _extraFields;
            set { _extraFields = value; OnPropertyChanged(nameof(ExtraFields)); }
        }

        public ObservableCollection<Supplier> MainSuppliers
        {
            get => _mainSuppliers;
            set { _mainSuppliers = value; OnPropertyChanged(nameof(MainSuppliers)); }
        }

        public ObservableCollection<Supplier> Suppliers
        {
            get => _suppliers;
            set { _suppliers = value; OnPropertyChanged(nameof(Suppliers)); }
        }

        public ObservableCollection<OrderItem> ItemsList
        {
            get => _items;
            set { _items = value; OnPropertyChanged(nameof(ItemsList)); }
        }

        public ObservableCollection<CatalogItemBase> CatalogItems
        {
            get => _catalogItems;
            set { _catalogItems = value; OnPropertyChanged(nameof(CatalogItems)); }
        }

        public OrderItem SelectedItem { get; set; }
        public PageStates PageState => PageStates.AddingCatalogPage;

        public ICommand addBarcode { get; set; }
        public ICommand removeBarcode { get; set; }
        public ICommand addExtraField { get; set; }
        public ICommand removeExtraField { get; set; }
        public ICommand clearFields { get; set; }
        public ICommand addEntity { get; set; }
        public ICommand updateEntity { get; set; }

        public AddingCatalogViewModel(string data, string suppliers, string barcodes)
        {
            var supplierData = JsonConvert.DeserializeObject<ObservableCollection<Supplier>>(suppliers) ?? new ObservableCollection<Supplier>();
            Suppliers.Add(SelectedSupplier);
            foreach (var item in supplierData)
            {
                Suppliers.Add(item);
                MainSuppliers.Add(item);
            }

            var parsedBarcodes = JsonConvert.DeserializeObject<ObservableCollection<Barcode>>(barcodes) ?? new ObservableCollection<Barcode>();
            Barcodes.AddRange(parsedBarcodes);

            var parsedData = JsonConvert.DeserializeObject<ObservableCollection<CatalogItemBase>>(data) ?? new ObservableCollection<CatalogItemBase>();
            foreach (var item in parsedData)
            {
                item.BarcodeList = Barcodes.Where(inner => inner.CatalogId == item.CatalogId).ToList();
                CatalogItems.Add(item);
            }

            Filter.Items = CatalogItems.ToList();
            Filter.Barcodes = Barcodes;
            RefreshItemsList();

            InitCommands();
        }

        private void InitCommands()
        {
            addBarcode = new RelayCommand(o =>
            {
                if (string.IsNullOrWhiteSpace(TbBarcode)) return;

                var newBarcode = new Barcode("?", TbBarcode.Trim(), SelectedCatalogItem?.CatalogId ?? "none");
                SelectedBarcodes.Add(newBarcode);
                SelectedCatalogItem.BarcodeList = new List<Barcode>(SelectedBarcodes);
                TbBarcode = "";
            });

            removeBarcode = new RelayCommand(o =>
            {
                if (o is Barcode barcode)
                {
                    var target = SelectedBarcodes.FirstOrDefault(it => it.Id == barcode.Id && it.Name == barcode.Name);
                    if (target != null)
                        SelectedBarcodes.Remove(target);
                }
            });

            addExtraField = new RelayCommand(o =>
            {
                ExtraFields.Add(new CustomProperty());
            });

            removeExtraField = new RelayCommand(o =>
            {
                if (o is CustomProperty prop)
                    ExtraFields.Remove(prop);
            });

            clearFields = new RelayCommand(o =>
            {
                SelectedCatalogItem = new CatalogItemBase();
                IsEnabledSave = false;
                IsEnabledAppend = true;
                TbBarcode = "";
                TblockError = "";
                SelectedBarcodes.Clear();
                ExtraFields.Clear();
                MainSelectedSupplier = null;
            });

            addEntity = new RelayCommand(async o =>
            {
            var errorText = "";
            bool isOk = true;

            if (MainSelectedSupplier == null || string.IsNullOrWhiteSpace(MainSelectedSupplier.Name))
            {
                isOk = false;
                errorText += "Выберите поставщика\n";
            }
            if (SelectedCatalogItem == null || string.IsNullOrWhiteSpace(SelectedCatalogItem.Name))
            {
                isOk = false;
                errorText += "Добавьте наименование товара\n";
            }

            TblockError = errorText;
            if (!isOk) return;

            var otherJson = SerializeExtraFields();
            SelectedCatalogItem.Other = otherJson;

            var catalogId = await client.SendCatalog(new Catalog()
            {
                name = SelectedCatalogItem.Name.Trim(),
                supplierId = MainSelectedSupplier.Id,
                sku = SelectedCatalogItem.Sku?.Trim() ?? "",
                other = otherJson // Раскомментируйте, если модель Catalog поддерживает поле other
            }, ip);

            foreach (var barcode in SelectedBarcodes)
            {
                var barcodeId = await client.SendBarcode(new BarcodeItem()
                {
                    name = barcode.Name,
                    supplierId = MainSelectedSupplier.Id,
                    catalogId = catalogId
                }, ip);
                Barcodes.Add(new Barcode(barcodeId, barcode.Name, catalogId));
            }
                var createdItem = new CatalogItemBase()
                {
                    CatalogId = catalogId,
                    Name = SelectedCatalogItem.Name.Trim(),
                    Sku = SelectedCatalogItem.Sku?.Trim() ?? "",
                    SupplierId = MainSelectedSupplier.Id,
                    Other = otherJson,
                    BarcodeList = Barcodes.Where(inner => inner.CatalogId == catalogId).ToList()
                };
                CatalogItems.Add(createdItem);
                Filter.Items = CatalogItems.ToList();
                RefreshItemsList();
                clearFields.Execute(null);
            });
            updateEntity = new RelayCommand(async o =>
            {
                if (SelectedCatalogItem == null || string.IsNullOrEmpty(SelectedCatalogItem.CatalogId)) return;
                SelectedCatalogItem.Other = SerializeExtraFields();
                if (MainSelectedSupplier != null)
                    SelectedCatalogItem.SupplierId = MainSelectedSupplier.Id;
                var updatedId = await client.UpdateCatalog(SelectedCatalogItem, ip);
                if (updatedId == SelectedCatalogItem.CatalogId)
                {
                    var existing = CatalogItems.FirstOrDefault(it => it.CatalogId == SelectedCatalogItem.CatalogId);
                    if (existing != null)
                    {
                        existing.Name = SelectedCatalogItem.Name;
                        existing.Sku = SelectedCatalogItem.Sku;
                        existing.SupplierId = SelectedCatalogItem.SupplierId;
                        existing.Other = SelectedCatalogItem.Other;
                    }
                    Filter.Items = CatalogItems.ToList();
                    RefreshItemsList();
                }
                // Удаление отвязанных ШК
                var barcodesToRemove = Barcodes.Where(bar => bar.CatalogId == SelectedCatalogItem.CatalogId).ToList();
                foreach (var item in barcodesToRemove)
                {
                    if (!SelectedBarcodes.Any(it => it.Name == item.Name))
                    {
                        await client.RemoveBarcode(item, ip);
                        Barcodes.Remove(item);
                    }
                }
                // Сохранение новых ШК
                foreach (var item in SelectedBarcodes)
                {
                    if (item.Id == "?")
                    {
                        var addedId = await client.SendBarcode(new BarcodeItem()
                        {
                            name = item.Name,
                            catalogId = item.CatalogId,
                            supplierId = SelectedCatalogItem.SupplierId
                        }, ip);
                        item.Id = addedId;
                        Barcodes.Add(new Barcode(addedId, item.Name, item.CatalogId));
                    }
                }
            });
        }
        private void RefreshItemsList()
        {
            ItemsList = new ObservableCollection<OrderItem>(Filter.Apply().Select(item => new OrderItem()
            {
                id = item.CatalogId,
                name = item.Name,
                other = item.Other,
                sku = item.Sku,
                supplierId = item.SupplierId.ToString(),
                supplierName = Suppliers.FirstOrDefault(inner => inner.Id == item.SupplierId)?.Name ?? ""
            }));
        }

        private string SerializeExtraFields()
        {
            var dict = new Dictionary<string, string>();
            foreach (var f in ExtraFields)
            {
                var key = f.Key?.Trim();
                var val = f.Value?.Trim() ?? string.Empty;
                if (!string.IsNullOrEmpty(key))
                {
                    dict[key] = val; // Если ключи дублируются, перезапишется последним значением без падения
                }
            }

            return dict.Count > 0 ? JsonConvert.SerializeObject(dict) : string.Empty;
        }

        private void LoadExtraFieldsFromOther(string otherJson)
        {
            ExtraFields.Clear();
            if (string.IsNullOrWhiteSpace(otherJson)) return;

            try
            {
                var dict = JsonConvert.DeserializeObject<Dictionary<string, string>>(otherJson);
                if (dict != null)
                {
                    foreach (var kvp in dict)
                    {
                        ExtraFields.Add(new CustomProperty { Key = kvp.Key, Value = kvp.Value });
                    }
                }
            }
            catch
            {
                ExtraFields.Add(new CustomProperty { Key = "Примечание", Value = otherJson });
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        public static async Task<AddingCatalogViewModel> CreateAsync()
        {
            var jsonIp = File.ReadAllText("config.json");
            var setting = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonIp);
            ip = setting["Ip"];

            var data = await client.GetAllCatalogsWithSuppliers(ip, 0);
            var suppliers = await client.GetSuppliers(ip);
            var barcodes = await client.GetBarcodes(ip);

            return new AddingCatalogViewModel(data, suppliers, barcodes);
        }
    }
}