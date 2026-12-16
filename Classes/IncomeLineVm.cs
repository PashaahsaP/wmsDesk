using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text;

namespace WmsDesk.Classes
{
    public enum IncomeLineStatus
    {
        Ready,             // Всё ок
        NotFoundInCatalog, // Нет в каталоге по SKU/ШК (красная строка)
        InvalidTE,// ТЕ не подходит под маску (красная строка)
        TeAlreadyInUse 
    }

    public class IncomeLineVm : INotifyPropertyChanged
    {
        private int _count;
        private string _te;
        private string _batch;
        private string _expirationDate;
        private IncomeLineStatus _status;
        private string _message;
        private bool _isSelected;

        public string CatalogId { get; set; }
        public string Sku { get; set; }
        public string Barcode { get; set; }
        public string Name { get; set; }

        public int Count
        {
            get => _count;
            set { _count = value; OnPropertyChanged(); }
        }

        public string TE
        {
            get => _te;
            set { _te = value; OnPropertyChanged(); }
        }

        public string Batch
        {
            get => _batch;
            set { _batch = value; OnPropertyChanged(); }
        }
        public DateTime? ExpirationDateParsed
        {
            get => DateTime.TryParse(ExpirationDate, out var dt) ? dt : null;
            set
            {
                ExpirationDate = value?.ToString("yyyy-MM-dd") ?? string.Empty;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ExpirationDate));
            }
        }
        public string ExpirationDate
        {
            get => _expirationDate;
            set { _expirationDate = value; OnPropertyChanged(); }
        }
        public Dictionary<string, object> OtherFields { get; set; } = new();
        public IncomeLineStatus Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsError)); }
        }

        public bool IsError => Status != IncomeLineStatus.Ready;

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

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string prop = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
