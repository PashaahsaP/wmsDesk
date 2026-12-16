using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WmsDesk.ViewModels;

namespace WmsDesk.Windows
{
    /// <summary>
    /// Логика взаимодействия для PickStockDialog.xaml
    /// </summary>
    public partial class PickStockDialog : Window
    {
        private string TranslateHeader(string key) => key.ToLowerInvariant() switch
        {
            "serialnumber" => "Серийный №",
            "comment" => "Комментарий",
            "condition" => "Состояние",
            "color" => "Цвет",
            "size" => "Размер",
            _ => key
        };
        private readonly string _catalogId;
        private readonly Client _client;
        private readonly string _ip;
        private ObservableCollection<AvailableStockVm> _stocks = new ObservableCollection<AvailableStockVm>();

        public List<AvailableStockVm> SelectedStocks { get; private set; } = new List<AvailableStockVm>();
        private readonly IEnumerable<AssemblyLineVm> _existingLines;
        public PickStockDialog(string catalogId, string productName, int neededCount, IEnumerable<AssemblyLineVm> existingLines, Client client, string ip)
        {
            InitializeComponent();
            _catalogId = catalogId;
            _existingLines = existingLines ?? Enumerable.Empty<AssemblyLineVm>();
            _client = client;
            _ip = ip;

            TxtProductName.Text = productName;
            if (neededCount > 0)
            {
                TxtNeededHint.Text = $"Требуется добрать: {neededCount} шт.";
                TxtNeededHint.Visibility = Visibility.Visible;
            }

            Loaded += PickStockDialog_Loaded;
        }

        private async void PickStockDialog_Loaded(object sender, RoutedEventArgs e)
        {
            var items = await _client.GetAvailableGoodsAsync(_catalogId, _ip);

            // Вычитаем количество, которое уже добавлено в нижнюю таблицу предпросмотра
            foreach (var stock in items)
            {
                var alreadyTaken = _existingLines
                    .Where(x => x.GoodsId == stock.Id && !x.IsError)
                    .Sum(x => x.RequiredCount);

                stock.Amount -= alreadyTaken;
            }

            _stocks = new ObservableCollection<AvailableStockVm>(items.Where(x => x.Amount > 0));
            GridStocks.ItemsSource = _stocks;

            // 1. Стандартные колонки (Партия и Срок годности)
            ColBatch.Visibility = _stocks.Any(x => !string.IsNullOrWhiteSpace(x.Batch))
                ? Visibility.Visible
                : Visibility.Collapsed;

            ColExpDate.Visibility = _stocks.Any(x => !string.IsNullOrWhiteSpace(x.ExpirationDate))
                ? Visibility.Visible
                : Visibility.Collapsed;

            // 2. Динамические колонки для любых других свойств из ParsedOther
            AddDynamicOtherColumns();
        }
        private void AddDynamicOtherColumns()
        {
            // Исключаем ключи, которые уже выведены в стандартных колонках
            var ignoredKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "batch",
        "expirationDate"
    };

            // Находим все уникальные непустые ключи в ParsedOther среди загруженных остатков
            var dynamicKeys = _stocks
                .Where(s => s.ParsedOther != null)
                .SelectMany(s => s.ParsedOther)
                .Where(kv => !ignoredKeys.Contains(kv.Key) && kv.Value != null && !string.IsNullOrWhiteSpace(kv.Value.ToString()))
                .Select(kv => kv.Key)
                .Distinct()
                .ToList();

            // Вставляем новые колонки перед колонкой "Доступно (шт.)" (индекс 3)
            int insertIndex = GridStocks.Columns.IndexOf(ColExpDate) + 1;

            foreach (var key in dynamicKeys)
            {
                var column = new DataGridTextColumn
                {
                    Header = TranslateHeader(key),
                    Binding = new Binding($"ParsedOther[{key}]"),
                    IsReadOnly = true,
                    Width = new DataGridLength(110)
                };

                GridStocks.Columns.Insert(insertIndex++, column);
            }
        }
        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            SelectedStocks = _stocks.Where(x => x.TakeCount > 0).ToList();
            if (SelectedStocks.Count == 0)
            {
                MessageBox.Show("Укажите количество хотя бы в одной строке (колонка «Взять»).");
                return;
            }

            DialogResult = true;
        }
        private void TakeCountTextBox_GotKeyboardFocus(object sender, System.Windows.Input.KeyboardFocusChangedEventArgs e)
        {
            if (sender is System.Windows.Controls.TextBox tb)
            {
                tb.SelectAll();
            }
        }

        private void TakeCountTextBox_PreviewMouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is System.Windows.Controls.TextBox tb && !tb.IsKeyboardFocusWithin)
            {
                e.Handled = true;
                tb.Focus();
            }
        }
    }
}
