using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WmsDesk
{
    public class CustomProperty : INotifyPropertyChanged
    {
        private string _key = string.Empty;
        private string _value = string.Empty;

        public string Key
        {
            get => _key;
            set { _key = value; OnPropertyChanged(nameof(Key)); }
        }

        public string Value
        {
            get => _value;
            set { _value = value; OnPropertyChanged(nameof(Value)); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
    public class CatalogItemBase : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private string _sku = string.Empty;

        public string CatalogId { get; set; } = string.Empty;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(nameof(Name)); }
        }

        public string Sku
        {
            get => _sku;
            set { _sku = value; OnPropertyChanged(nameof(Sku)); }
        }

        public int SupplierId { get; set; } = 0;
        public List<Barcode> BarcodeList { get; set; } = new List<Barcode>();
        public string Barcode { get; set; } = string.Empty;
        public string Other { get; set; } = string.Empty;

        public override string ToString() => Name;

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    // Оставлено для обратной совместимости с остальными страницами, если они еще ссылаются на эти классы
   

     
    
}