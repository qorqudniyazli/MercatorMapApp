#nullable disable

using System;
using MercatorMapApp.Models;

namespace MercatorMapApp.Services
{
    /// <summary>
    /// Universal Mercator Proyeksiyası
    /// Dünyanın istənilən yeri üçün işləyir
    /// </summary>
    public class MercatorProjection
    {
        private const double EARTH_RADIUS = 6378137.0; // metr
        private const double TILE_SIZE = 256.0; // piksel

        public double MapWidth { get; set; }
        public double MapHeight { get; set; }
        public int ZoomLevel { get; set; }

        /// <summary>
        /// Xəritənin mərkəz koordinatı (istənilən yer)
        /// </summary>
        public GpsCoordinate CenterCoordinate { get; set; }

        public MercatorProjection(double mapWidth, double mapHeight, int zoomLevel)
        {
            MapWidth = mapWidth;
            MapHeight = mapHeight;
            ZoomLevel = zoomLevel;
            // Default mərkəz (istifadəçi dəyişdirə bilər)
            CenterCoordinate = new GpsCoordinate(40.4093, 49.8671);
        }

        /// <summary>
        /// UNIVERSAL: Piksel → GPS
        /// İstənilən xəritə mərkəzi üçün işləyir
        /// </summary>
        public GpsCoordinate PixelToGps(double pixelX, double pixelY)
        {
            // World koordinatlarına çevir (Mercator proyeksiyası)
            double scale = Math.Pow(2, ZoomLevel);

            // Mərkəz koordinatının world koordinatı
            double centerWorldX = LongitudeToWorldX(CenterCoordinate.Longitude);
            double centerWorldY = LatitudeToWorldY(CenterCoordinate.Latitude);

            // Canvas mərkəzindən piksel offset
            double pixelOffsetX = pixelX - (MapWidth / 2.0);
            double pixelOffsetY = pixelY - (MapHeight / 2.0);

            // Piksel → world koordinat
            double worldOffsetX = pixelOffsetX / (TILE_SIZE * scale);
            double worldOffsetY = pixelOffsetY / (TILE_SIZE * scale);

            // Klik nöqtəsinin world koordinatı
            double worldX = centerWorldX + worldOffsetX;
            double worldY = centerWorldY + worldOffsetY;

            // World → GPS
            double longitude = WorldXToLongitude(worldX);
            double latitude = WorldYToLatitude(worldY);

            return new GpsCoordinate(latitude, longitude);
        }

        /// <summary>
        /// GPS → Piksel (marker-ləri göstərmək üçün)
        /// </summary>
        public (double X, double Y) GpsToPixel(GpsCoordinate gps)
        {
            return GpsToPixel(gps.Latitude, gps.Longitude);
        }

        public (double X, double Y) GpsToPixel(double latitude, double longitude)
        {
            double scale = Math.Pow(2, ZoomLevel);

            // GPS → World koordinat
            double worldX = LongitudeToWorldX(longitude);
            double worldY = LatitudeToWorldY(latitude);

            // Mərkəz koordinatının world koordinatı
            double centerWorldX = LongitudeToWorldX(CenterCoordinate.Longitude);
            double centerWorldY = LatitudeToWorldY(CenterCoordinate.Latitude);

            // World offset
            double worldOffsetX = worldX - centerWorldX;
            double worldOffsetY = worldY - centerWorldY;

            // World → Piksel
            double pixelOffsetX = worldOffsetX * TILE_SIZE * scale;
            double pixelOffsetY = worldOffsetY * TILE_SIZE * scale;

            // Canvas koordinatları
            double pixelX = (MapWidth / 2.0) + pixelOffsetX;
            double pixelY = (MapHeight / 2.0) + pixelOffsetY;

            return (pixelX, pixelY);
        }

        // ════════════════════════════════════════════════════════════
        // MERCATOR PROYEKSIYASI - ƏSAS DÜSTURLAR
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// Longitude → World X (0-1 arası normalize)
        /// </summary>
        private double LongitudeToWorldX(double longitude)
        {
            return (longitude + 180.0) / 360.0;
        }

        /// <summary>
        /// World X → Longitude
        /// </summary>
        private double WorldXToLongitude(double worldX)
        {
            return worldX * 360.0 - 180.0;
        }

        /// <summary>
        /// Latitude → World Y (0-1 arası normalize, Mercator proyeksiyası)
        /// </summary>
        private double LatitudeToWorldY(double latitude)
        {
            // Mercator limiti: ±85.05112878°
            latitude = Math.Max(-85.05112878, Math.Min(85.05112878, latitude));

            double latRad = latitude * Math.PI / 180.0;
            double y = Math.Log(Math.Tan(Math.PI / 4.0 + latRad / 2.0));

            return 0.5 - y / (2.0 * Math.PI);
        }

        /// <summary>
        /// World Y → Latitude (Ters Mercator)
        /// </summary>
        private double WorldYToLatitude(double worldY)
        {
            double y = (0.5 - worldY) * 2.0 * Math.PI;
            double latRad = 2.0 * Math.Atan(Math.Exp(y)) - Math.PI / 2.0;

            return latRad * 180.0 / Math.PI;
        }

        // ════════════════════════════════════════════════════════════
        // KÖMƏKÇI METODLAR
        // ════════════════════════════════════════════════════════════

        /// <summary>
        /// İki GPS nöqtəsi arasındakı məsafə (Haversine)
        /// </summary>
        public double CalculateDistance(GpsCoordinate point1, GpsCoordinate point2)
        {
            double lat1Rad = point1.Latitude * Math.PI / 180.0;
            double lat2Rad = point2.Latitude * Math.PI / 180.0;
            double deltaLat = (point2.Latitude - point1.Latitude) * Math.PI / 180.0;
            double deltaLon = (point2.Longitude - point1.Longitude) * Math.PI / 180.0;

            double a = Math.Sin(deltaLat / 2.0) * Math.Sin(deltaLat / 2.0) +
                       Math.Cos(lat1Rad) * Math.Cos(lat2Rad) *
                       Math.Sin(deltaLon / 2.0) * Math.Sin(deltaLon / 2.0);

            double c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));

            return EARTH_RADIUS * c; // metr
        }

        /// <summary>
        /// Metr/piksel nisbəti (zoom səviyyəsinə görə)
        /// </summary>
        public double GetMetersPerPixel()
        {
            double latRad = CenterCoordinate.Latitude * Math.PI / 180.0;
            return 156543.03392 * Math.Cos(latRad) / Math.Pow(2, ZoomLevel);
        }

        /// <summary>
        /// Xəritə mərkəzini dəyişdir (istənilən yer)
        /// </summary>
        public void SetCenter(double latitude, double longitude)
        {
            CenterCoordinate = new GpsCoordinate(latitude, longitude);
        }

        public void ZoomIn()
        {
            if (ZoomLevel < 20)
                ZoomLevel++;
        }

        public void ZoomOut()
        {
            if (ZoomLevel > 1)
                ZoomLevel--;
        }
    }
}