#nullable disable

using MercatorMapApp.Services;
using MercatorMapApp.ViewModels;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MercatorMapApp
{
    public partial class MainWindow : Window
    {
        private MapViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();

            _viewModel = new MapViewModel();
            this.DataContext = _viewModel;

            this.Loaded += MainWindow_Loaded;

            // Zoom dəyişəndə xəritəni yenilə
            _viewModel.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(_viewModel.ZoomLevel))
                {
                    LoadMapTiles();
                }
            };
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            if (MapCanvas != null && _viewModel != null)
            {
                _viewModel.MapWidth = MapCanvas.ActualWidth;
                _viewModel.MapHeight = MapCanvas.ActualHeight;

                // Xəritə mərkəz xətlərini tənzimlə
                UpdateCrosshair();

                // Tile-ları yüklə
                LoadMapTiles();
            }

            if (InstructionOverlay != null)
            {
                System.Threading.Tasks.Task.Delay(3000).ContinueWith(_ =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        if (InstructionOverlay != null)
                        {
                            InstructionOverlay.Visibility = Visibility.Collapsed;
                        }
                    });
                });
            }
        }

        // <summary>
        /// Xəritə tile-larını yüklə
        /// </summary>
        private void LoadMapTiles()
        {
            try
            {
                // Köhnə tile-ları təmizlə
                TileContainer.Children.Clear();

                // Yeni tile grid yarat
                var tileGrid = MapTileService.CreateTileGrid(
                    40.4093,  // Bakı Lat
                    49.8671,  // Bakı Lng
                    _viewModel.ZoomLevel,
                    MapCanvas.ActualWidth,
                    MapCanvas.ActualHeight
                );

                // Tile grid-i birbaşa əlavə et (Children-i yox, Canvas-ı)
                Canvas.SetLeft(tileGrid, 0);
                Canvas.SetTop(tileGrid, 0);
                TileContainer.Children.Add(tileGrid);

                _viewModel.StatusText = $"✓ Xəritə yükləndi - Zoom: {_viewModel.ZoomLevel}";
            }
            catch (Exception ex)
            {
                _viewModel.StatusText = $"❌ Xəritə xətası: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"LoadMapTiles ERROR: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            }
        }

        private void LocationCombo_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (LocationCombo.SelectedItem is ComboBoxItem item && _viewModel != null)
            {
                string location = item.Content.ToString().Split(' ')[1]; // "🇦🇿 Bakı" → "Bakı"
                _viewModel.GoToLocation(location);
                LoadMapTiles(); // Xəritəni yenilə
            }
        }

        /// <summary>
        /// Mərkəz xətlərini yenilə
        /// </summary>
        private void UpdateCrosshair()
        {
            if (HorizontalLine != null && VerticalLine != null && MapCanvas != null)
            {
                double centerX = MapCanvas.ActualWidth / 2;
                double centerY = MapCanvas.ActualHeight / 2;

                HorizontalLine.Y1 = centerY;
                HorizontalLine.Y2 = centerY;
                HorizontalLine.X2 = MapCanvas.ActualWidth;

                VerticalLine.X1 = centerX;
                VerticalLine.X2 = centerX;
                VerticalLine.Y2 = MapCanvas.ActualHeight;
            }
        }

        private void MapCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_viewModel != null && MapCanvas != null)
            {
                Point clickPosition = e.GetPosition(MapCanvas);
                _viewModel.OnMapClick(clickPosition.X, clickPosition.Y);
            }
        }
    }
}