using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.VisualBasic.FileIO;

namespace QuickJPG
{
    public class ImageFileItem : INotifyPropertyChanged
    {
        private string _fullPath;
        private string _fileName;
        private bool _isRenamed;

        public string FullPath
        {
            get { return _fullPath; }
            set
            {
                if (_fullPath != value)
                {
                    _fullPath = value;
                    OnPropertyChanged("FullPath");
                    FileName = System.IO.Path.GetFileName(value);
                }
            }
        }

        public string FileName
        {
            get { return _fileName; }
            set
            {
                if (_fileName != value)
                {
                    _fileName = value;
                    OnPropertyChanged("FileName");
                }
            }
        }

        public bool IsRenamed
        {
            get { return _isRenamed; }
            set
            {
                if (_isRenamed != value)
                {
                    _isRenamed = value;
                    OnPropertyChanged("IsRenamed");
                    OnPropertyChanged("StatusIcon");
                }
            }
        }

        public string StatusIcon
        {
            get { return _isRenamed ? "✓" : ""; }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name)
        {
            if (PropertyChanged != null)
                PropertyChanged(this, new PropertyChangedEventArgs(name));
        }
    }

    public class MainWindow : Window
    {
        // Supported extensions
        private static readonly HashSet<string> SupportedExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".jpe", ".jfif", ".png", ".bmp", ".webp", ".gif", ".tif", ".tiff", ".ico"
        };

        // State
        private List<ImageFileItem> _allFiles = new List<ImageFileItem>();
        private ObservableCollection<ImageFileItem> _visibleFiles = new ObservableCollection<ImageFileItem>();
        private int _currentIndex = -1;
        private string _currentDirectory = "";
        private double _currentZoom = 1.0;
        private double _rotationAngle = 0;
        private Point _lastDragPoint;
        private bool _isDragging = false;
        private DispatcherTimer _toastTimer;

        // UI Controls
        private Border _mainRoot;
        private Image _imageView;
        private ScrollViewer _imageScrollViewer;
        private Grid _imageContainerGrid;
        private TextBlock _txtEmptyPrompt;
        private TextBlock _txtTitleInfo;
        private TextBlock _txtCounter;
        private TextBlock _txtDetails;
        private TextBlock _txtZoomInfo;
        private TextBlock _txtCurrentFolder;
        private TextBlock _txtToast;
        private Border _toastBorder;

        // Rename Controls
        private TextBox _txtPrefix;
        private TextBox _txtName;
        private TextBox _txtSuffix;
        private CheckBox _chkAutoAdvance;
        private CheckBox _chkApplyPrefixSuffixClipboard;
        private CheckBox _chkKeepExtension;
        private Button _btnRename;
        private Button _btnClipboardRename;
        private StackPanel _presetPanel;

        // Sidebar
        private Grid _sidebarGrid;
        private ListBox _fileListBox;
        private TextBox _txtSidebarFilter;
        private bool _sidebarVisible = true;
        private ColumnDefinition _sidebarCol;

        // Help Overlay
        private Border _helpOverlay;

        public MainWindow(string initialPath = null)
        {
            InitializeWindow();
            BuildUI();

            _toastTimer = new DispatcherTimer();
            _toastTimer.Interval = TimeSpan.FromSeconds(3);
            _toastTimer.Tick += (s, e) =>
            {
                _toastTimer.Stop();
                var anim = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(300));
                anim.Completed += (s2, e2) => _toastBorder.Visibility = Visibility.Collapsed;
                _toastBorder.BeginAnimation(UIElement.OpacityProperty, anim);
            };

