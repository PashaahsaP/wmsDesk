using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Xml.Linq;
using WmsDesk.Classes;
using WmsDesk.Converter;
using WmsDesk.Enums;
using WmsDesk.ViewModels;
using WmsDesk.Windows;

namespace WmsDesk.Pages
{
    public partial class CreateIncomeSessionPage : Page
    {
        private readonly MainViewModel _vm;
        private readonly CreateIncomeSessionViewModel _localVm;
        private readonly Window _window;

        public CreateIncomeSessionPage(MainViewModel vm, Window window, IState state)
        {
            InitializeComponent();
            _window = window;
            _vm = vm;
            _localVm = state as CreateIncomeSessionViewModel;
            DataContext = _localVm;
        }

        // Выделение строки в таблице
        private void Grid_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is not IncomeLineVm clickedItem) return;

            foreach (var item in _localVm.Items)
            {
                item.IsSelected = (item == clickedItem);
            }
        }
        private void DataGridRow_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if ((sender as DataGridRow)?.DataContext is IncomeLineVm line)
            {
                _localVm.OnLineDoubleClicked(line);
            }
        }

        // Двойной клик по красной строке (если товар не найден в каталоге)
        private void Grid_MouseDown_1(object sender, MouseButtonEventArgs e)
        {
            if ((sender as FrameworkElement)?.DataContext is IncomeLineVm line)
            {
                _localVm.OnLineDoubleClicked(line);
            }
        }

        // Клик по товару в верхнем списке каталога -> добавляем в заявку
        private void listItems_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (listItems.SelectedItem is not IncomeItemVm selectedCatalogVm) return;

            var entity = _localVm.CatalogData.FirstOrDefault(x => x.CatalogId == selectedCatalogVm.CatalogId);
            if (entity != null)
            {
                _localVm.OnCatalogItemClicked(entity);
            }

            // Сбрасываем выделение, чтобы можно было кликнуть по тому же товару ещё раз
            listItems.SelectedItem = null;
        }

        // Нажатие Enter в поле количества (просто убираем фокус, биндинг обновится сам)
        private void TextBox_KeyDown_Count(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && sender is TextBox tb)
            {
                tb.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
                Keyboard.ClearFocus();
            }
        }

        // Нажатие Enter в поле ТЕ
        private void TextBox_KeyDown_TE(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && sender is TextBox tb)
            {
                tb.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
                Keyboard.ClearFocus();
            }
        }

        private void TextBox_Loaded(object sender, RoutedEventArgs e) { }
    }
}