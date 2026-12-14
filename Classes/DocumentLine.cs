using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using WmsDesk.ViewModels;

namespace WmsDesk.Classes
{
    public class DocumentLineVm : INotifyPropertyChanged
    {
        // Базовые поля
        public string CatalogId { get; set; } = string.Empty;
        public string Sku { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; } = 1;

        // Универсальные расширяемые особенности (особенности партий, сроков, ТЕ и т.д.)
        public string? TE { get; set; }
        public string? Batch { get; set; }
        public DateTime? ExpirationDate { get; set; }
        public string? SerialNumber { get; set; } // Легко добавлять новые в будущем

        // Статус валидации (вместо отдельного класса WrongItemVm)
        public LineStatus Status { get; set; } = LineStatus.Ready;
        public string? ErrorMessage { get; set; }
        public bool IsError => Status != LineStatus.Ready;
        public bool IsSelected { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