            this.Loaded += (s, e) =>
            {
                if (!string.IsNullOrEmpty(initialPath))
                {
                    LoadFromPath(initialPath);
                }
                else
                {
                    // Check command line arguments
                    string[] args = Environment.GetCommandLineArgs();
                    if (args.Length > 1 && !string.IsNullOrEmpty(args[1]))
                    {
                        LoadFromPath(args[1]);
                    }
                }
            };
        }

        private void InitializeWindow()
        {
            this.Title = "QuickJPG Viewer & Rapid Renamer";
            this.Width = 1200;
            this.Height = 800;
            this.MinWidth = 800;
            this.MinHeight = 550;
            this.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            this.Background = new SolidColorBrush(Color.FromRgb(24, 24, 27)); // Dark zinc #18181B
            this.Foreground = new SolidColorBrush(Color.FromRgb(244, 244, 245));
            this.AllowDrop = true;

            this.Drop += MainWindow_Drop;
            this.DragOver += (s, e) =>
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                    e.Effects = DragDropEffects.Copy;
                else
                    e.Effects = DragDropEffects.None;
                e.Handled = true;
            };

            this.KeyDown += MainWindow_KeyDown;
        }

        private void BuildUI()
        {
            _mainRoot = new Border { Background = new SolidColorBrush(Color.FromRgb(18, 18, 20)) };
            var rootGrid = new Grid();
            _mainRoot.Child = rootGrid;

            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Top Bar (48px)
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Viewer + Sidebar
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Bottom Quick Rename Bar

            // Top Bar
            rootGrid.Children.Add(BuildTopBar());
            Grid.SetRow(rootGrid.Children[0], 0);

            // Center Content (Viewer + Sidebar)
            var centerGrid = new Grid();
            centerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            _sidebarCol = new ColumnDefinition { Width = new GridLength(260) };
            centerGrid.ColumnDefinitions.Add(_sidebarCol);

            // Left: Image View Area
            centerGrid.Children.Add(BuildImageViewer());
            Grid.SetColumn(centerGrid.Children[0], 0);

            // Right: Sidebar
            _sidebarGrid = BuildSidebar();
            centerGrid.Children.Add(_sidebarGrid);
            Grid.SetColumn(_sidebarGrid, 1);

            rootGrid.Children.Add(centerGrid);
            Grid.SetRow(centerGrid, 1);

            // Bottom Rename Bar
            var bottomBar = BuildBottomRenameBar();
            rootGrid.Children.Add(bottomBar);
            Grid.SetRow(bottomBar, 2);

            // Help Overlay (placed on top of everything)
            _helpOverlay = BuildHelpOverlay();
            rootGrid.Children.Add(_helpOverlay);
            Grid.SetRowSpan(_helpOverlay, 3);

            this.Content = _mainRoot;
        }

        #region UI Builders

        private FrameworkElement BuildTopBar()
        {
            var topBar = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 24, 27)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(12, 6, 12, 6),
                Height = 50
            };

            var dock = new DockPanel { LastChildFill = true };

            // Left controls
            var leftStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            // App Logo / Title
            var logo = new TextBlock
            {
                Text = "⚡ QuickJPG",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(59, 130, 246)), // Blue #3B82F6
                Margin = new Thickness(0, 0, 15, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            leftStack.Children.Add(logo);

            var btnOpenFolder = CreateTopButton("📁 Open Folder", "Open Folder (Ctrl+O)", (s, e) => OpenFolderDialog());
            var btnOpenFile = CreateTopButton("📄 Open File", "Open Image File", (s, e) => OpenFileDialog());
            var btnRefresh = CreateTopButton("🔄 Refresh", "Refresh Folder (F5)", (s, e) => RefreshFolder());

            leftStack.Children.Add(btnOpenFolder);
            leftStack.Children.Add(btnOpenFile);
            leftStack.Children.Add(btnRefresh);

            // Separator
            leftStack.Children.Add(new Rectangle { Width = 1, Height = 20, Fill = new SolidColorBrush(Color.FromRgb(45, 45, 50)), Margin = new Thickness(8, 0, 8, 0) });

            // Nav buttons
            var btnPrev = CreateTopButton("◀ Prev", "Previous Image (Left Arrow / A)", (s, e) => PreviousImage());
            var btnNext = CreateTopButton("Next ▶", "Next Image (Right Arrow / D / Space)", (s, e) => NextImage());
            leftStack.Children.Add(btnPrev);
            leftStack.Children.Add(btnNext);

            // Counter Badge
            _txtCounter = new TextBlock
            {
                Text = "0 / 0",
                Foreground = new SolidColorBrush(Color.FromRgb(220, 220, 230)),
                FontWeight = FontWeights.SemiBold,
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0)
            };
            leftStack.Children.Add(_txtCounter);

            dock.Children.Add(leftStack);
            DockPanel.SetDock(leftStack, Dock.Left);

            // Right controls
            var rightStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

            _txtDetails = new TextBlock
            {
                Text = "",
                Foreground = new SolidColorBrush(Color.FromRgb(161, 161, 170)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 12, 0)
            };
            rightStack.Children.Add(_txtDetails);

            _txtZoomInfo = new TextBlock
            {
                Text = "100%",
                Foreground = new SolidColorBrush(Color.FromRgb(161, 161, 170)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0)
            };
            rightStack.Children.Add(_txtZoomInfo);

            var btnZoomOut = CreateTopButton("−", "Zoom Out (-)", (s, e) => ChangeZoom(0.8));
            var btnZoomIn = CreateTopButton("+", "Zoom In (+)", (s, e) => ChangeZoom(1.25));
            var btnFit = CreateTopButton("Fit (0)", "Fit Image to Window (0 / W)", (s, e) => ResetZoomAndFit());
            var btnActual = CreateTopButton("100%", "Actual Size (1)", (s, e) => SetZoom(1.0));
            var btnRotate = CreateTopButton("↷ Rotate", "Rotate 90° Clockwise (R)", (s, e) => RotateImage(90));
            var btnFullscreen = CreateTopButton("⛶ Fullscreen", "Toggle Fullscreen (F11 / F)", (s, e) => ToggleFullscreen());
            var btnSidebar = CreateTopButton("☰ Files", "Toggle Sidebar (Tab)", (s, e) => ToggleSidebar());
            var btnHelp = CreateTopButton("❓ Shortcuts", "Keyboard Shortcuts (?)", (s, e) => ToggleHelp());

            rightStack.Children.Add(btnZoomOut);
            rightStack.Children.Add(btnZoomIn);
            rightStack.Children.Add(btnFit);
            rightStack.Children.Add(btnActual);
            rightStack.Children.Add(btnRotate);
            rightStack.Children.Add(btnFullscreen);
            rightStack.Children.Add(btnSidebar);
            rightStack.Children.Add(btnHelp);

            dock.Children.Add(rightStack);
            DockPanel.SetDock(rightStack, Dock.Right);

            // Center Folder / File title
            _txtTitleInfo = new TextBlock
            {
                Text = "No image loaded",
                Foreground = new SolidColorBrush(Color.FromRgb(212, 212, 216)),
                FontWeight = FontWeights.Medium,
                FontSize = 13,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            dock.Children.Add(_txtTitleInfo);

            topBar.Child = dock;
            return topBar;
        }

        private FrameworkElement BuildImageViewer()
        {
            var grid = new Grid
            {
                Background = new SolidColorBrush(Color.FromRgb(14, 14, 16)),
                ClipToBounds = true
            };

            _imageScrollViewer = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = Brushes.Transparent,
                Focusable = false
            };

            _imageContainerGrid = new Grid
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            _imageView = new Image
            {
                Stretch = Stretch.Uniform,
                LayoutTransform = new RotateTransform(0),
                RenderTransformOrigin = new Point(0.5, 0.5)
            };
            RenderOptions.SetBitmapScalingMode(_imageView, BitmapScalingMode.HighQuality);

            _imageContainerGrid.Children.Add(_imageView);
            _imageScrollViewer.Content = _imageContainerGrid;
            grid.Children.Add(_imageScrollViewer);

            // Empty state placeholder
            _txtEmptyPrompt = new TextBlock
            {
                Text = "Drag & Drop JPG files or folders here\n\nClick 'Open Folder' or press Ctrl+O\nNavigate with ◀ Left / Right ▶ Arrow Keys",
                Foreground = new SolidColorBrush(Color.FromRgb(113, 113, 122)),
                FontSize = 16,
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                LineHeight = 24
            };
            grid.Children.Add(_txtEmptyPrompt);

            // Mouse pan & zoom handlers
            _imageScrollViewer.PreviewMouseWheel += (s, e) =>
            {
                double factor = e.Delta > 0 ? 1.15 : 0.87;
                ChangeZoom(factor);
                e.Handled = true;
            };

            _imageScrollViewer.PreviewMouseDown += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Left && _currentZoom > 1.0)
                {
                    _isDragging = true;
                    _lastDragPoint = e.GetPosition(_imageScrollViewer);
                    _imageScrollViewer.CaptureMouse();
                }
                else if (e.ChangedButton == MouseButton.Middle)
                {
                    ResetZoomAndFit();
                }
            };

            _imageScrollViewer.PreviewMouseMove += (s, e) =>
            {
                if (_isDragging)
                {
                    Point current = e.GetPosition(_imageScrollViewer);
                    double dX = _lastDragPoint.X - current.X;
                    double dY = _lastDragPoint.Y - current.Y;
                    _imageScrollViewer.ScrollToHorizontalOffset(_imageScrollViewer.HorizontalOffset + dX);
                    _imageScrollViewer.ScrollToVerticalOffset(_imageScrollViewer.VerticalOffset + dY);
                    _lastDragPoint = current;
                }
            };

            _imageScrollViewer.PreviewMouseUp += (s, e) =>
            {
                if (_isDragging && e.ChangedButton == MouseButton.Left)
                {
                    _isDragging = false;
                    _imageScrollViewer.ReleaseMouseCapture();
                }
            };

            // Notification Toast in viewer corner
            _toastBorder = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(235, 16, 185, 129)), // Emerald #10B981
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(14, 8, 14, 8),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, 16, 20, 0),
                Visibility = Visibility.Collapsed,
                Effect = new System.Windows.Media.Effects.DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 10,
                    ShadowDepth = 2,
                    Opacity = 0.4
                }
            };

            _txtToast = new TextBlock
            {
                Text = "",
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                FontSize = 13
            };
            _toastBorder.Child = _txtToast;
            grid.Children.Add(_toastBorder);

            return grid;
        }

        private Grid BuildSidebar()
        {
            var grid = new Grid
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 24, 27)),
                Margin = new Thickness(1, 0, 0, 0)
            };

            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Search / Filter
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // List
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Folder Path

            // Filter bar
            var filterBorder = new Border
            {
                Padding = new Thickness(8),
                BorderBrush = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };

            _txtSidebarFilter = new TextBox
            {
                Background = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Padding = new Thickness(6, 4, 6, 4),
                FontSize = 12
            };
            _txtSidebarFilter.TextChanged += (s, e) => ApplyFilter(_txtSidebarFilter.Text);

            filterBorder.Child = _txtSidebarFilter;
            grid.Children.Add(filterBorder);
            Grid.SetRow(filterBorder, 0);

            // File ListBox
            _fileListBox = new ListBox
            {
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = new SolidColorBrush(Color.FromRgb(212, 212, 216)),
                ItemsSource = _visibleFiles
            };

            // Custom ItemTemplate for FileListBox
            var factory = new FrameworkElementFactory(typeof(DockPanel));
            
            // Status Icon (Green checkmark for renamed)
            var statusFactory = new FrameworkElementFactory(typeof(TextBlock));
            statusFactory.SetBinding(TextBlock.TextProperty, new Binding("StatusIcon"));
            statusFactory.SetValue(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(16, 185, 129)));
            statusFactory.SetValue(TextBlock.FontWeightProperty, FontWeights.Bold);
            statusFactory.SetValue(TextBlock.MarginProperty, new Thickness(0, 0, 6, 0));
            statusFactory.SetValue(DockPanel.DockProperty, Dock.Right);
            factory.AppendChild(statusFactory);

            // File name
            var nameFactory = new FrameworkElementFactory(typeof(TextBlock));
            nameFactory.SetBinding(TextBlock.TextProperty, new Binding("FileName"));
            nameFactory.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
            nameFactory.SetValue(TextBlock.FontSizeProperty, 12.0);
            factory.AppendChild(nameFactory);

            _fileListBox.ItemTemplate = new DataTemplate { VisualTree = factory };

            // Styling ItemContainer
            var style = new Style(typeof(ListBoxItem));
            style.Setters.Add(new Setter(ListBoxItem.PaddingProperty, new Thickness(8, 5, 8, 5)));
            style.Setters.Add(new Setter(ListBoxItem.CursorProperty, Cursors.Hand));
            _fileListBox.ItemContainerStyle = style;

            _fileListBox.SelectionChanged += (s, e) =>
            {
                var item = _fileListBox.SelectedItem as ImageFileItem;
                if (item != null)
                {
                    int index = _allFiles.IndexOf(item);
                    if (index >= 0 && index != _currentIndex)
                    {
                        NavigateToIndex(index);
                    }
                }
            };

            grid.Children.Add(_fileListBox);
            Grid.SetRow(_fileListBox, 1);

            // Folder footer
            var footer = new Border
            {
                Padding = new Thickness(8),
                BorderBrush = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                BorderThickness = new Thickness(0, 1, 0, 0)
            };
            _txtCurrentFolder = new TextBlock
            {
                Text = "No folder selected",
                Foreground = new SolidColorBrush(Color.FromRgb(113, 113, 122)),
                FontSize = 11,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            footer.Child = _txtCurrentFolder;
            grid.Children.Add(footer);
            Grid.SetRow(footer, 2);

            return grid;
        }

        private FrameworkElement BuildBottomRenameBar()
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 24, 27)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(14, 10, 14, 12)
            };

            var mainStack = new StackPanel { Orientation = Orientation.Vertical };

            // Row 1: Prefix + Target Name + Suffix + Action Buttons
            var row1 = new Grid();
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Prefix
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Base Name
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Suffix
            row1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto }); // Buttons

            // Prefix Box
            var prefixStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 8, 0) };
            prefixStack.Children.Add(new TextBlock
            {
                Text = "Prefix:",
                Foreground = new SolidColorBrush(Color.FromRgb(161, 161, 170)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 0)
            });
            _txtPrefix = CreateInputTextBox(110, "e.g. img_");
            prefixStack.Children.Add(_txtPrefix);
            row1.Children.Add(prefixStack);
            Grid.SetColumn(prefixStack, 0);

            // Name Box (Main target)
            var nameStack = new DockPanel { Margin = new Thickness(0, 0, 8, 0) };
            var nameLabel = new TextBlock
            {
                Text = "Name:",
                Foreground = new SolidColorBrush(Color.FromRgb(161, 161, 170)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };
            nameStack.Children.Add(nameLabel);
            DockPanel.SetDock(nameLabel, Dock.Left);

            _txtName = new TextBox
            {
                Background = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                Foreground = Brushes.White,
                CaretBrush = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 6, 8, 6),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center
            };
            _txtName.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    ExecuteRename();
                    e.Handled = true;
                }
                else if (e.Key == Key.Escape)
                {
                    Keyboard.ClearFocus();
                    _imageScrollViewer.Focus();
                    e.Handled = true;
                }
            };
            nameStack.Children.Add(_txtName);
            row1.Children.Add(nameStack);
            Grid.SetColumn(nameStack, 1);

            // Suffix Box
            var suffixStack = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 10, 0) };
            suffixStack.Children.Add(new TextBlock
            {
                Text = "Suffix:",
                Foreground = new SolidColorBrush(Color.FromRgb(161, 161, 170)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 4, 0)
            });
            _txtSuffix = CreateInputTextBox(110, "e.g. _suffix");
            suffixStack.Children.Add(_txtSuffix);
            row1.Children.Add(suffixStack);
            Grid.SetColumn(suffixStack, 2);

            // Buttons: Rename, Clipboard Rename, Delete
            var btnStack = new StackPanel { Orientation = Orientation.Horizontal };

            _btnRename = new Button
            {
                Content = "⚡ Rename (Enter)",
                Background = new SolidColorBrush(Color.FromRgb(37, 99, 235)), // Blue #2563EB
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(14, 6, 14, 6),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 6, 0)
            };
            _btnRename.Click += (s, e) => ExecuteRename();
            btnStack.Children.Add(_btnRename);

            _btnClipboardRename = new Button
            {
                Content = "📋 Paste Clip (Ctrl+V)",
                Background = new SolidColorBrush(Color.FromRgb(79, 70, 229)), // Indigo #4F46E5
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(12, 6, 12, 6),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 6, 0)
            };
            _btnClipboardRename.Click += (s, e) => RenameFromClipboard();
            btnStack.Children.Add(_btnClipboardRename);

            var btnDelete = new Button
            {
                Content = "🗑️ Del",
                Background = new SolidColorBrush(Color.FromRgb(220, 38, 38)), // Red #DC2626
                Foreground = Brushes.White,
                FontWeight = FontWeights.SemiBold,
                Padding = new Thickness(10, 6, 10, 6),
                BorderThickness = new Thickness(0),
                Cursor = Cursors.Hand
            };
            btnDelete.Click += (s, e) => DeleteCurrentImage();
            btnStack.Children.Add(btnDelete);

            row1.Children.Add(btnStack);
            Grid.SetColumn(btnStack, 3);

            mainStack.Children.Add(row1);

            // Row 2: Options & Quick Tag Pills
            var row2 = new DockPanel { Margin = new Thickness(0, 8, 0, 0), LastChildFill = true };

            // Checkboxes on right
            var chkStack = new StackPanel { Orientation = Orientation.Horizontal };

            _chkAutoAdvance = new CheckBox
            {
                Content = "Auto Advance to Next (Enter)",
                IsChecked = true,
                Foreground = new SolidColorBrush(Color.FromRgb(212, 212, 216)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 14, 0)
            };
            chkStack.Children.Add(_chkAutoAdvance);

            _chkApplyPrefixSuffixClipboard = new CheckBox
            {
                Content = "Apply Prefix/Suffix to Clipboard",
                IsChecked = true,
                Foreground = new SolidColorBrush(Color.FromRgb(212, 212, 216)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 14, 0)
            };
            chkStack.Children.Add(_chkApplyPrefixSuffixClipboard);

            _chkKeepExtension = new CheckBox
            {
                Content = "Auto-detect extension (.jpg)",
                IsChecked = true,
                Foreground = new SolidColorBrush(Color.FromRgb(161, 161, 170)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            chkStack.Children.Add(_chkKeepExtension);

            row2.Children.Add(chkStack);
            DockPanel.SetDock(chkStack, Dock.Right);

            // Preset Suffix buttons on left
            _presetPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _presetPanel.Children.Add(new TextBlock
            {
                Text = "Quick Suffixes:",
                Foreground = new SolidColorBrush(Color.FromRgb(113, 113, 122)),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });

            string[] defaultPresets = new string[] { "_suffix", "_front", "_back", "_side", "_valid", "_crop", "_raw" };
            foreach (var preset in defaultPresets)
            {
                string p = preset;
                var pill = CreateTagPill(p, (s, e) =>
                {
                    _txtSuffix.Text = p;
                });
                _presetPanel.Children.Add(pill);
            }

            row2.Children.Add(_presetPanel);
            mainStack.Children.Add(row2);

            border.Child = mainStack;
            return border;
        }

        private TextBox CreateInputTextBox(double width, string placeholder)
        {
            var tb = new TextBox
            {
                Width = width,
                Background = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                Foreground = Brushes.White,
                CaretBrush = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 4, 6, 4),
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            tb.KeyDown += (s, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    ExecuteRename();
                    e.Handled = true;
                }
            };
            return tb;
        }

        private Button CreateTagPill(string text, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = text,
                Background = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                Foreground = new SolidColorBrush(Color.FromRgb(212, 212, 216)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 4, 0),
                FontSize = 11,
                Cursor = Cursors.Hand
            };
            btn.Click += onClick;
            return btn;
        }

        private Button CreateTopButton(string text, string tooltip, RoutedEventHandler onClick)
        {
            var btn = new Button
            {
                Content = text,
                ToolTip = tooltip,
                Background = new SolidColorBrush(Color.FromRgb(39, 39, 42)),
                Foreground = new SolidColorBrush(Color.FromRgb(228, 228, 231)),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 4, 0),
                FontSize = 12,
                Cursor = Cursors.Hand
            };
            btn.Click += onClick;
            return btn;
        }

        private Border BuildHelpOverlay()
        {
            var border = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(200, 10, 10, 12)),
                Visibility = Visibility.Collapsed,
                Padding = new Thickness(40)
            };

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(24, 24, 27)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(63, 63, 70)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(24),
                MaxWidth = 650,
                MaxHeight = 550,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var stack = new StackPanel();

            var title = new TextBlock
            {
                Text = "⚡ QuickJPG Keyboard Shortcuts & Guide",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(59, 130, 246)),
                Margin = new Thickness(0, 0, 0, 16)
            };
            stack.Children.Add(title);

            string[,] shortcuts = new string[,]
            {
                { "◀ Left Arrow / A / PageUp", "Previous Image" },
                { "▶ Right Arrow / D / Space / PageDown", "Next Image" },
                { "F2 or R", "Focus Rename Box" },
                { "Enter (in rename box)", "Execute Rename & Auto-advance" },
                { "Ctrl+V / Alt+V", "Paste text from Clipboard and Rename" },
                { "Auto-increment", "If filename exists, silently appends _1, _2, _3 without popups" },
                { "0 or W", "Fit image to window" },
                { "1", "Actual size (100% Zoom)" },
                { "Ctrl + Mouse Wheel / +/-", "Zoom In / Out" },
                { "Left Click + Drag", "Pan image when zoomed in" },
                { "F11 or F", "Toggle Fullscreen mode" },
                { "Tab", "Toggle Files Sidebar" },
                { "Delete", "Move current image to Windows Recycle Bin" },
                { "Esc", "Unfocus input / Close help / Exit fullscreen" }
            };

            for (int i = 0; i < shortcuts.GetLength(0); i++)
            {
                var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                var keyBlock = new TextBlock
                {
                    Text = shortcuts[i, 0],
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(Color.FromRgb(244, 244, 245)),
                    Width = 260
                };
                var descBlock = new TextBlock
                {
                    Text = shortcuts[i, 1],
                    Foreground = new SolidColorBrush(Color.FromRgb(161, 161, 170))
                };
                row.Children.Add(keyBlock);
                DockPanel.SetDock(keyBlock, Dock.Left);
                row.Children.Add(descBlock);
                stack.Children.Add(row);
            }

            var btnClose = new Button
            {
                Content = "Got it (Esc)",
                Background = new SolidColorBrush(Color.FromRgb(37, 99, 235)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                Padding = new Thickness(16, 8, 16, 8),
                Margin = new Thickness(0, 20, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Right,
                Cursor = Cursors.Hand
            };
            btnClose.Click += (s, e) => _helpOverlay.Visibility = Visibility.Collapsed;
            stack.Children.Add(btnClose);

            card.Child = stack;
            border.Child = card;
            return border;
        }

        #endregion

        #region File Loading & Navigation

        public void LoadFromPath(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    string dir = System.IO.Path.GetDirectoryName(path);
                    LoadFolder(dir, path);
                }
                else if (Directory.Exists(path))
                {
                    LoadFolder(path);
                }
            }
            catch (Exception ex)
            {
                ShowToast("Error loading path: " + ex.Message, isError: true);
            }
        }

        public void LoadFolder(string folderPath, string targetFileToSelect = null)
        {
            if (!Directory.Exists(folderPath)) return;

            _currentDirectory = folderPath;
            _txtCurrentFolder.Text = folderPath;

            var dirInfo = new DirectoryInfo(folderPath);
            var files = dirInfo.GetFiles("*.*", System.IO.SearchOption.TopDirectoryOnly)
                .Where(f => SupportedExts.Contains(f.Extension))
                .OrderBy(f => f.Name, new NaturalStringComparer())
                .Select(f => new ImageFileItem { FullPath = f.FullName, FileName = f.Name, IsRenamed = false })
                .ToList();

            _allFiles = files;
            ApplyFilter(_txtSidebarFilter.Text);

            if (_allFiles.Count > 0)
            {
                int targetIndex = 0;
                if (!string.IsNullOrEmpty(targetFileToSelect))
                {
                    int found = _allFiles.FindIndex(f => string.Equals(f.FullPath, targetFileToSelect, StringComparison.OrdinalIgnoreCase));
                    if (found >= 0) targetIndex = found;
                }
                NavigateToIndex(targetIndex);
            }
            else
            {
                _currentIndex = -1;
                _imageView.Source = null;
                _txtEmptyPrompt.Text = "No JPG or supported image files found in:\n" + folderPath;
                _txtEmptyPrompt.Visibility = Visibility.Visible;
                UpdateHeaderInfo();
            }
        }

        private void RefreshFolder()
        {
            if (string.IsNullOrEmpty(_currentDirectory) || !Directory.Exists(_currentDirectory))
                return;

            string currentPath = (_currentIndex >= 0 && _currentIndex < _allFiles.Count) ? _allFiles[_currentIndex].FullPath : null;
            LoadFolder(_currentDirectory, currentPath);
            ShowToast("Folder refreshed");
        }

        public void NavigateToIndex(int index)
        {
            if (_allFiles.Count == 0)
            {
                _currentIndex = -1;
                _imageView.Source = null;
                _txtEmptyPrompt.Visibility = Visibility.Visible;
                UpdateHeaderInfo();
                return;
            }

            if (index < 0) index = 0;
            if (index >= _allFiles.Count) index = _allFiles.Count - 1;

            _currentIndex = index;
            var item = _allFiles[index];

            LoadImageToViewer(item.FullPath);
            UpdateHeaderInfo();

            // Populate Rename Input
            string nameWithoutExt = System.IO.Path.GetFileNameWithoutExtension(item.FullPath);
            _txtName.Text = nameWithoutExt;

            // Sync sidebar selection
            _fileListBox.SelectedItem = item;
            _fileListBox.ScrollIntoView(item);
        }

        public void NextImage()
        {
            if (_allFiles.Count == 0) return;
            int next = _currentIndex + 1;
            if (next >= _allFiles.Count) next = 0; // wrap around
            NavigateToIndex(next);
        }

        public void PreviousImage()
        {
            if (_allFiles.Count == 0) return;
            int prev = _currentIndex - 1;
            if (prev < 0) prev = _allFiles.Count - 1; // wrap around
            NavigateToIndex(prev);
        }

        private void LoadImageToViewer(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    _imageView.Source = null;
                    _txtEmptyPrompt.Text = "File not found:\n" + filePath;
                    _txtEmptyPrompt.Visibility = Visibility.Visible;
                    return;
                }

                // Zero-lock load
                byte[] bytes = File.ReadAllBytes(filePath);
                using (var ms = new MemoryStream(bytes))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = ms;
                    bitmap.EndInit();
                    bitmap.Freeze();

                    _imageView.Source = bitmap;
                    _rotationAngle = 0;
                    _imageView.LayoutTransform = new RotateTransform(0);
                    _txtEmptyPrompt.Visibility = Visibility.Collapsed;

                    var fi = new FileInfo(filePath);
                    _txtDetails.Text = string.Format("{0} × {1} px  |  {2}", bitmap.PixelWidth, bitmap.PixelHeight, FormatBytes(fi.Length));

                    ResetZoomAndFit();
                }
            }
            catch (Exception ex)
            {
                _imageView.Source = null;
                _txtEmptyPrompt.Text = "Failed to load image:\n" + ex.Message;
                _txtEmptyPrompt.Visibility = Visibility.Visible;
            }
        }

        private void UpdateHeaderInfo()
        {
            if (_currentIndex >= 0 && _currentIndex < _allFiles.Count)
            {
                var item = _allFiles[_currentIndex];
                _txtCounter.Text = string.Format("{0} / {1}", _currentIndex + 1, _allFiles.Count);
                _txtTitleInfo.Text = item.FileName;
            }
            else
            {
                _txtCounter.Text = "0 / 0";
                _txtTitleInfo.Text = "No file";
                _txtDetails.Text = "";
            }
        }

        #endregion

        #region Renaming & Auto-Increment

        public void ExecuteRename()
        {
            if (_currentIndex < 0 || _currentIndex >= _allFiles.Count) return;

            var currentItem = _allFiles[_currentIndex];
            string oldPath = currentItem.FullPath;
            if (!File.Exists(oldPath))
            {
                ShowToast("File no longer exists: " + currentItem.FileName, isError: true);
                return;
            }

            string rawInput = _txtName.Text.Trim();
            if (string.IsNullOrEmpty(rawInput))
            {
                ShowToast("Rename failed: Name cannot be empty", isError: true);
                return;
            }

            string currentExt = System.IO.Path.GetExtension(oldPath);
            string prefix = (_txtPrefix.Text ?? "").Trim();
            string suffix = (_txtSuffix.Text ?? "").Trim();

            // Extract base name if user typed the extension manually
            string baseInput = rawInput;
            string inputExt = System.IO.Path.GetExtension(rawInput);
            if (!string.IsNullOrEmpty(inputExt) && SupportedExts.Contains(inputExt))
            {
                baseInput = System.IO.Path.GetFileNameWithoutExtension(rawInput);
                if (!_chkKeepExtension.IsChecked.GetValueOrDefault())
                {
                    currentExt = inputExt;
                }
            }

            // Clean sanitized base name
            string sanitizedBase = SanitizeFileName(baseInput);
            string sanitizedPrefix = SanitizeFileName(prefix);
            string sanitizedSuffix = SanitizeFileName(suffix);

            string targetBaseName = string.Format("{0}{1}{2}", sanitizedPrefix, sanitizedBase, sanitizedSuffix).Trim();
            if (string.IsNullOrEmpty(targetBaseName)) targetBaseName = "image";

            string folder = System.IO.Path.GetDirectoryName(oldPath);

            // AUTO INCREMENT RESOLUTION (NO POPUP CONFIRMATION!)
            bool wasIncremented = false;
            string resolvedPath = ResolveUniqueFilePath(folder, targetBaseName, currentExt, oldPath, out wasIncremented);

            // If path didn't change at all
            if (string.Equals(resolvedPath, oldPath, StringComparison.OrdinalIgnoreCase))
            {
                ShowToast("Filename unchanged");
                if (_chkAutoAdvance.IsChecked.GetValueOrDefault()) NextImage();
                return;
            }

            try
            {
                File.Move(oldPath, resolvedPath);

                string newFileName = System.IO.Path.GetFileName(resolvedPath);
                currentItem.FullPath = resolvedPath;
                currentItem.FileName = newFileName;
                currentItem.IsRenamed = true;

                UpdateHeaderInfo();
                _txtName.Text = System.IO.Path.GetFileNameWithoutExtension(resolvedPath);

                if (wasIncremented)
                {
                    ShowToast(string.Format("✓ Renamed to: {0} (auto-incremented)", newFileName));
                }
                else
                {
                    ShowToast(string.Format("✓ Renamed to: {0}", newFileName));
                }

                if (_chkAutoAdvance.IsChecked.GetValueOrDefault())
                {
                    NextImage();
                }
            }
            catch (Exception ex)
            {
                ShowToast("Rename error: " + ex.Message, isError: true);
            }
        }

        public void RenameFromClipboard()
        {
            if (_currentIndex < 0 || _currentIndex >= _allFiles.Count) return;

            try
            {
                if (!Clipboard.ContainsText())
                {
                    ShowToast("Clipboard does not contain text", isError: true);
                    return;
                }

                string clipText = Clipboard.GetText();
                if (string.IsNullOrWhiteSpace(clipText))
                {
                    ShowToast("Clipboard text is empty", isError: true);
                    return;
                }

                // Strip newlines / extra whitespace
                clipText = clipText.Replace("\r", " ").Replace("\n", " ").Trim();

                // If user typed extension in clipboard text, extract base
                string clipBase = clipText;
                string ext = System.IO.Path.GetExtension(clipText);
                if (!string.IsNullOrEmpty(ext) && SupportedExts.Contains(ext))
                {
                    clipBase = System.IO.Path.GetFileNameWithoutExtension(clipText);
                }

                _txtName.Text = SanitizeFileName(clipBase);

                // Execute the rename
                ExecuteRename();
            }
            catch (Exception ex)
            {
                ShowToast("Clipboard error: " + ex.Message, isError: true);
            }
        }

        public static string ResolveUniqueFilePath(string folder, string baseName, string ext, string currentFilePath, out bool wasIncremented)
        {
            wasIncremented = false;
            string targetPath = System.IO.Path.Combine(folder, baseName + ext);

            // If same file path as current file, no conflict
            if (string.Equals(targetPath, currentFilePath, StringComparison.OrdinalIgnoreCase))
                return targetPath;

            // If file does not exist, use clean name
            if (!File.Exists(targetPath))
                return targetPath;

            // Collision detected! Auto-increment silently without dialog:
            // e.g. baseName_1.ext, baseName_2.ext, baseName_3.ext, ...
            wasIncremented = true;
            int counter = 1;
            while (true)
            {
                string candidatePath = System.IO.Path.Combine(folder, string.Format("{0}_{1}{2}", baseName, counter, ext));
                if (string.Equals(candidatePath, currentFilePath, StringComparison.OrdinalIgnoreCase) || !File.Exists(candidatePath))
                {
                    return candidatePath;
                }
                counter++;
            }
        }

        public static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            char[] invalidChars = System.IO.Path.GetInvalidFileNameChars();
            var sb = new StringBuilder();
            foreach (char c in name)
            {
                if (Array.IndexOf(invalidChars, c) >= 0 || c == '\r' || c == '\n' || c == '\t')
                    sb.Append('_');
                else
                    sb.Append(c);
            }
            return sb.ToString().Trim();
        }

        private void DeleteCurrentImage()
        {
            if (_currentIndex < 0 || _currentIndex >= _allFiles.Count) return;

            var item = _allFiles[_currentIndex];
            string path = item.FullPath;

            var result = MessageBox.Show(string.Format("Move '{0}' to Recycle Bin?", item.FileName), "Delete Image", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                if (File.Exists(path))
                {
                    FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                }

                int oldIndex = _currentIndex;
                _allFiles.RemoveAt(_currentIndex);
                ApplyFilter(_txtSidebarFilter.Text);

                ShowToast(string.Format("Moved '{0}' to Recycle Bin", item.FileName));

                if (_allFiles.Count > 0)
                {
                    if (oldIndex >= _allFiles.Count) oldIndex = _allFiles.Count - 1;
                    NavigateToIndex(oldIndex);
                }
                else
                {
                    _currentIndex = -1;
                    _imageView.Source = null;
                    _txtEmptyPrompt.Text = "Folder is empty.";
                    _txtEmptyPrompt.Visibility = Visibility.Visible;
                    UpdateHeaderInfo();
                }
            }
            catch (Exception ex)
            {
                ShowToast("Delete error: " + ex.Message, isError: true);
            }
        }

        #endregion

        #region Zoom, Pan, Rotation & Transform

        private void ResetZoomAndFit()
        {
            _currentZoom = 1.0;
            var bmp = _imageView.Source as BitmapSource;
            if (bmp != null)
            {
                _imageView.Stretch = Stretch.Uniform;
                _imageView.Width = double.NaN;
                _imageView.Height = double.NaN;
            }
            _txtZoomInfo.Text = "Fit";
        }

        private void SetZoom(double zoom)
        {
            _currentZoom = zoom;
            var bmp = _imageView.Source as BitmapSource;
            if (bmp != null)
            {
                _imageView.Stretch = Stretch.Fill;
                _imageView.Width = bmp.PixelWidth * _currentZoom;
                _imageView.Height = bmp.PixelHeight * _currentZoom;
            }
            _txtZoomInfo.Text = string.Format("{0:0}%", _currentZoom * 100);
        }

        private void ChangeZoom(double factor)
        {
            double newZoom = _currentZoom * factor;
            if (newZoom < 0.1) newZoom = 0.1;
            if (newZoom > 20.0) newZoom = 20.0;
            SetZoom(newZoom);
        }

        private void RotateImage(double deltaAngle)
        {
            _rotationAngle = (_rotationAngle + deltaAngle) % 360;
            _imageView.LayoutTransform = new RotateTransform(_rotationAngle);
        }

        private void ToggleFullscreen()
        {
            if (this.WindowStyle == WindowStyle.None)
            {
                this.WindowStyle = WindowStyle.SingleBorderWindow;
                this.WindowState = WindowState.Normal;
            }
            else
            {
                this.WindowStyle = WindowStyle.None;
                this.WindowState = WindowState.Maximized;
            }
        }

        private void ToggleSidebar()
        {
            _sidebarVisible = !_sidebarVisible;
            _sidebarCol.Width = _sidebarVisible ? new GridLength(260) : new GridLength(0);
            _sidebarGrid.Visibility = _sidebarVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ToggleHelp()
        {
            _helpOverlay.Visibility = _helpOverlay.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        }

        #endregion

        #region Keyboard & Drag Drop

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            bool isTyping = (Keyboard.FocusedElement is TextBox);

            if (_helpOverlay.Visibility == Visibility.Visible)
            {
                if (e.Key == Key.Escape || e.Key == Key.Enter || e.Key == Key.F1)
                {
                    _helpOverlay.Visibility = Visibility.Collapsed;
                    e.Handled = true;
                }
                return;
            }

            if (e.Key == Key.F11 || (!isTyping && e.Key == Key.F))
            {
                ToggleFullscreen();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Escape)
            {
                if (this.WindowStyle == WindowStyle.None)
                {
                    ToggleFullscreen();
                }
                else
                {
                    Keyboard.ClearFocus();
                    _imageScrollViewer.Focus();
                }
                e.Handled = true;
                return;
            }

            // Focus rename input: F2 or R (when not already typing)
            if (e.Key == Key.F2 || (!isTyping && e.Key == Key.R))
            {
                _txtName.Focus();
                _txtName.SelectAll();
                e.Handled = true;
                return;
            }

            // Clipboard Rename shortcut: Ctrl+V or Alt+V (when not focused on rename box)
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.V)
            {
                if (!isTyping)
                {
                    RenameFromClipboard();
                    e.Handled = true;
                    return;
                }
            }

            if (Keyboard.Modifiers == ModifierKeys.Alt && e.Key == Key.V)
            {
                RenameFromClipboard();
                e.Handled = true;
                return;
            }

            // Open Folder: Ctrl+O
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.O)
            {
                OpenFolderDialog();
                e.Handled = true;
                return;
            }

            // Refresh: F5
            if (e.Key == Key.F5)
            {
                RefreshFolder();
                e.Handled = true;
                return;
            }

            // Delete key (when not typing in textbox)
            if (!isTyping && e.Key == Key.Delete)
            {
                DeleteCurrentImage();
                e.Handled = true;
                return;
            }

            // Help: ? or F1
            if (!isTyping && (e.Key == Key.OemQuestion || e.Key == Key.F1))
            {
                ToggleHelp();
                e.Handled = true;
                return;
            }

            // Sidebar toggle: Tab (when not typing)
            if (!isTyping && e.Key == Key.Tab)
            {
                ToggleSidebar();
                e.Handled = true;
                return;
            }

            // Fit Zoom: 0 or W (when not typing)
            if (!isTyping && (e.Key == Key.D0 || e.Key == Key.NumPad0 || e.Key == Key.W))
            {
                ResetZoomAndFit();
                e.Handled = true;
                return;
            }

            // 100% Zoom: 1 (when not typing)
            if (!isTyping && (e.Key == Key.D1 || e.Key == Key.NumPad1))
            {
                SetZoom(1.0);
                e.Handled = true;
                return;
            }

            // Navigation keys (Left / Right / Up / Down / PageUp / PageDown / Space / A / D)
            if (!isTyping)
            {
                if (e.Key == Key.Right || e.Key == Key.D || e.Key == Key.PageDown || e.Key == Key.Space || e.Key == Key.Down)
                {
                    NextImage();
                    e.Handled = true;
                }
                else if (e.Key == Key.Left || e.Key == Key.A || e.Key == Key.PageUp || e.Key == Key.Up)
                {
                    PreviousImage();
                    e.Handled = true;
                }
                else if (e.Key == Key.Home)
                {
                    NavigateToIndex(0);
                    e.Handled = true;
                }
                else if (e.Key == Key.End)
                {
                    NavigateToIndex(_allFiles.Count - 1);
                    e.Handled = true;
                }
                else if (e.Key == Key.OemPlus || e.Key == Key.Add)
                {
                    ChangeZoom(1.25);
                    e.Handled = true;
                }
                else if (e.Key == Key.OemMinus || e.Key == Key.Subtract)
                {
                    ChangeZoom(0.8);
                    e.Handled = true;
                }
            }
        }

        private void MainWindow_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    LoadFromPath(files[0]);
                }
            }
        }

        private void OpenFolderDialog()
        {
            using (var dialog = new System.Windows.Forms.FolderBrowserDialog())
            {
                dialog.Description = "Select a folder with JPG or image files to view and rename";
                if (!string.IsNullOrEmpty(_currentDirectory) && Directory.Exists(_currentDirectory))
                {
                    dialog.SelectedPath = _currentDirectory;
                }
                if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    LoadFolder(dialog.SelectedPath);
                }
            }
        }

        private void OpenFileDialog()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Select an image file",
                Filter = "JPG & Image Files (*.jpg;*.jpeg;*.png;*.webp;*.bmp)|*.jpg;*.jpeg;*.png;*.webp;*.bmp;*.jfif|All Files (*.*)|*.*"
            };
            if (dialog.ShowDialog() == true)
            {
                LoadFromPath(dialog.FileName);
            }
        }

        #endregion

        #region Helpers & Toast

        private void ApplyFilter(string query)
        {
            _visibleFiles.Clear();
            if (string.IsNullOrWhiteSpace(query) || query == "Filter files...")
            {
                foreach (var f in _allFiles) _visibleFiles.Add(f);
            }
            else
            {
                string q = query.ToLower();
                foreach (var f in _allFiles)
                {
                    if (f.FileName.ToLower().Contains(q)) _visibleFiles.Add(f);
                }
            }
        }

        private void ShowToast(string message, bool isError = false)
        {
            _txtToast.Text = message;
            _toastBorder.Background = isError
                ? new SolidColorBrush(Color.FromArgb(235, 239, 68, 68)) // Red #EF4444
                : new SolidColorBrush(Color.FromArgb(235, 16, 185, 129)); // Green #10B981

            _toastBorder.Visibility = Visibility.Visible;
            _toastBorder.Opacity = 1.0;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1048576) return string.Format("{0:0.0} MB", bytes / 1048576.0);
            if (bytes >= 1024) return string.Format("{0:0} KB", bytes / 1024.0);
            return string.Format("{0} B", bytes);
        }

        #endregion
    }

    public class NaturalStringComparer : IComparer<string>
    {
        [System.Runtime.InteropServices.DllImport("shlwapi.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern int StrCmpLogicalW(string psz1, string psz2);

        public int Compare(string x, string y)
        {
            return StrCmpLogicalW(x, y);
        }
    }

    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            var app = new Application();
            string initialPath = (args != null && args.Length > 0) ? args[0] : null;
            var window = new MainWindow(initialPath);
            app.Run(window);
        }
    }
}
