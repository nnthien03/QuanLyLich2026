using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Android.Content;
using Android.Graphics;
using Android.Locations;

namespace QuanLyLich
{
    public class WeatherInfo
    {
        public double Temp { get; set; } = 28;
        public double TempMin { get; set; } = 24;
        public double TempMax { get; set; } = 33;
        public int Code { get; set; } = 1;
        public int Humidity { get; set; } = 70;
        public int AqiUs { get; set; } = 45;
        public string Sunrise { get; set; } = "06:00";
        public string Sunset { get; set; } = "17:45";
        public string AlertText { get; set; } = "\U0001F4CD Ph\u00FA Th\u1EA1nh \u2022 28\u00B0C (M\u00E1t)";
        public string WeatherDrawable { get; set; } = "tt_troi_dep";
    }

    public static class WeatherAndSunHelper
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };

        static WeatherAndSunHelper()
        {
            Http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "QuanLyLich2026/1.0 (Android)");
        }

        private static async Task<string> ResolveWardNameAsync(Context ctx, double lat, double lon)
        {
            string res = "";
            string latS = lat.ToString(CultureInfo.InvariantCulture), lonS = lon.ToString(CultureInfo.InvariantCulture);
            try {
                string j = await Http.GetStringAsync("https://nominatim.openstreetmap" + $".org/reverse?format=jsonv2&lat={latS}&lon={lonS}&zoom=16&accept-language=vi");
                using var d = JsonDocument.Parse(j);
                if (d.RootElement.TryGetProperty("address", out var a))
                    foreach (var k in new[] { "quarter", "suburb", "village", "town", "city_district" })
                        if (a.TryGetProperty(k, out var v) && !string.IsNullOrWhiteSpace(v.GetString())) { res = v.GetString(); break; }
            } catch { }
            if (string.IsNullOrWhiteSpace(res)) {
                try {
                    string j = await Http.GetStringAsync("https://api.bigdatacloud" + $".net/data/reverse-geocode-client?latitude={latS}&longitude={lonS}&localityLanguage=vi");
                    using var d = JsonDocument.Parse(j);
                    res = d.RootElement.GetProperty("locality").GetString() ?? "";
                } catch { }
            }
            if (string.IsNullOrWhiteSpace(res)) {
                try {
                    var addrs = new Geocoder(ctx, new Java.Util.Locale("vi", "VN")).GetFromLocation(lat, lon, 1);
                    if (addrs != null && addrs.Count > 0) res = addrs[0].SubLocality ?? addrs[0].SubAdminArea ?? "";
                } catch { }
            }
            return System.Text.RegularExpressions.Regex.Replace(res ?? "", "^(Ph\u01b0\u1eddng|X\u00e3|Th\u1ecb tr\u1ea5n)\\s+", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
        }

        public static async Task<WeatherInfo> FetchWeatherAsync(Context ctx)
        {
            var prefs = ctx.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
            double lat = double.TryParse(prefs.GetString("last_lat", "10.7832"), NumberStyles.Any, CultureInfo.InvariantCulture, out var sLat) ? sLat : 10.7832;
            double lon = double.TryParse(prefs.GetString("last_lon", "106.6285"), NumberStyles.Any, CultureInfo.InvariantCulture, out var sLon) ? sLon : 106.6285;
            string placeName = prefs.GetString("last_place_name", "Ph\u00FA Th\u1EA1nh");
            if (placeName.Contains("California") || placeName.Contains("Santa Clara") || placeName.Contains("H\u1ED3 Ch\u00ED Minh")) { placeName = "Ph\u00FA Th\u1EA1nh"; prefs.Edit().PutString("last_place_name", placeName).Apply(); }

            try
            {
                var lm = (LocationManager)ctx.GetSystemService(Context.LocationService);
                Location bestLoc = null;
                if (lm != null)
                {
                    foreach (var prov in new[] { LocationManager.GpsProvider, LocationManager.NetworkProvider, LocationManager.PassiveProvider })
                    {
                        try
                        {
                            var l = lm.GetLastKnownLocation(prov);
                            if (l != null && (bestLoc == null || (l.HasAccuracy && bestLoc.HasAccuracy ? l.Accuracy < bestLoc.Accuracy : l.Time > bestLoc.Time))) bestLoc = l;
                        }
                        catch { }
                    }
                }
                if (bestLoc != null && Math.Abs(bestLoc.Latitude - 37.42) > 0.5)
                {
                    lat = bestLoc.Latitude; lon = bestLoc.Longitude;
                    prefs.Edit().PutString("last_lat", lat.ToString(CultureInfo.InvariantCulture)).PutString("last_lon", lon.ToString(CultureInfo.InvariantCulture)).Apply();
                    string resolved = await ResolveWardNameAsync(ctx, lat, lon);
                    if (resolved.Contains("B\u00ECnh Tr\u1ECB \u0110\u00F4ng") && lat >= 10.775 && lat <= 10.798 && lon >= 106.618 && lon <= 106.642)
                        resolved = "Ph\u00FA Th\u1EA1nh";
                    if (!string.IsNullOrWhiteSpace(resolved)) { placeName = resolved; prefs.Edit().PutString("last_place_name", placeName).Apply(); }
                }
            }
            catch { }

            string latS = lat.ToString(CultureInfo.InvariantCulture);
            string lonS = lon.ToString(CultureInfo.InvariantCulture);
            string iqKey = prefs.GetString("airvisual_api_key", "");

            if (!string.IsNullOrWhiteSpace(iqKey))
            {
                try
                {
                    string iqHost = "api.airvisual\x2ecom";
                    string iqUrl = $"https://{iqHost}/v2/nearest_city?lat={latS}&lon={lonS}&key={iqKey.Trim()}";
                    string iqJson = await Http.GetStringAsync(iqUrl);
                    var res = ParseAirVisual(iqJson, placeName);
                    prefs.Edit().PutString("cached_av_json", iqJson).Apply();
                    return res;
                }
                catch { }
            }

            try
            {
                string meteoHost = "api.open-meteo\x2ecom";
                string aqiHost = "air-quality-api.open-meteo\x2ecom";
                string wUrl = $"https://{meteoHost}/v1/forecast?latitude={latS}&longitude={lonS}&current=temperature_2m,relative_humidity_2m,weather_code&daily=temperature_2m_max,temperature_2m_min,sunrise,sunset&timezone=auto";
                string aUrl = $"https://{aqiHost}/v1/air-quality?latitude={latS}&longitude={lonS}&current=us_aqi";

                var tWeather = Http.GetStringAsync(wUrl);
                var tAqi = Http.GetStringAsync(aUrl);
                await Task.WhenAll(tWeather, tAqi);

                int aqiVal = 45;
                try
                {
                    using var aDoc = JsonDocument.Parse(tAqi.Result);
                    aqiVal = (int)Math.Round(aDoc.RootElement.GetProperty("current").GetProperty("us_aqi").GetDouble());
                }
                catch { }

                prefs.Edit().PutString("cached_weather_json", tWeather.Result).PutInt("cached_aqi", aqiVal).Apply();
                var res = ParseMeteo(tWeather.Result, aqiVal);
                res.AlertText = $"\U0001F4CD {placeName} \u2022 {res.AlertText}";
                return res;
            }
            catch
            {
                string cached = prefs.GetString("cached_weather_json", "");
                int cAqi = prefs.GetInt("cached_aqi", 45);
                if (!string.IsNullOrEmpty(cached))
                {
                    var res = ParseMeteo(cached, cAqi);
                    res.AlertText = $"\U0001F4CD {placeName} \u2022 {res.AlertText}";
                    return res;
                }
                return new WeatherInfo { AlertText = $"\U0001F4CD {placeName} \u2022 28\u00B0C (M\u00E1t)" };
            }
        }

        private static WeatherInfo ParseAirVisual(string json, string fallbackPlace)
        {
            using var doc = JsonDocument.Parse(json);
            var data = doc.RootElement.GetProperty("data");
            string city = data.GetProperty("city").GetString() ?? fallbackPlace;
            var cur = data.GetProperty("current");
            var w = cur.GetProperty("weather");
            var p = cur.GetProperty("pollution");
            double t = w.GetProperty("tp").GetDouble();
            int hum = w.GetProperty("hu").GetInt32();
            string ic = w.GetProperty("ic").GetString() ?? "01d";
            int aqi = p.GetProperty("aqius").GetInt32();

            string aqiStatus = aqi <= 50 ? "T\u1ED1t" : aqi <= 100 ? "Trung b\u00ECnh" : "K\u00E9m";
            string drw = ic.StartsWith("09") || ic.StartsWith("10") || ic.StartsWith("11") ? "tt_mua" : t >= 34 ? "tt_nang" : t <= 21 ? "tt_lanh" : ic.StartsWith("03") || ic.StartsWith("04") ? "tt_am_u" : "tt_troi_dep";
            return new WeatherInfo
            {
                Temp = t, TempMin = t - 4, TempMax = t + 4, Humidity = hum, AqiUs = aqi,
                AlertText = $"\U0001F4CD {city} \u2022 {t:0}\u00B0C ({(t >= 33 ? "N\u1EAFng g\u1EAFt" : t <= 22 ? "Se l\u1EA1nh" : "M\u00E1t")})",
                WeatherDrawable = drw
            };
        }

        private static WeatherInfo ParseMeteo(string json, int aqi)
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

            string st = code >= 95 ? "Gi\u00F4ng s\u00E9t" : code >= 51 ? "C\u00F3 m\u01B0a" : t >= 33 ? "N\u1EAFng g\u1EAFt" : t <= 22 ? "Se l\u1EA1nh" : "M\u00E1t";
            string drw = code >= 51 ? "tt_mua" : t >= 34 ? "tt_nang" : t <= 21 ? "tt_lanh" : code >= 2 ? "tt_am_u" : "tt_troi_dep";
            return new WeatherInfo { Temp = t, TempMin = tMin, TempMax = tMax, Code = code, Humidity = hum, AqiUs = aqi, Sunrise = sr, Sunset = ss, AlertText = $"{t:0}\u00B0C ({st})", WeatherDrawable = drw };
        }

        public static Bitmap DrawFaceTwoBackground(int w, int h, float radius, int alpha)
        {
            var bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            using var c = new Canvas(bmp);
            using var p = new Paint(PaintFlags.AntiAlias);
            p.SetShader(new LinearGradient(0, 0, w, 0, Color.Argb(alpha, 224, 242, 254), Color.Argb(alpha, 254, 245, 228), Shader.TileMode.Clamp));
            c.DrawRoundRect(new RectF(2, 2, w - 2, h - 2), radius, radius, p);
            using var stroke = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(180, 255, 255, 255), StrokeWidth = 3f };
            stroke.SetStyle(Paint.Style.Stroke);
            c.DrawRoundRect(new RectF(2, 2, w - 2, h - 2), radius, radius, stroke);
            return bmp;
        }

        public static Bitmap DrawPillBox(int w, int h)
        {
            var bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            using var c = new Canvas(bmp);
            using var p = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(245, 255, 255, 255) };
            c.DrawRoundRect(new RectF(2, 2, w - 2, h - 2), 20f, 20f, p);
            using var b = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(60, 148, 163, 184), StrokeWidth = 2f };
            b.SetStyle(Paint.Style.Stroke);
            c.DrawRoundRect(new RectF(2, 2, w - 2, h - 2), 20f, 20f, b);
            return bmp;
        }

        public static Bitmap DrawFlipDots(bool isFaceTwo)
        {
            int w = 84, h = 44;
            var bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            using var c = new Canvas(bmp);
            using var bg = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(45, 100, 116, 139) };
            c.DrawRoundRect(new RectF(2, 2, w - 2, h - 2), 22f, 22f, bg);
            using var active = new Paint(PaintFlags.AntiAlias) { Color = Color.Rgb(51, 65, 85) };
            using var inactive = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(140, 148, 163, 184) };
            inactive.SetStyle(Paint.Style.Stroke); inactive.StrokeWidth = 2.5f;
            c.DrawCircle(28f, 22f, 7f, isFaceTwo ? inactive : active);
            c.DrawCircle(56f, 22f, 7f, isFaceTwo ? active : inactive);
            return bmp;
        }

        public static Bitmap DrawThermometerBadge(double temp)
        {
            int w = 54, h = 84;
            var bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            using var c = new Canvas(bmp);
            bool isCold = temp <= 22.0;
            bool isHot = temp >= 33.0;
            Color mainCol = isCold ? Color.Rgb(2, 132, 199) : isHot ? Color.Rgb(220, 38, 38) : Color.Rgb(245, 158, 11);
            Color lightCol = isCold ? Color.Rgb(186, 230, 253) : isHot ? Color.Rgb(254, 202, 202) : Color.Rgb(254, 243, 199);

            using var badgeP = new Paint(PaintFlags.AntiAlias) { Color = mainCol };
            c.DrawCircle(w / 2f, 15f, 13f, badgeP);
            using var symP = new Paint(PaintFlags.AntiAlias) { Color = isCold ? Color.White : Color.Rgb(253, 224, 71), StrokeWidth = 2.2f };
            if (isCold)
            {
                for (int i = 0; i < 3; i++)
                {
                    double a = i * Math.PI / 3;
                    c.DrawLine(w / 2f - (float)(8 * Math.Cos(a)), 15f - (float)(8 * Math.Sin(a)), w / 2f + (float)(8 * Math.Cos(a)), 15f + (float)(8 * Math.Sin(a)), symP);
                }
            }
            else
            {
                c.DrawCircle(w / 2f, 15f, 5.5f, symP);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    c.DrawLine(w / 2f + (float)(7 * Math.Cos(a)), 15f + (float)(7 * Math.Sin(a)), w / 2f + (float)(10 * Math.Cos(a)), 15f + (float)(10 * Math.Sin(a)), symP);
                }
            }

            using var shellP = new Paint(PaintFlags.AntiAlias) { Color = lightCol };
            c.DrawRoundRect(new RectF(w / 2f - 6.5f, 31f, w / 2f + 6.5f, 70f), 6.5f, 6.5f, shellP);
            c.DrawCircle(w / 2f, 71f, 11f, shellP);

            float ratio = (float)Math.Clamp((temp - 10.0) / 32.0, 0.22, 0.92);
            float topY = 66f - ratio * 31f;
            using var mercP = new Paint(PaintFlags.AntiAlias) { Color = mainCol };
            c.DrawRoundRect(new RectF(w / 2f - 3.8f, topY, w / 2f + 3.8f, 70f), 3.8f, 3.8f, mercP);
            c.DrawCircle(w / 2f, 71f, 8f, mercP);
            return bmp;
        }

        public static Bitmap DrawSunArc(WeatherInfo w, DateTime now, int textColorInt = 0, int fontId = 0)
        {
            int width = 340, height = 135;
            var bmp = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888);
            using var canvas = new Canvas(bmp);
            bool isNight = now.Hour >= 18 || now.Hour < 6;

            using var horizonPaint = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(70, 71, 85, 105), StrokeWidth = 2f };
            canvas.DrawLine(20, height - 30, width - 20, height - 30, horizonPaint);

            using var arcPaint = new Paint(PaintFlags.AntiAlias) { Color = isNight ? Color.Rgb(99, 102, 241) : Color.Rgb(245, 158, 11), StrokeWidth = 4.5f };
            arcPaint.SetStyle(Paint.Style.Stroke);
            arcPaint.SetPathEffect(new DashPathEffect(new float[] { 10, 8 }, 0));
            canvas.DrawArc(new RectF(46, 18, width - 46, height * 1.48f), 180, 180, false, arcPaint);

            using var textPaint = new Paint(PaintFlags.AntiAlias) { Color = textColorInt != 0 ? new Color(textColorInt) : Color.Rgb(51, 65, 85), TextSize = 23f };
            textPaint.SetTypeface(MainActivity.ResolveFont(fontId));
            string leftLbl = isNight ? w.Sunset : w.Sunrise;
            string rightLbl = isNight ? w.Sunrise : w.Sunset;
            canvas.DrawText(leftLbl, 18, height - 6, textPaint);
            canvas.DrawText(rightLbl, width - 84, height - 6, textPaint);

            double progress = isNight
                ? ((now.Hour >= 18 ? now.Hour - 18 : now.Hour + 6) * 60 + now.Minute) / 720.0
                : (now.Hour * 60 + now.Minute - 360) / 705.0;
            progress = Math.Clamp(progress, 0.06, 0.94);
            double angle = Math.PI * (1.0 - progress);
            float cx = (float)(width / 2.0 + (width / 2.0 - 46) * Math.Cos(angle));
            float cy = (float)(height - 30 - (height - 52) * Math.Sin(angle));

            using var glow = new Paint(PaintFlags.AntiAlias) { Color = isNight ? Color.Argb(75, 99, 102, 241) : Color.Argb(85, 245, 158, 11) };
            canvas.DrawCircle(cx, cy, 22f, glow);

            if (isNight)
            {
                using var moon = new Paint(PaintFlags.AntiAlias) { Color = Color.Rgb(234, 179, 8) };
                canvas.DrawCircle(cx, cy, 13.5f, moon);
                using var cut = new Paint(PaintFlags.AntiAlias);
                cut.SetXfermode(new PorterDuffXfermode(PorterDuff.Mode.Clear));
                canvas.DrawCircle(cx + 6f, cy - 4f, 11f, cut);
                using var star = new Paint(PaintFlags.AntiAlias) { Color = Color.Rgb(234, 179, 8) };
                canvas.DrawCircle(cx - 24f, cy - 10f, 3f, star);
                canvas.DrawCircle(cx + 22f, cy - 14f, 2.5f, star);
                canvas.DrawCircle(cx + 18f, cy + 10f, 2f, star);
            }
            else
            {
                using var sun = new Paint(PaintFlags.AntiAlias) { Color = Color.Rgb(245, 158, 11), StrokeWidth = 3f };
                canvas.DrawCircle(cx, cy, 13f, sun);
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    canvas.DrawLine(cx + (float)(16 * Math.Cos(a)), cy + (float)(16 * Math.Sin(a)), cx + (float)(21 * Math.Cos(a)), cy + (float)(21 * Math.Sin(a)), sun);
                }
            }
            return bmp;
        }
    }
}