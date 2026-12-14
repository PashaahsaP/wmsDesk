using ExcelFileParser;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using WmsDesk.Windows;

namespace WmsDesk
{
    public record FieldDefinition(string Key, string DisplayName, bool IsRequired = false);

    public class DocumentLineVm
    {
        public string Sku { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
        public string TE { get; set; } = string.Empty;
        public string Batch { get; set; } = string.Empty;
        public DateTime? ExpirationDate { get; set; }
    }

    public class ColumnMappingRow : INotifyPropertyChanged
    {
        private ColumnHeader _selectedColumn;

        public FieldDefinition Field { get; init; }
        public List<ColumnHeader> AvailableColumns { get; init; } = new();

        public ColumnHeader SelectedColumn
        {
            get => _selectedColumn;
            set { _selectedColumn = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }

    public class CreateSessionByExcelFileViewModel : INotifyPropertyChanged
    {
        private static readonly List<FieldDefinition> SupportedFields = new()
        {
            new("sku", "Артикул (SKU)"),
            new("barcode", "Штрихкод"),
            new("name", "Наименование"),
            new("count", "Количество", IsRequired: true),
            new("te", "Транспортная единица (ТЕ)"),
            new("batch", "Партия"),
            new("date", "Срок годности")
        };

        private ObservableCollection<ColumnMappingRow> _mappingRows = new();
        private List<string> _tablesList = new();
        private string _selectedTable;
        private string _fileType;

        public ObservableCollection<ColumnMappingRow> MappingRows
        {
            get => _mappingRows;
            set { _mappingRows = value; OnPropertyChanged(); }
        }

        public List<string> TablesList
        {
            get => _tablesList;
            set { _tablesList = value; OnPropertyChanged(); }
        }

        public string SelectedTable
        {
            get => _selectedTable;
            set
            {
                if (_selectedTable == value) return;
                _selectedTable = value;
                OnPropertyChanged();

                int idx = TablesList.IndexOf(value);
                if (idx >= 0 && Reader != null && idx < Reader.Tables.Count)
                {
                    BuildMappingRows(Reader.Tables[idx]);
                }
            }
        }

        public string FileType
        {
            get => _fileType;
            set { _fileType = value; OnPropertyChanged(); }
        }

        public FileReader Reader { get; set; }
        public CreateSessionByExcelFile Dialog { get; set; }
        public ICommand parseData { get; }

        public CreateSessionByExcelFileViewModel(string fileType)
        {
            FileType = fileType;
            parseData = new RelayCommand(o => ExecuteParse());
        }

        private void BuildMappingRows(ParsedTable table)
        {
            MappingRows.Clear();
            foreach (var field in SupportedFields)
            {
                MappingRows.Add(new ColumnMappingRow
                {
                    Field = field,
                    AvailableColumns = table.Headers
                });
            }
        }

        private void ExecuteParse()
        {
            int idx = Math.Max(0, TablesList.IndexOf(SelectedTable));
            var table = Reader.Tables[idx];

            var map = MappingRows
                .Where(x => x.SelectedColumn != null)
                .ToDictionary(x => x.Field.Key, x => x.SelectedColumn.Index);

            string GetVal(List<string> row, string key) =>
                map.TryGetValue(key, out int colIdx) && colIdx < row.Count ? row[colIdx].Trim() : string.Empty;

            var result = new List<DocumentLineVm>();

            foreach (var row in table.Rows)
            {
                var line = new DocumentLineVm
                {
                    Sku = GetVal(row, "sku"),
                    Barcode = GetVal(row, "barcode"),
                    Name = GetVal(row, "name"),
                    Count = int.TryParse(GetVal(row, "count"), out var c) ? c : 0,
                    TE = GetVal(row, "te"),
                    Batch = GetVal(row, "batch")
                };

                var rawDate = GetVal(row, "date");
                if (DateTime.TryParseExact(rawDate, new[] { "dd.MM.yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
                {
                    line.ExpirationDate = dt;
                }

                result.Add(line);
            }

            Dialog.Result = result;
            Dialog.DialogResult = true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
