using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace WmsDesk
{
    internal class AtomyItem : IUiItem
    {
        private string _name;
        private int _count;
        private int _amount;
        private string _TE;
        private string _barcode;
        private OrderItem _catalog;
        public string Name { get => _name; set => _name = value; }
        public int Count { get => _count; set => _count = value; }
        public string TE { get => _TE; set => _TE = value; }
        public string Barcode { get => _barcode; set => _barcode = value; }
        public OrderItem Catalog { get => _catalog; set => _catalog = value; }
        public int Amount { get => _amount; set => _amount = value; }
        public string Left { get => _name; }
        public string Center { get => TE; }
        public string Right { get => $"{_count}/{_amount}"; }
    }
    internal class BorkItem : IUiItem
    {
        private string _name;
        private int _count;
        private int _amount;
        private string _art;
        private string _barcode;
        private OrderItem _catalog;
        public string Name { get => _name; set => _name = value; }
        public int Count { get => _count; set => _count = value; }
        public string Art { get => _art; set => _art = value; }
        public string Barcode { get => _barcode; set => _barcode = value; }
        public OrderItem Catalog { get => _catalog; set => _catalog = value; }
        public int Amount { get => _amount; set => _amount = value; }
        public string Left { get => _name; }
        public string Center { get => _barcode; }
        public string Right { get => $"{_count}/{_amount}"; }

    }
    public class MenuItem : INotifyPropertyChanged
    {
        private bool _isSelected;
        private bool _isLeftSidePanel = true;
        private double _panelWidth = 40;
        private Page _page;
        private bool _isTabVisible = true;
        public string Title { get; set; }
        public bool IsSelected
        {
            get
            {
                return _isSelected;
            }
            set
            {
                _isSelected = value;
                OnPropertyChanged(nameof(IsSelected));
            }
        }
        public bool IsLeftSidePanel
        {
            get
            {
                return _isLeftSidePanel;
            }
            set
            {
                _isLeftSidePanel = value;
                OnPropertyChanged(nameof(IsLeftSidePanel));
            }
        }
        public double PanelWidth
        {
            get
            {
                return _panelWidth;
            }
            set
            {
                _panelWidth = value;
                OnPropertyChanged(nameof(PanelWidth));
            }
        }
        public Page Page
        {
            get
            {
                return _page;
            }
            set
            {
                _page = value;
                OnPropertyChanged(nameof(Page));
            }
        }
        public bool IsTabVisible
        {
            get => _isTabVisible;
            set
            {
                if (_isTabVisible != value)
                {
                    _isTabVisible = value;
                    OnPropertyChanged(nameof(IsTabVisible));
                }
            }
        }
        public IState State { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        public void OnPropertyChanged(string propertyName) =>
           PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
    public class CollapseMenuItem : MenuItem
    {
        private ObservableCollection<MenuItem> _invisibleMenuItems = new ObservableCollection<MenuItem>();

        // Используем IsTabVisible от базового класса, чтобы управлять видимостью самой кнопки "..."
        public ObservableCollection<MenuItem> InvisibleMenuItems
        {
            get => _invisibleMenuItems;
            set
            {
                _invisibleMenuItems = value;
                OnPropertyChanged(nameof(InvisibleMenuItems));
            }
        }

        public ICommand expandMenu { get; set; }

        public CollapseMenuItem(Action<MenuItem> onSelectHiddenItem)
        {
            IsTabVisible = false; // По умолчанию кнопка скрыта
            expandMenu = new RelayCommand((o) =>
            {
                if (o is MenuItem menuItem)
                {
                    onSelectHiddenItem?.Invoke(menuItem);
                }
            });
        }

        
        public void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        public event PropertyChangedEventHandler PropertyChanged;

    }
    public class MainViewModel : INotifyPropertyChanged
    {
        #region bisiness member

        public string ip { get; set; }
        private bool _isRightPanelOpen = false;
        private CollapseMenuItem _leftCollapseItem;
        private CollapseMenuItem _rightCollapseItem;
        private double _rightItemSourceWidth;
        private double _leftItemSourceWidth;

        private ObservableCollection<MenuItem> _leftMenuItems = new ObservableCollection<MenuItem>();
        private ObservableCollection<MenuItem> _rightMenuItems = new ObservableCollection<MenuItem>();
        private GridLength _leftWidth = new GridLength(1, GridUnitType.Star);
        private GridLength _centerWidth = new GridLength(0, GridUnitType.Star);
        private GridLength _rightWidth = new GridLength(0, GridUnitType.Star);
        private bool _leftPanelIsCollapsed = false;
        private bool _rightPanelIsCollapsed = false;
        public bool LeftPanelIsCollapsed
        {
            get => _leftPanelIsCollapsed;
            set
            {
                _leftPanelIsCollapsed = value;
                OnPropertyChanged(nameof(LeftPanelIsCollapsed));
            }
        }
        public bool RightPanelIsCollapsed
        {
            get => _rightPanelIsCollapsed;
            set
            {
                _rightPanelIsCollapsed = value;
                OnPropertyChanged(nameof(RightPanelIsCollapsed));
            }
        }

        public ObservableCollection<MenuItem> LeftMenuItems
        {
            get => _leftMenuItems;
            set
            {
                _leftMenuItems = value;
                OnPropertyChanged(nameof(LeftMenuItems));
            }
        }
        public ObservableCollection<MenuItem> RightMenuItems
        {
            get => _rightMenuItems;
            set
            {
                _rightMenuItems = value;

                OnPropertyChanged(nameof(RightMenuItems));

                

            }
        }
        public double RightItemSourceWidth
        {
            get => _rightItemSourceWidth;
            set
            {
                _rightItemSourceWidth = value;
                UpdateTabsVisibility(false); // Пересчитываем правую панель при ресайзе
            }
        }
        public double LeftItemSourceWidth
        {
            get => _leftItemSourceWidth;
            set
            {
                _leftItemSourceWidth = value;
                UpdateTabsVisibility(true); // Пересчитываем левую панель при ресайзе
            }
        }
        public MainWindow MainWindow { get; set; }



        #endregion
        #region Display Window
        private GridLength _leftPanelWidth = new GridLength(0.5, GridUnitType.Star);
        private GridLength _rightPanelWidth = new GridLength(0.5, GridUnitType.Star);
        public GridLength LeftPanelWidth
        {
            get => _leftPanelWidth;
            set
            {
                if (_leftPanelWidth != value)
                {
                    _leftPanelWidth = value;
                    OnPropertyChanged(nameof(LeftPanelWidth));
                }
            }
        }
        public GridLength RightPanelWidth
        {
            get => _rightPanelWidth;
            set
            {
                if (_rightPanelWidth != value)
                {
                    _rightPanelWidth = value;
                    OnPropertyChanged(nameof(RightPanelWidth));
                }
            }
        }
        private Window _window;

        /// <summary>
        /// padding need for correct displaing in maximazed state of buttons
        /// </summary>
        private Thickness _titlePadding = new Thickness(10);
        public Thickness TitlePadding
        {
            get
            {
                return _window.WindowState == WindowState.Maximized ? _titlePadding : new Thickness(0);
            }
            set
            {
                _titlePadding = value;
            }
        }
        /// <summary>
        /// need for correct displaing menu items(second line)
        /// </summary>
        private Thickness _titleMenuPadding = new Thickness(8, 0, 8, 0);
        public Thickness TitleMenuPadding
        {
            get
            {
                return _window.WindowState == WindowState.Maximized ? _titleMenuPadding : new Thickness(0);
            }
            set
            {
                _titleMenuPadding = value;
            }
        }
        /// <summary>
        /// need for correct displaing button in top right
        /// </summary>
        private int _titleHeight = 30;
        public int TitleHeight
        {
            get
            {
                return _window.WindowState == WindowState.Maximized ? 50 : _titleHeight;
            }

            set
            {
                _titleHeight = value;
            }
        }
        public int MenuTitleHeight { get; set; } = 30;
        private Page _HomePage;
        public Page HomePage
        {
            get => _HomePage;
            set
            {
                if (_HomePage != value)
                {
                    _HomePage = value;
                    OnPropertyChanged(nameof(HomePage));
                }
            }
        }
        private Page _leftCurrentPage;
        private Page _rightCurrentPage;
        public Page LeftCurrentPage
        {
            get => _leftCurrentPage;
            set
            {


                if (_leftCurrentPage != value)
                {
                    _leftCurrentPage = value;
                    OnPropertyChanged(nameof(LeftCurrentPage));
                }
            }
        }
        public Page RightCurrentPage
        {
            get => _rightCurrentPage;
            set
            {

                if (_rightCurrentPage != value)
                {
                    _rightCurrentPage = value;
                    OnPropertyChanged(nameof(RightCurrentPage));
                }
            }
        }

        public GridLength LeftWidth
        {
            get => _leftWidth;
            set
            {
                _leftWidth = value;
                _leftPanelWidth = value;
                OnPropertyChanged(nameof(LeftWidth));
                OnPropertyChanged(nameof(LeftPanelWidth));
            }
        }
        public GridLength CenterWidth
        {
            get => _centerWidth;
            set
            {
                _centerWidth = value;
                OnPropertyChanged(nameof(CenterWidth));
            }
        }
        public GridLength RightWidth
        {
            get => _rightWidth;
            set
            {
                _rightWidth = value;
                _rightPanelWidth = value;
                OnPropertyChanged(nameof(RightWidth));
                OnPropertyChanged(nameof(RightPanelWidth));
            }
        }
        #region commands
        public ICommand collapseWindow { get; set; }
        public ICommand expandWindow { get; set; }
        public ICommand closeWindow { get; set; }
        public ICommand selectMenuItem { get; set; }
        public ICommand callHomeWindow { get; set; }
        public ICommand moveToLeft { get; set; }
        public ICommand moveToRight { get; set; }

        /// <summary>
        /// Event for closing button on press X on menu item(еще есть закрытие на среднию кнопку и это события cs коде)
        /// </summary>
        public ICommand closeMenuItem { get; set; }
        #endregion

        #endregion
        #region command
        
        #endregion
        public MainViewModel(Window window)
        {
            _leftCollapseItem = new CollapseMenuItem(item => SelectAndBringToFront(item, true)) { Title = "" };
            _rightCollapseItem = new CollapseMenuItem(item => SelectAndBringToFront(item, false)) { Title = "" };

            LeftMenuItems.Add(_leftCollapseItem);
            RightMenuItems.Add(_rightCollapseItem);

            LeftMenuItems.CollectionChanged += (s, e) => UpdateTabsVisibility(true);
            RightMenuItems.CollectionChanged += (s, e) =>
            {

                bool hasItems = RightMenuItems.Count > 1; // > 1, так как 1 элемент — это сама кнопка "..."

                // Меняем пропорции 50/50 ТОЛЬКО в момент открытия или закрытия правой панели
                if (hasItems != _isRightPanelOpen)
                {
                    _isRightPanelOpen = hasItems;
                    UpdateColumnWidths();
                }

                UpdateTabsVisibility(false);
            };
             
            /*var leftResult = new ObservableCollection<MenuItem>();
            leftResult.Add( new CollapseMenuItem(LeftVisibleMenuItems)); 
            LeftVisibleMenuItems = leftResult;
            var rightResult = new ObservableCollection<MenuItem>();
            rightResult.Add(new CollapseMenuItem(RightVisibleMenuItems));
            RightVisibleMenuItems = rightResult;*/


            #region Display Window
            _window = window;
            collapseWindow = new RelayCommand(o => _window.WindowState = WindowState.Minimized);
            expandWindow = new RelayCommand(o => _window.WindowState = WindowState.Maximized);
            closeWindow = new RelayCommand(o => _window.Close());
            selectMenuItem = new RelayCommand((o) =>
            {
                MenuItem menuItem = o as MenuItem;
                if (menuItem.IsLeftSidePanel)
                {
                    foreach (var item in LeftMenuItems)
                    {
                        item.IsSelected = false;
                    }
                    menuItem.IsSelected = true;
                    LeftCurrentPage = menuItem.Page;

                }
                else
                {
                    foreach (var item in RightMenuItems)
                    {
                        item.IsSelected = false;
                    }
                    menuItem.IsSelected = true;
                    RightCurrentPage = menuItem.Page;

                }

            });
            
            _window.StateChanged += (s, e) =>
            {
                OnPropertyChanged(nameof(TitlePadding));
                OnPropertyChanged(nameof(TitleHeight));
                OnPropertyChanged(nameof(TitleMenuPadding));
                OnPropertyChanged(nameof(MenuTitleHeight));
            };
            callHomeWindow = new RelayCommand(o =>
            {
                HomePage = new HomePage(this, window);
            });
            closeMenuItem = new RelayCommand(o =>
            {
                var item = o as MenuItem;
                if (item == null)
                    return;
                if (LeftMenuItems.Contains(item))
                {
                    if (item.IsSelected == true)
                    {
                        LeftMenuItems.Remove(item);
                        if (LeftMenuItems.Count != 0)
                        {
                            LeftMenuItems[LeftMenuItems.Count - 1].IsSelected = true;
                            LeftCurrentPage = LeftMenuItems[LeftMenuItems.Count - 1].Page;
                        }
                        else
                        {
                            LeftCurrentPage = null;
                        }
                    }
                    //LeftMenuItems.Remove(item);
                }
                else
                {
                    if (item.IsSelected == true)
                    {
                        RightMenuItems.Remove(item);
                        if (RightMenuItems.Count != 0)
                        {
                            RightMenuItems[RightMenuItems.Count - 1].IsSelected = true;
                            RightCurrentPage = RightMenuItems[RightMenuItems.Count - 1].Page;
                        }
                        else
                        {
                            RightCurrentPage = null;
                        }
                    }
                    var temp = new ObservableCollection<MenuItem>();
                    foreach (var item1 in RightMenuItems)
                    {
                        temp.Add(item1);
                    }
                    RightMenuItems = temp;
                    //RightMenuItems.Remove(item);
                }
            });
            moveToLeft = new RelayCommand(o =>
            {
                if (RightMenuItems.Count > 1)
                {
                    var selectedItem = RightMenuItems.FirstOrDefault(x => x.IsSelected);
                    if (selectedItem == null) return;

                    LeftCurrentPage = null;
                    RightCurrentPage = null;

                    foreach (var item in LeftMenuItems)
                        item.IsSelected = false;

                    selectedItem.IsLeftSidePanel = true;
                    RightMenuItems.Remove(selectedItem);
                    LeftMenuItems.Insert(0, selectedItem);
                    LeftCurrentPage = selectedItem.Page;

                    if (RightMenuItems.Count > 1)
                    {
                        var nextRight = RightMenuItems.First();
                        nextRight.IsSelected = true;
                        RightCurrentPage = nextRight.Page;
                    }
                    OnPropertyChanged(nameof(LeftMenuItems));
                    OnPropertyChanged(nameof(RightMenuItems));
                }
            });
            moveToRight = new RelayCommand(o =>
            {
                if (LeftMenuItems.Count > 1)
                {
                    var selectedItem = LeftMenuItems.FirstOrDefault(x => x.IsSelected);
                    if (selectedItem == null) return;

                    LeftCurrentPage = null;
                    RightCurrentPage = null;

                    foreach (var item in RightMenuItems)
                        item.IsSelected = false;

                    selectedItem.IsLeftSidePanel = false;
                    LeftMenuItems.Remove(selectedItem);
                    RightMenuItems.Insert(0, selectedItem);
                    RightCurrentPage = selectedItem.Page;

                    if (LeftMenuItems.Count > 1)
                    {
                        var nextLeft = LeftMenuItems.First();
                        nextLeft.IsSelected = true;
                        LeftCurrentPage = nextLeft.Page;
                    }
                    OnPropertyChanged(nameof(LeftMenuItems));
                    OnPropertyChanged(nameof(RightMenuItems));
                }
            });

            #endregion
        }

        public void ChangeVisibilityOfTabs()
        {
            // get total width of left and rigth side
            // iterate collection both side and...
             // calculte current width of tabs panel
             // if over width, cast item to invisible type
             
        }

        public void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        public event PropertyChangedEventHandler PropertyChanged;
        private void UpdateColumnWidths()
        {
            if (RightMenuItems.Count > 1)
            {
                LeftWidth = new GridLength(0.5, GridUnitType.Star);
                CenterWidth = new GridLength(0.01, GridUnitType.Star);
                RightWidth = new GridLength(0.5, GridUnitType.Star);
            }
            else
            {
                LeftWidth = new GridLength(1, GridUnitType.Star);
                CenterWidth = new GridLength(0, GridUnitType.Star);
                RightWidth = new GridLength(0, GridUnitType.Star);
            }

            OnPropertyChanged(nameof(LeftWidth));
            OnPropertyChanged(nameof(CenterWidth));
            OnPropertyChanged(nameof(RightWidth));
        }
        private void SelectAndBringToFront(MenuItem item, bool isLeft)
        {
            var collection = isLeft ? LeftMenuItems : RightMenuItems;
            collection.Remove(item);
            collection.Insert(0, item); // Перемещаем в начало, чтобы гарантированно влезла
            selectMenuItem.Execute(item);
            UpdateTabsVisibility(isLeft);
        }

        public void UpdateTabsVisibility(bool isLeft)
        {
            var items = isLeft ? LeftMenuItems : RightMenuItems;
            var collapseItem = isLeft ? _leftCollapseItem : _rightCollapseItem;
            double availableWidth = isLeft ? LeftItemSourceWidth : RightItemSourceWidth;

            if (availableWidth <= 0 || collapseItem == null) return;

            // Резервируем место под кнопку "Home" (слева ~60px) и саму кнопку "..." (~40px)
            double reservedWidth = isLeft ? 100 : 40;
            double maxTabsWidth = availableWidth - reservedWidth;

            double currentUsedWidth = 0;
            collapseItem.InvisibleMenuItems.Clear();

            foreach (var item in items)
            {
                if (item is CollapseMenuItem) continue;

                if (currentUsedWidth + item.PanelWidth <= maxTabsWidth)
                {
                    item.IsTabVisible = true;
                    currentUsedWidth += item.PanelWidth;
                }
                else
                {
                    item.IsTabVisible = false;
                    collapseItem.InvisibleMenuItems.Add(item);
                }
            }

            // Показываем кнопку "...", только если есть хотя бы одна скрытая вкладка
            collapseItem.IsTabVisible = collapseItem.InvisibleMenuItems.Count > 0;
        }
    }

}
