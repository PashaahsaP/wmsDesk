using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using WmsDesk;
using WmsDesk.Classes;
using WmsDesk.Converter;
using WmsDesk.Enums;
using WmsDesk.Pages;
using WmsDesk.ViewModels;
using WmsDesk.Windows;

namespace WmsDesk.Pages
{
    
    /// <summary>
    /// Логика взаимодействия для CreateAssemblySessionPage.xaml
    /// </summary>
    public partial class CreateAssemblySessionPage : Page
    {
        private readonly CreateAssemblySessionViewModel _localVm;

        public CreateAssemblySessionPage(MainViewModel vm, Window window, IState state)
        {
            InitializeComponent();
            _localVm = state as CreateAssemblySessionViewModel;
            DataContext = _localVm;
        }

        // Двойной клик по товару в правом списке каталога -> открыть окно выбора остатков
        private async void listItems_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (listItems.SelectedItem is IncomeItemVm selectedVm && _localVm != null)
            {
                var entity = _localVm.CatalogData.Find(x => x.CatalogId == selectedVm.CatalogId);
                await _localVm.OnCatalogItemClickedAsync(entity);
            }
        }

        // Двойной клик по строке в нижнем списке (если строка красная -> добрать/привязать)
        private async void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (_localVm?.SelectedLine != null)
            {
                await _localVm.OnLineDoubleClickedAsync(_localVm.SelectedLine);
            }
        }
        private async void listItems_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_localVm == null) return;

            // Находим визуальный элемент ListBoxItem, по которому кликнули
            var itemContainer = ItemsControl.ContainerFromElement(listItems, e.OriginalSource as DependencyObject) as ListBoxItem;
            if (itemContainer?.DataContext == null) return;

            var clickedObj = itemContainer.DataContext;
            IncomeItemEntity entity = clickedObj as IncomeItemEntity;

            if (entity == null && clickedObj is IncomeItemVm vm)
            {
                entity = _localVm.CatalogData.Find(x => x.CatalogId == vm.CatalogId);
            }

            if (entity != null)
            {
                // Сбрасываем выделение, чтобы можно было повторно кликнуть по тому же товару
                listItems.SelectedItem = null;
                await _localVm.OnCatalogItemClickedAsync(entity);
            }
        }

    }
}


