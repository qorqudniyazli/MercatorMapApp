#nullable disable

using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MercatorMapApp.Services
{
    /// <summary>
    /// Xəritə tile-larını idarə edir
    /// </summary>
    public class MapTileService
    {
        private const string OSM_TILE_URL = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";

        /// <summary>
        /// Latitude/Longitude-dan tile koordinatını tap
        /// </summary>
        public static (int x, int y) LatLngToTile(double lat, double lng, int zoom)
        {
            int n = (int)Math.Pow(2, zoom);
            int tileX = (int)Math.Floor((lng + 180.0) / 360.0 * n);

            double latRad = lat * Math.PI / 180.0;
            int tileY = (int)Math.Floor((1.0 - Math.Log(Math.Tan(latRad) + 1.0 / Math.Cos(latRad)) / Math.PI) / 2.0 * n);

            return (tileX, tileY);
        }

        /// <summary>
        /// Tile URL-ini qur
        /// </summary>
        public static string GetTileUrl(int zoom, int tileX, int tileY)
        {
            return OSM_TILE_URL.Replace("{z}", zoom.ToString())
                              .Replace("{x}", tileX.ToString())
                              .Replace("{y}", tileY.ToString());
        }

        /// <summary>
        /// Canvas üçün tile grid yaradır (3x3 tile)
        /// </summary>
        public static Canvas CreateTileGrid(double centerLat, double centerLng, int zoom, double canvasWidth, double canvasHeight)
        {
            Canvas tileCanvas = new Canvas();
            tileCanvas.Width = canvasWidth;
            tileCanvas.Height = canvasHeight;

            // Mərkəz tile
            var (centerTileX, centerTileY) = LatLngToTile(centerLat, centerLng, zoom);

            int tileSize = 256;
            int tilesX = (int)Math.Ceiling(canvasWidth / tileSize) + 2;
            int tilesY = (int)Math.Ceiling(canvasHeight / tileSize) + 2;

            int startTileX = centerTileX - tilesX / 2;
            int startTileY = centerTileY - tilesY / 2;

            // Tile-ları yüklə
            for (int ty = 0; ty < tilesY; ty++)
            {
                for (int tx = 0; tx < tilesX; tx++)
                {
                    int tileX = startTileX + tx;
                    int tileY = startTileY + ty;

                    // Tile boundları yoxla
                    int maxTile = (int)Math.Pow(2, zoom) - 1;
                    if (tileX < 0 || tileX > maxTile || tileY < 0 || tileY > maxTile)
                        continue;

                    try
                    {
                        Image tileImage = new Image();
                        tileImage.Width = tileSize;
                        tileImage.Height = tileSize;

                        BitmapImage bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(GetTileUrl(zoom, tileX, tileY), UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();

                        tileImage.Source = bitmap;

                        // Pozisiya
                        Canvas.SetLeft(tileImage, tx * tileSize);
                        Canvas.SetTop(tileImage, ty * tileSize);

                        tileCanvas.Children.Add(tileImage);
                    }
                    catch
                    {
                        // Tile yüklənməsə, boş burax
                    }
                }
            }

            return tileCanvas;
        }
    }
}