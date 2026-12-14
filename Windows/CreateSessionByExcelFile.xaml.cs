using ExcelFileParser;
using System;
using System.Collections.Generic;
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
using System.Windows.Shapes;
using WmsDesk.ViewModels;

namespace WmsDesk.Windows
{
    /// <summary>
    /// Логика взаимодействия для CreateSessionByExcelFile.xaml
    /// </summary>
    public partial class CreateSessionByExcelFile : Window
    {
        public List<DocumentLineVm> Result { get; set; } = new();

        public CreateSessionByExcelFile(CreateSessionByExcelFileViewModel vm, FileReader reader)
        {
            vm.Dialog = this;
            vm.Reader = reader;
            vm.TablesList = reader.Tables.Select(t => t.TableName).ToList();

            if (vm.TablesList.Count > 0)
            {
                // Присвоение SelectedTable автоматически заполнит MappingRows
                vm.SelectedTable = vm.TablesList[0];
            }

            DataContext = vm;
            InitializeComponent();
        }
    }
}
