#nullable disable

namespace MercatorMapApp.Models
{
    /// <summary>
    /// GPS koordinatlarını saxlayan model
    /// </summary>
    public class GpsCoordinate
    {
        /// <summary>
        /// Enlik (Latitude) - Şimal/Cənub
        /// </summary>
        public double Latitude { get; set; }

        /// <summary>
        /// Uzunluq (Longitude) - Şərq/Qərb
        /// </summary>
        public double Longitude { get; set; }

        /// <summary>
        /// Konstruktor - boş
        /// </summary>
        public GpsCoordinate()
        {
            Latitude = 0;
            Longitude = 0;
        }

        /// <summary>
        /// Konstruktor - parametrlərlə
        /// </summary>
        public GpsCoordinate(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
        }

        /// <summary>
        /// Koordinatı string formatında qaytarır (nöqtə ilə)
        /// </summary>
        public override string ToString()
        {
            return $"{Latitude.ToString("F6", System.Globalization.CultureInfo.InvariantCulture)}, " +
                   $"{Longitude.ToString("F6", System.Globalization.CultureInfo.InvariantCulture)}";
        }

        /// <summary>
        /// Google Maps linki yaradır (düzgün format)
        /// </summary>
        public string ToGoogleMapsUrl()
        {
            // InvariantCulture - həmişə nöqtə (.) istifadə edir, vergül yox
            string lat = Latitude.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
            string lng = Longitude.ToString("F6", System.Globalization.CultureInfo.InvariantCulture);

            return $"https://www.google.com/maps?q={lat},{lng}";
        }

        /// <summary>
        /// Display üçün formatlı text
        /// </summary>
        public string ToDisplayString()
        {
            return $"Lat: {Latitude:F6}°, Lng: {Longitude:F6}°";
        }
    }
}