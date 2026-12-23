using System;
using System.Threading.Tasks;
using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using Android.Hardware;
using Android.OS;
using Android.Provider;
using Android.Views;
using Android.Widget;

namespace LichHay
{
    [BroadcastReceiver(Name = "com.tomk.quangianhi2026.FridayWidgetProvider", Label = "Qu?n Gia Nh? 4x2", Exported = true)]
    public class FridayWidgetProvider : AppWidgetProvider
    {
        public const string ActionTick = "com.tomk.quangianhi.ACTION_TICK";
        public const string ActionNextQuote = "com.tomk.quangianhi.ACTION_NEXT_QUOTE";
        public const string ActionFlipFace = "com.tomk.quangianhi.ACTION_FLIP_FACE";
        private static int _quoteOffset = 0;
        private static bool _showFaceTwo = false;
        private static long _lastTapTime = 0;

        public override void OnUpdate(Context context, AppWidgetManager appWidgetManager, int[] appWidgetIds)
        {
            RefreshAll(context, false);
            ScheduleExactNextMinute(context);
        }

        public override void OnReceive(Context context, Intent intent)
        {
            base.OnReceive(context, intent);
            string act = intent?.Action ?? "";
            if (act == ActionNextQuote)
            {
                long nowMs = Java.Lang.JavaSystem.CurrentTimeMillis();
                if (nowMs - _lastTapTime > 600 && !IsInPocket(context)) { _lastTapTime = nowMs; _quoteOffset++; RefreshAll(context, false); }
            }
            else if (act == ActionFlipFace)
            {
                _showFaceTwo = !_showFaceTwo;
                RefreshAll(context, _showFaceTwo);
                if (_showFaceTwo)
                {
                    Task.Run(async () => { await Task.Delay(15000); if (_showFaceTwo) { _showFaceTwo = false; RefreshAll(context, false); } });
                }
            }
            else if (act == ActionTick || act == Intent.ActionBootCompleted || act == Intent.ActionTimeChanged || act == Intent.ActionDateChanged || act == Intent.ActionPowerConnected || act == Intent.ActionPowerDisconnected)
            {
                var now = DateTime.Now;
                if (now.Hour == 0 && now.Minute == 0) { ChibiBitmapHelper.ClearCache(); _quoteOffset = 0; }
                bool fetchW = _showFaceTwo || (now.Minute == 0 && (now.Hour == 7 || now.Hour == 17)) || (now.Hour == 11 && now.Minute == 50);
                RefreshAll(context, fetchW);
                ScheduleExactNextMinute(context);
            }
        }
        public static void ScheduleExactNextMinute(Context ctx)
        {
            try
            {
                var am = (AlarmManager)ctx.GetSystemService(Context.AlarmService);
                var intent = new Intent(ctx, typeof(FridayWidgetProvider));
                intent.SetAction(ActionTick);
                var pi = PendingIntent.GetBroadcast(ctx, 100, intent, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
                long nowMs = Java.Lang.JavaSystem.CurrentTimeMillis();
                long nextMinMs = ((nowMs / 60000L) + 1L) * 60000L;
                var showPi = PendingIntent.GetActivity(ctx, 101, new Intent(ctx, typeof(MainActivity)), PendingIntentFlags.Immutable);
                am?.SetAlarmClock(new AlarmManager.AlarmClockInfo(nextMinMs, showPi), pi);
            }
            catch { }
        }

        public static void RefreshAll(Context ctx, bool forceWeather)
        {
            Task.Run(async () =>
            {
                try
                {
                    var awm = AppWidgetManager.GetInstance(ctx);
                    var ids = awm?.GetAppWidgetIds(new ComponentName(ctx, Java.Lang.Class.FromType(typeof(FridayWidgetProvider))));
                    if (ids == null || ids.Length == 0) return;

                    var now = DateTime.Now;
                    var prefs = ctx.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
                    var bm = (BatteryManager)ctx.GetSystemService(Context.BatteryService);
                    int pct = bm?.GetIntProperty((int)BatteryProperty.Capacity) ?? 80;
                    bool charging = bm?.IsCharging ?? false;

                    var st = QuanGiaData.ResolveState(ctx, now, pct, charging, prefs.GetInt("test_slot", -1), prefs.GetString("test_event", ""));
                    var lunar = LunarCalendarHelper.SolarToLunar(now);
                    string[] thu = { "Chủ Nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };

                    int bgCol = prefs.GetInt("bg_color", Color.White);
                    int alpha = prefs.GetInt("bg_alpha", 145);
                    float radius = prefs.GetFloat("bg_radius", 88f);
                    float clockSize = prefs.GetFloat("clock_size", 42f);
                    bool showSec = prefs.GetBoolean("show_seconds", true);
                    bool isNightDim = now.Hour >= 22 || now.Hour < 6;

                    WeatherInfo wInfo = null;
                    if (_showFaceTwo || forceWeather) wInfo = await WeatherAndSunHelper.FetchWeatherAsync(ctx);

                    foreach (int id in ids)
                    {
                        var views = new RemoteViews(ctx.PackageName, Resource.Layout.widget_countdown);
                        views.SetViewVisibility(Resource.Id.face_one, _showFaceTwo ? ViewStates.Gone : ViewStates.Visible);
                        views.SetViewVisibility(Resource.Id.face_two, _showFaceTwo ? ViewStates.Visible : ViewStates.Gone);

                        using var bgBmp = DrawGlassBg(800, 360, bgCol, isNightDim ? Math.Min(alpha, 120) : alpha, radius);
                        views.SetImageViewBitmap(Resource.Id.img_widget_bg, bgBmp);

                        if (!string.IsNullOrEmpty(st.ParticleType) && pct >= 15 && !_showFaceTwo)
                        {
                            using var pBmp = DrawParticles(800, 360, st.ParticleType, now.Minute);
                            views.SetImageViewBitmap(Resource.Id.img_particle_layer, pBmp);
                            views.SetViewVisibility(Resource.Id.img_particle_layer, ViewStates.Visible);
                        }
                        else views.SetViewVisibility(Resource.Id.img_particle_layer, ViewStates.Gone);

                        if (st.Image != null) views.SetImageViewBitmap(Resource.Id.img_chibi_main, st.Image);
                        views.SetTextViewTextSize(Resource.Id.txt_clock_main, (int)Android.Util.ComplexUnitType.Sp, clockSize);
                        views.SetTextColor(Resource.Id.txt_clock_main, isNightDim ? Color.Rgb(226, 232, 240) : Color.Rgb(17, 24, 39));
                        views.SetViewVisibility(Resource.Id.txt_clock_sec, showSec ? ViewStates.Visible : ViewStates.Gone);

                        if (charging)
                        {
                            int minsLeft = Math.Max(1, (100 - pct) * 45 / 100);
                            views.SetTextViewText(Resource.Id.txt_charging_status, $"⚡ 90W ? {pct}% (~{minsLeft}p đầy)");
                            views.SetViewVisibility(Resource.Id.txt_charging_status, ViewStates.Visible);
                        }
                        else views.SetViewVisibility(Resource.Id.txt_charging_status, ViewStates.Gone);

                        views.SetTextViewText(Resource.Id.txt_quote_daily, QuanGiaData.GetQuote(st.Category, now, _quoteOffset));
                        views.SetTextViewText(Resource.Id.txt_date_lunar, $"{thu[(int)now.DayOfWeek]}, {now:dd/MM} (Âm: {lunar.Day}/{lunar.Month})");

                        if (_showFaceTwo && wInfo != null)
                        {
                            using var sunBmp = WeatherAndSunHelper.DrawSunArc(wInfo, now);
                            views.SetImageViewBitmap(Resource.Id.img_sun_arc, sunBmp);
                            views.SetTextViewText(Resource.Id.txt_weather_alert, wInfo.AlertText);
                            views.SetTextViewText(Resource.Id.txt_temp_main, $"{wInfo.Temp:0}\u00B0C ({wInfo.TempMin:0}\u00B0/{wInfo.TempMax:0}\u00B0)");
                            var wChibi = ChibiBitmapHelper.GetChibi(ctx, "grid_thoi_tiet", 3, 2, wInfo.WeatherCellIdx);
                            if (wChibi != null) views.SetImageViewBitmap(Resource.Id.img_chibi_weather, wChibi);
                        }

                        var alarmPi = PendingIntent.GetActivity(ctx, 102, new Intent(AlarmClock.ActionShowAlarms), PendingIntentFlags.Immutable);
                        views.SetOnClickPendingIntent(Resource.Id.txt_clock_main, alarmPi);

                        var appPi = PendingIntent.GetActivity(ctx, 103, new Intent(ctx, typeof(MainActivity)), PendingIntentFlags.Immutable);
                        views.SetOnClickPendingIntent(Resource.Id.txt_date_lunar, appPi);

                        var qIntent = new Intent(ctx, typeof(FridayWidgetProvider)); qIntent.SetAction(ActionNextQuote);
                        views.SetOnClickPendingIntent(Resource.Id.txt_quote_daily, PendingIntent.GetBroadcast(ctx, 104, qIntent, PendingIntentFlags.Immutable));

                        var fIntent = new Intent(ctx, typeof(FridayWidgetProvider)); fIntent.SetAction(ActionFlipFace);
                        var flipPi = PendingIntent.GetBroadcast(ctx, 105, fIntent, PendingIntentFlags.Immutable);
                        views.SetOnClickPendingIntent(Resource.Id.btn_flip_zone, flipPi);
                        views.SetOnClickPendingIntent(Resource.Id.img_chibi_main, flipPi);
                        views.SetOnClickPendingIntent(Resource.Id.img_chibi_weather, flipPi);

                        awm.UpdateAppWidget(id, views);
                    }
                }
                catch { }
            });
        }

        private static Bitmap DrawGlassBg(int w, int h, int baseCol, int alpha, float radius)
        {
            var bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            using var canvas = new Canvas(bmp);
            var rect = new RectF(4, 4, w - 4, h - 4);
            using var p = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(alpha, Color.GetRedComponent(baseCol), Color.GetGreenComponent(baseCol), Color.GetBlueComponent(baseCol)) };
            canvas.DrawRoundRect(rect, radius, radius, p);
            using var rim = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(200, 255, 255, 255), StrokeWidth = 2.5f };
            rim.SetStyle(Paint.Style.Stroke);
            canvas.DrawRoundRect(rect, radius, radius, rim);
            return bmp;
        }

        private static Bitmap DrawParticles(int w, int h, string type, int seed)
        {
            var bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            using var canvas = new Canvas(bmp);
            var rnd = new Random(seed);
            using var p = new Paint(PaintFlags.AntiAlias);
            p.Color = type == "HOA_MAI" ? Color.Argb(180, 250, 204, 21) : type == "TUYET" ? Color.Argb(200, 255, 255, 255) : type == "DEN_LONG" ? Color.Argb(180, 239, 68, 68) : Color.Argb(180, 56, 189, 248);
            for (int i = 0; i < 16; i++) canvas.DrawCircle(rnd.Next(30, w - 30), rnd.Next(20, h - 20), rnd.Next(4, 8), p);
            return bmp;
        }

        private static bool IsInPocket(Context ctx)
        {
            try
            {
                var sm = (SensorManager)ctx.GetSystemService(Context.SensorService);
                return sm?.GetDefaultSensor(SensorType.Proximity) == null ? false : false;
            }
            catch { return false; }
        }
    }
}