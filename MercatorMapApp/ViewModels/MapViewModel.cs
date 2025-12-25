#nullable disable

using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using MercatorMapApp.Models;
using MercatorMapApp.Services;

namespace MercatorMapApp.ViewModels
{
    public class MapViewModel : INotifyPropertyChanged
    {
        // Xidmətlər
        private MercatorProjection _projection;

        // Private field-lər
        private GpsCoordinate _selectedCoordinate;
        private string _statusText;
        private int _zoomLevel;
        private double _pixelX;
        private double _pixelY;

        /// <summary>
        /// Seçilmiş GPS koordinatı
        /// </summary>
        public GpsCoordinate SelectedCoordinate
        {
            get => _selectedCoordinate;
            set
            {
                _selectedCoordinate = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedCoordinateText));
                OnPropertyChanged(nameof(CoordinateDetailsText));
            }
        }

        /// <summary>
        /// Piksel X koordinatı
        /// </summary>
        public double PixelX
        {
            get => _pixelX;
            set
            {
                _pixelX = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CoordinateDetailsText));
            }
        }

        /// <summary>
        /// Piksel Y koordinatı
        /// </summary>
        public double PixelY
        {
            get => _pixelY;
            set
            {
                _pixelY = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CoordinateDetailsText));
            }
        }

        /// <summary>
        /// Yüksəklik (Z koordinatı) - default 0
        /// </summary>
        public double Elevation { get; set; } = 0;

        /// <summary>
        /// Seçilmiş koordinatın sadə text formatı
        /// </summary>
        public string SelectedCoordinateText
        {
            get
            {
                if (SelectedCoordinate == null)
                    return "Xəritədə bir nöqtə seçin...";

                return $"Lat: {SelectedCoordinate.Latitude:F6}, Lng: {SelectedCoordinate.Longitude:F6}";
            }
        }

        /// <summary>
        /// Tam koordinat məlumatı (X, Y, Z + GPS)
        /// </summary>
        public string CoordinateDetailsText
        {
            get
            {
                if (SelectedCoordinate == null)
                    return "X: -, Y: -, Z: 0m | Koordinat seçilməyib";

                return $"X: {PixelX:F2}px, Y: {PixelY:F2}px, Z: {Elevation:F2}m | " +
                       $"GPS: {SelectedCoordinate.Latitude:F6}°N, {SelectedCoordinate.Longitude:F6}°E";
            }
        }

        /// <summary>
        /// Status mesajı
        /// </summary>
        public string StatusText
        {
            get => _statusText;
            set
            {
                _statusText = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Zoom səviyyəsi (1-20)
        /// </summary>
        public int ZoomLevel
        {
            get => _zoomLevel;
            set
            {
                _zoomLevel = value;
                if (_projection != null)
                    _projection.ZoomLevel = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ZoomLevelText));
            }
        }

        /// <summary>
        /// Zoom səviyyəsi text formatı
        /// </summary>
        public string ZoomLevelText => $"Zoom: {ZoomLevel}";

        /// <summary>
        /// Bütün seçilmiş nöqtələrin siyahısı
        /// </summary>
        public ObservableCollection<GpsCoordinate> MarkerList { get; set; }

        /// <summary>
        /// Xəritənin eni (piksel)
        /// </summary>
        public double MapWidth { get; set; } = 800;

        /// <summary>
        /// Xəritənin hündürlüyü (piksel)
        /// </summary>
        public double MapHeight { get; set; } = 600;

        // Commands
        public ICommand ZoomInCommand { get; }
        public ICommand ZoomOutCommand { get; }
        public ICommand CopyCoordinateCommand { get; }
        public ICommand ClearMarkersCommand { get; }
        public ICommand OpenInGoogleMapsCommand { get; }

        /// <summary>
        /// Konstruktor
        /// </summary>
        public MapViewModel()
        {
            // İlkin dəyərlər
            ZoomLevel = 12; // Orta zoom (şəhər səviyyəsi)
            StatusText = "Hazırdır. Xəritədə klik edin.";
            MarkerList = new ObservableCollection<GpsCoordinate>();
            Elevation = 0;

            // Projeksiyanı başlat (Bakı mərkəzi)
            _projection = new MercatorProjection(MapWidth, MapHeight, ZoomLevel);
            _projection.CenterCoordinate = new GpsCoordinate(40.4093, 49.8671); // Bakı

            // Command-ları qur
            ZoomInCommand = new RelayCommand(ZoomIn);
            ZoomOutCommand = new RelayCommand(ZoomOut);
            CopyCoordinateCommand = new RelayCommand(CopyCoordinate, CanCopyCoordinate);
            ClearMarkersCommand = new RelayCommand(ClearMarkers);
            OpenInGoogleMapsCommand = new RelayCommand(OpenInGoogleMaps, CanCopyCoordinate);
        }

        /// <summary>
        /// Xəritədə klik edildikdə - piksel koordinatını GPS-ə çevir
        /// ƏN ÖNƏMLİ METOD!
        /// </summary>
        public void OnMapClick(double pixelX, double pixelY)
        {
            try
            {
                // 1. Piksel koordinatlarını saxla
                PixelX = pixelX;
                PixelY = pixelY;

                // 2. Pikseli GPS-ə çevir
                var gpsCoord = _projection.PixelToGps(pixelX, pixelY);

                // 3. Koordinatları yoxla (düzgünlük)
                if (gpsCoord.Latitude < -90 || gpsCoord.Latitude > 90 ||
                    gpsCoord.Longitude < -180 || gpsCoord.Longitude > 180)
                {
                    StatusText = $"❌ Səhv koordinat: Lat={gpsCoord.Latitude:F2}, Lng={gpsCoord.Longitude:F2}";
                    return;
                }

                // 4. Seçilmiş koordinatı saxla
                SelectedCoordinate = gpsCoord;

                // 5. Siyahıya əlavə et
                MarkerList.Add(gpsCoord);

                // 6. Status yenilə
                StatusText = $"✓ Koordinat: X={pixelX:F0}px, Y={pixelY:F0}px → " +
                            $"GPS: {gpsCoord.Latitude:F6}°, {gpsCoord.Longitude:F6}°";

                // 7. Debug məlumat (console-da görünəcək)
                System.Diagnostics.Debug.WriteLine($"════════════════════════════");
                System.Diagnostics.Debug.WriteLine($"Piksel: X={pixelX:F2}, Y={pixelY:F2}");
                System.Diagnostics.Debug.WriteLine($"GPS: Lat={gpsCoord.Latitude:F6}, Lng={gpsCoord.Longitude:F6}");
                System.Diagnostics.Debug.WriteLine($"Z: {Elevation}m");
                System.Diagnostics.Debug.WriteLine($"════════════════════════════");
            }
            catch (Exception ex)
            {
                StatusText = $"❌ Xəta: {ex.Message}";
                System.Diagnostics.Debug.WriteLine($"XƏTA: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// Zoom In - yaxınlaşdır
        /// </summary>
        private void ZoomIn()
        {
            if (ZoomLevel < 20)
            {
                ZoomLevel++;
                StatusText = $"🔍 Zoom artırıldı: {ZoomLevel}";

                // Xəritəni yenilə (event göndər)
                OnPropertyChanged(nameof(ZoomLevel));
            }
        }

        /// <summary>
        /// Zoom Out - uzaqlaşdır
        /// </summary>
        private void ZoomOut()
        {
            if (ZoomLevel > 1)
            {
                ZoomLevel--;
                StatusText = $"🔍 Zoom azaldıldı: {ZoomLevel}";

                // Xəritəni yenilə
                OnPropertyChanged(nameof(ZoomLevel));
            }
        }


        /// <summary>
        /// Koordinatı clipboard-a kopyala
        /// </summary>
        private void CopyCoordinate()
        {
            if (SelectedCoordinate != null)
            {
                string copyText = $"Piksel: X={PixelX:F2}, Y={PixelY:F2}, Z={Elevation}m\n" +
                                 $"GPS: {SelectedCoordinate.Latitude:F6}, {SelectedCoordinate.Longitude:F6}";

                Clipboard.SetText(copyText);
                StatusText = $"✓ Koordinatlar kopyalandı!";
            }
        }

        /// <summary>
        /// Koordinat seçilibmi?
        /// </summary>
        private bool CanCopyCoordinate()
        {
            return SelectedCoordinate != null;
        }

        /// <summary>
        /// Bütün marker-ləri təmizlə
        /// </summary>
        private void ClearMarkers()
        {
            MarkerList.Clear();
            SelectedCoordinate = null;
            PixelX = 0;
            PixelY = 0;
            Elevation = 0;
            StatusText = "🗑️ Bütün nöqtələr təmizləndi.";
        }

        /// <summary>
        /// Google Maps-də aç
        /// </summary>
        private void OpenInGoogleMaps()
        {
            if (SelectedCoordinate != null)
            {
                try
                {
                    var url = SelectedCoordinate.ToGoogleMapsUrl();
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
                    StatusText = $"🌍 Google Maps-də açıldı: {SelectedCoordinate}";
                }
                catch (Exception ex)
                {
                    StatusText = $"❌ Google Maps açıla bilmədi: {ex.Message}";
                }
            }
        }


        /// <summary>
        /// Populyar yerlər üçün sürətli keçid
        /// </summary>
        public void GoToLocation(string city)
        {
            switch (city.ToLower())
            {
                case "baku":
                case "bakı":
                    SetMapCenter(40.4093, 49.8671, "Bakı");
                    break;
                case "london":
                    SetMapCenter(51.5074, -0.1278, "London");
                    break;
                case "paris":
                    SetMapCenter(48.8566, 2.3522, "Paris");
                    break;
                case "tokyo":
                    SetMapCenter(35.6762, 139.6503, "Tokyo");
                    break;
                case "new york":
                    SetMapCenter(40.7128, -74.0060, "New York");
                    break;
                case "istanbul":
                    SetMapCenter(41.0082, 28.9784, "İstanbul");
                    break;
                case "moscow":
                case "moskva":
                    SetMapCenter(55.7558, 37.6173, "Moskva");
                    break;
                default:
                    StatusText = $"❌ '{city}' tapılmadı";
                    break;
            }
        }


        /// <summary>
        /// Xəritə mərkəzini istənilən yerə dəyişdir
        /// Məsələn: London, Tokyo, New York
        /// </summary>
        public void SetMapCenter(double latitude, double longitude, string locationName = "")
        {
            if (_projection != null)
            {
                _projection.SetCenter(latitude, longitude);
                StatusText = string.IsNullOrEmpty(locationName)
                    ? $"📍 Mərkəz: {latitude:F4}°, {longitude:F4}°"
                    : $"📍 Mərkəz: {locationName} ({latitude:F4}°, {longitude:F4}°)";
            }
        }


        /// <summary>
        /// Map ölçülərini yenilə
        /// </summary>
        public void UpdateMapSize(double width, double height)
        {
            MapWidth = width;
            MapHeight = height;

            if (_projection != null)
            {
                _projection.MapWidth = width;
                _projection.MapHeight = height;
            }
        }

        // INotifyPropertyChanged implementasiyası
        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// RelayCommand - WPF Command helper
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool> _canExecute;

        public RelayCommand(Action execute, Func<bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler CanExecuteChanged
        {
            add { CommandManager.RequerySuggested += value; }
            remove { CommandManager.RequerySuggested -= value; }
        }

        public bool CanExecute(object parameter)
        {
            return _canExecute == null || _canExecute();
        }

        public void Execute(object parameter)
        {
            _execute();
        }
    }
}