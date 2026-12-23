using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Android.Content;
using Android.Graphics;
using Android.Locations;

namespace LichHay
{
    public class WeatherInfo
    {
        public double Temp { get; set; } = 29;
        public double TempMin { get; set; } = 24;
        public double TempMax { get; set; } = 33;
        public int Code { get; set; } = 1;
        public int Humidity { get; set; } = 68;
        public string Sunrise { get; set; } = "06:00";
        public string Sunset { get; set; } = "17:45";
        public string AlertText { get; set; } = "?? Ph? Th?nh, TP.HCM\nTr?i m?t m? ? ?? ?m 68%";
        public int WeatherCellIdx { get; set; } = 0;
    }

    public static class WeatherAndSunHelper
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };

        public static async Task<WeatherInfo> FetchWeatherAsync(Context ctx)
        {
            var prefs = ctx.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
            double lat = 10.783, lon = 106.628;
            string placeName = prefs.GetString("last_place_name", "Ph? Th?nh, TP.HCM");
            try
            {
                var lm = (LocationManager)ctx.GetSystemService(Context.LocationService);
                var loc = lm?.GetLastKnownLocation(LocationManager.NetworkProvider) ?? lm?.GetLastKnownLocation(LocationManager.PassiveProvider);
                if (loc != null)
                {
                    lat = loc.Latitude; lon = loc.Longitude;
                    var geo = new Geocoder(ctx, new Java.Util.Locale("vi", "VN"));
                    var addrs = geo.GetFromLocation(lat, lon, 1);
                    if (addrs != null && addrs.Count > 0)
                    {
                        string sub = addrs[0].SubLocality ?? addrs[0].SubAdminArea ?? "";
                        string city = addrs[0].AdminArea ?? addrs[0].Locality ?? "";
                        string resolved = string.IsNullOrEmpty(sub) ? city : $"{sub}, {city}";
                        if (!string.IsNullOrWhiteSpace(resolved)) { placeName = resolved; prefs.Edit().PutString("last_place_name", placeName).Apply(); }
                    }
                }
            }
            catch { }

            try
            {
                string url = $"https://open-meteo.com{lat.ToString(System.Globalization.CultureInfo.InvariantCulture)}&longitude={lon.ToString(System.Globalization.CultureInfo.InvariantCulture)}&current=temperature_2m,relative_humidity_2m,weather_code&daily=temperature_2m_max,temperature_2m_min,sunrise,sunset&timezone=auto";
                string json = await Http.GetStringAsync(url);
                prefs.Edit().PutString("cached_weather_json", json).Apply();
                var res = ParseWeather(json, false);
                res.AlertText = $"\U0001F4CD {placeName}\nM\u1EA5t m\u1EA1ng \u2022 D\u1EEF li\u1EC7u g\u1EA7n nh\u1EA5t";
                return res;
            }
            catch
            {
                string cached = prefs.GetString("cached_weather_json", "");
                if (!string.IsNullOrEmpty(cached)) { var res = ParseWeather(cached, true); res.AlertText = $"\U0001F4CD {placeName}\nM\u1EA5t m\u1EA1ng \u2022 D\u1EEF li\u1EC7u g\u1EA7n nh\u1EA5t"; return res; }
                return new WeatherInfo { AlertText = $"\U0001F4CD {placeName}\nM\u1EA5t m\u1EA1ng \u2022 D\u1EEF li\u1EC7u g\u1EA7n nh\u1EA5t", WeatherCellIdx = 5 };
            }
        }
        private static WeatherInfo ParseWeather(string json, bool isOffline)
        {
            using var doc = JsonDocument.Parse(json);
            var cur = doc.RootElement.GetProperty("current");
            var daily = doc.RootElement.GetProperty("daily");
            double t = cur.GetProperty("temperature_2m").GetDouble();
            int hum = cur.GetProperty("relative_humidity_2m").GetInt32();
            int code = cur.GetProperty("weather_code").GetInt32();
            double tMax = daily.GetProperty("temperature_2m_max")[0].GetDouble();
            double tMin = daily.GetProperty("temperature_2m_min")[0].GetDouble();
            string sr = daily.GetProperty("sunrise")[0].GetString() ?? "";
            string ss = daily.GetProperty("sunset")[0].GetString() ?? "";
            sr = sr.Length >= 16 ? sr.Substring(11, 5) : "06:00";
            ss = ss.Length >= 16 ? ss.Substring(11, 5) : "17:45";

            string desc = code >= 95 ? "C\u1EA3nh b\u00E1o gi\u00F4ng s\u00E9t!" : code >= 51 ? "C\u00F3 m\u01B0a, nh\u1EDB mang \u00E1o m\u01B0a!" : t >= 35 ? "N\u1EAFng n\u00F3ng gay g\u1EAFt!" : t <= 20 ? "Tr\u1EDDi se l\u1EA1nh, m\u1EB7c \u1EA5m nh\u00E9!" : $"Tr\u1EDDi d\u1EC5 ch\u1ECBu \u2022 \u0110\u1ED9 \u1EA9m {hum}%";
            int cell = code >= 95 ? 4 : code >= 51 ? 2 : code >= 2 ? 1 : 0;
            if (isOffline) cell = 5;
            return new WeatherInfo { Temp = t, TempMin = tMin, TempMax = tMax, Code = code, Humidity = hum, Sunrise = sr, Sunset = ss, AlertText = desc, WeatherCellIdx = cell };
        }

        public static Bitmap DrawSunArc(WeatherInfo w, DateTime now)
        {
            int width = 360, height = 112;
            var bmp = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888);
            using var canvas = new Canvas(bmp);
            bool isNight = now.Hour >= 18 || now.Hour < 6;

            using var horizonPaint = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(85, 255, 255, 255), StrokeWidth = 2.5f };
            canvas.DrawLine(24, height - 28, width - 24, height - 28, horizonPaint);

            using var arcPaint = new Paint(PaintFlags.AntiAlias) { Color = isNight ? Color.Argb(160, 165, 180, 252) : Color.Argb(180, 251, 191, 36), StrokeWidth = 4f };
            arcPaint.SetStyle(Paint.Style.Stroke);
            arcPaint.SetPathEffect(new DashPathEffect(new float[] { 10, 8 }, 0));
            canvas.DrawArc(new RectF(46, 20, width - 46, height * 1.55f), 180, 180, false, arcPaint);

            using var textPaint = new Paint(PaintFlags.AntiAlias) { Color = Color.White, TextSize = 18.5f };
            textPaint.SetTypeface(Typeface.DefaultBold);
            textPaint.SetShadowLayer(3f, 1f, 1f, Color.Argb(160, 0, 0, 0));
            string leftLbl = isNight ? $"\U0001F307 {w.Sunset}" : $"\U0001F305 {w.Sunrise}";
            string rightLbl = isNight ? $"\U0001F305 {w.Sunrise}" : $"\U0001F307 {w.Sunset}";
            canvas.DrawText(leftLbl, 14, height - 4, textPaint);
            canvas.DrawText(rightLbl, width - 108, height - 4, textPaint);

            double progress = isNight
                ? ((now.Hour >= 18 ? now.Hour - 18 : now.Hour + 6) * 60 + now.Minute) / 720.0
                : (now.Hour * 60 + now.Minute - 360) / 705.0;
            progress = Math.Clamp(progress, 0.05, 0.95);
            double angle = Math.PI * (1.0 - progress);
            float cx = (float)(width / 2.0 + (width / 2.0 - 46) * Math.Cos(angle));
            float cy = (float)(height - 28 - (height - 50) * Math.Sin(angle));

            using var glowPaint = new Paint(PaintFlags.AntiAlias) { Color = isNight ? Color.Argb(75, 129, 140, 248) : Color.Argb(90, 251, 191, 36) };
            canvas.DrawCircle(cx, cy, 21f, glowPaint);

            if (isNight)
            {
                using var moonPaint = new Paint(PaintFlags.AntiAlias) { Color = Color.Rgb(253, 224, 71) };
                canvas.DrawCircle(cx, cy, 13f, moonPaint);
                using var cutPaint = new Paint(PaintFlags.AntiAlias);
                cutPaint.SetXfermode(new PorterDuffXfermode(PorterDuff.Mode.Clear));
                canvas.DrawCircle(cx + 6f, cy - 4f, 10.5f, cutPaint);
                using var starPaint = new Paint(PaintFlags.AntiAlias) { Color = Color.Rgb(253, 224, 71) };
                canvas.DrawCircle(cx - 24f, cy - 10f, 3f, starPaint);
                canvas.DrawCircle(cx + 22f, cy - 14f, 2.5f, starPaint);
                canvas.DrawCircle(cx + 18f, cy + 10f, 2f, starPaint);
            }
            else
            {
                using var sunPaint = new Paint(PaintFlags.AntiAlias) { Color = Color.Rgb(251, 191, 36), StrokeWidth = 3f };
                canvas.DrawCircle(cx, cy, 13f, sunPaint);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    canvas.DrawLine(cx + (float)(16 * Math.Cos(a)), cy + (float)(16 * Math.Sin(a)), cx + (float)(21 * Math.Cos(a)), cy + (float)(21 * Math.Sin(a)), sunPaint);
                }
            }
            return bmp;
        }
    }
}