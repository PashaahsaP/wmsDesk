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

            // Оставляем только те остатки, где еще есть доступное количество > 0
            _stocks = new ObservableCollection<AvailableStockVm>(items.Where(x => x.Amount > 0));
            GridStocks.ItemsSource = _stocks;

            ColBatch.Visibility = _stocks.Any(x => !string.IsNullOrWhiteSpace(x.Batch))
                ? Visibility.Visible
                : Visibility.Collapsed;

            ColExpDate.Visibility = _stocks.Any(x => !string.IsNullOrWhiteSpace(x.ExpirationDate))
                ? Visibility.Visible
                : Visibility.Collapsed;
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
