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

namespace QuanLyLich
{
    [BroadcastReceiver(Name = "com.tomk.quanlylich2026.FridayWidgetProvider", Label = "Qu\u1EA3n L\u00FD L\u1ECBch 4x2", Exported = true)]
    public class FridayWidgetProvider : AppWidgetProvider
    {
        public const string ActionTick = "com.tomk.quanlylich.ACTION_TICK";
        public const string ActionNextQuote = "com.tomk.quanlylich.ACTION_NEXT_QUOTE";
        public const string ActionFlipFace = "com.tomk.quanlylich.ACTION_FLIP_FACE";
        public const string ActionOpenClock = "com.tomk.quanlylich.ACTION_OPEN_CLOCK";
        private static long _lastTapTime = 0;
        private static bool _isNearPocket = false;
        private static bool _proxRegistered = false;
        private static int _flipVersion = 0;

        private static void EnsureProximitySensor(Context ctx)
        {
            if (_proxRegistered) return;
            try
            {
                var sm = (SensorManager)ctx.ApplicationContext.GetSystemService(Context.SensorService);
                var prox = sm?.GetDefaultSensor(SensorType.Proximity);
                if (prox != null)
                {
                    sm.RegisterListener(new PocketSensorListener(prox.MaximumRange), prox, SensorDelay.Normal);
                    _proxRegistered = true;
                }
            }
            catch { }
        }

        private class PocketSensorListener : Java.Lang.Object, ISensorEventListener
        {
            private readonly float _maxRange;
            public PocketSensorListener(float maxRange) { _maxRange = maxRange; }
            public void OnAccuracyChanged(Sensor sensor, SensorStatus accuracy) { }
            public void OnSensorChanged(SensorEvent e)
            {
                if (e?.Values != null && e.Values.Count > 0)
                    _isNearPocket = e.Values[0] < Math.Min(5f, _maxRange);
            }
        }

        public override void OnUpdate(Context context, AppWidgetManager appWidgetManager, int[] appWidgetIds)
        {
            EnsureProximitySensor(context); QuanGiaApp.RegisterPowerReceiver(context);
            RefreshAll(context, false);
            ScheduleExactNextMinute(context);
            PowerWatchJobService.Schedule(context);
        }

        public override void OnReceive(Context context, Intent intent)
        {
            base.OnReceive(context, intent);
            EnsureProximitySensor(context); QuanGiaApp.RegisterPowerReceiver(context);
            string act = intent?.Action ?? "";
            var prefs = context.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);

            if (act == ActionNextQuote)
            {
                long nowMs = Java.Lang.JavaSystem.CurrentTimeMillis();
                if (nowMs - _lastTapTime > 600 && !_isNearPocket)
                {
                    _lastTapTime = nowMs;
                    int off = prefs.GetInt("quote_offset", 0) + 1;
                    prefs.Edit().PutInt("quote_offset", off).Commit();
                    RefreshAll(context, false);
                }
            }
            else if (act == ActionFlipFace)
            {
                bool next = !prefs.GetBoolean("show_face_two", false);
                prefs.Edit().PutBoolean("show_face_two", next).Commit();
                RefreshAll(context, next);
            }
            else if (act == ActionTick || act == Intent.ActionBootCompleted || act == Intent.ActionTimeChanged || act == Intent.ActionDateChanged || act == Intent.ActionPowerConnected || act == Intent.ActionPowerDisconnected)
            {
                var now = DateTime.Now;
                if (now.Hour == 0 && now.Minute == 0)
                {
                    ChibiBitmapHelper.ClearCache();
                    prefs.Edit().PutInt("quote_offset", 0).Commit();
                }
                bool isFaceTwo = prefs.GetBoolean("show_face_two", false);
                bool fetchW = isFaceTwo || (now.Minute == 0 && (now.Hour == 7 || now.Hour == 17)) || (now.Hour == 11 && now.Minute == 50);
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

                var now = DateTime.Now.AddSeconds(35);
                DateTime nextWake;
                if (now.Hour >= 22 && now.Minute >= 5)
                    nextWake = now.Date.AddDays(1).AddHours(6);
                else if (now.Hour < 6)
                    nextWake = now.Date.AddHours(6);
                else
                {
                    int next5Min = ((now.Minute / 5) + 1) * 5;
                    nextWake = now.Date.AddHours(now.Hour).AddMinutes(next5Min);
                    foreach (var slot in QuanGiaData.Slots)
                    {
                        var st = now.Date.AddHours(slot.Hour).AddMinutes(slot.Minute);
                        if (st > now && st < nextWake) nextWake = st;
                    }
                }

                long triggerMs = new DateTimeOffset(nextWake).ToUnixTimeMilliseconds() - 30000L;
                if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
                    am?.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerMs, pi);
                else
                    am?.SetExact(AlarmType.RtcWakeup, triggerMs, pi);
            }
            catch { }
        }
        public static void RefreshAll(Context ctx, bool forceWeather)
        {
            var prefs = ctx.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
            bool showFaceTwo = prefs.GetBoolean("show_face_two", false);
            int quoteOffset = prefs.GetInt("quote_offset", 0);

            if (showFaceTwo)
            {
                int myVer = ++_flipVersion;
                Task.Run(async () =>
                {
                    await Task.Delay(15000);
                    if (_flipVersion == myVer && prefs.GetBoolean("show_face_two", false))
                    {
                        prefs.Edit().PutBoolean("show_face_two", false).Commit();
                        RefreshAll(ctx, false);
                    }
                });
            }

            Task.Run(async () =>
            {
                try
                {
                    var awm = AppWidgetManager.GetInstance(ctx);
                    var ids = awm?.GetAppWidgetIds(new ComponentName(ctx, Java.Lang.Class.FromType(typeof(FridayWidgetProvider))));
                    if (ids == null || ids.Length == 0) return;

                    var now = DateTime.Now.AddSeconds(35);
                    var bm = (BatteryManager)ctx.GetSystemService(Context.BatteryService);
                    int pct = bm?.GetIntProperty((int)BatteryProperty.Capacity) ?? 80;
                    bool charging = bm?.IsCharging ?? false;
                    try
                    {
                        using var bIntent = ctx.ApplicationContext.RegisterReceiver(null, new IntentFilter(Intent.ActionBatteryChanged));
                        if (bIntent != null)
                        {
                            int lv = bIntent.GetIntExtra(BatteryManager.ExtraLevel, -1);
                            int sc = bIntent.GetIntExtra(BatteryManager.ExtraScale, 100);
                            if (lv >= 0 && sc > 0) pct = (lv * 100) / sc;
                            int plugged = bIntent.GetIntExtra(BatteryManager.ExtraPlugged, 0);
                            int status = bIntent.GetIntExtra(BatteryManager.ExtraStatus, -1);
                            charging = plugged != 0 || status == (int)Android.OS.BatteryStatus.Charging || status == (int)Android.OS.BatteryStatus.Full;
                            if (charging && status == (int)Android.OS.BatteryStatus.Full && pct < 100) pct = 100;
                        }
                    }
                    catch { }

                    var st = QuanGiaData.ResolveState(ctx, now, pct, charging, prefs.GetInt("test_slot", -1), prefs.GetString("test_event", ""));
                    var lunar = LunarCalendarHelper.SolarToLunar(now);
                    string[] thu = { "Ch\u1EE7 Nh\u1EADt", "Th\u1EE9 Hai", "Th\u1EE9 Ba", "Th\u1EE9 T\u01B0", "Th\u1EE9 N\u0103m", "Th\u1EE9 S\u00E1u", "Th\u1EE9 B\u1EA3y" };

                    int alpha = prefs.GetInt("bg_alpha", 175);
                    float radius = prefs.GetFloat("bg_radius", 88f);
                    float clockSize = prefs.GetFloat("clock_size", 38f);
                    bool showSec = prefs.GetBoolean("show_seconds", true);

                    WeatherInfo wInfo = null;
                    if (showFaceTwo || forceWeather)
                    {
                        wInfo = await WeatherAndSunHelper.FetchWeatherAsync(ctx) ?? new WeatherInfo { Temp = 28, TempMin = 24, TempMax = 32, Humidity = 70, Sunrise = "06:00", Sunset = "17:45", AlertText = "Th\u1eddi ti\u1ebft \u1ed5n \u0111\u1ecbnh", WeatherDrawable = "tt_troi_dep" };
                    }

                    foreach (int id in ids)
                    {
                        var views = new RemoteViews(ctx.PackageName, Resource.Layout.widget_countdown);
                        int bgColor = prefs.GetInt("bg_color", Color.White);
                        var bgBmp = Bitmap.CreateBitmap(340, 160, Bitmap.Config.Argb8888);
                        using (var c = new Canvas(bgBmp))
                        {
                            if (bgColor == -999999)
                            {
                                using var p = new Paint(PaintFlags.AntiAlias);
                                p.SetShader(new LinearGradient(0, 0, 680, 0, Color.Argb(alpha, 224, 242, 254), Color.Argb(alpha, 254, 245, 228), Shader.TileMode.Clamp));
                                c.DrawRoundRect(new RectF(2, 2, 338, 158), radius * 0.5f, radius * 0.5f, p);
                            }
                            else
                            {
                                Color bc = new Color(bgColor);
                                using var p = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(alpha, bc.R, bc.G, bc.B) };
                                c.DrawRoundRect(new RectF(2, 2, 338, 158), radius * 0.5f, radius * 0.5f, p);
                            }
                            using var bdr = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(180, 255, 255, 255), StrokeWidth = 3f };
                            bdr.SetStyle(Paint.Style.Stroke);
                            c.DrawRoundRect(new RectF(2, 2, 338, 158), radius * 0.5f, radius * 0.5f, bdr);
                        }
                        views.SetImageViewBitmap(Resource.Id.img_widget_bg, bgBmp);

                        int colClock = prefs.GetInt("col_clock", Color.Rgb(15, 23, 42));
                        int colSec = prefs.GetInt("col_sec", Color.Rgb(220, 38, 38));
                        int colQuote = prefs.GetInt("col_quote", Color.Rgb(30, 64, 175));
                        int colDate = prefs.GetInt("col_date", Color.Rgb(15, 23, 42));
                        float subSize = prefs.GetFloat("sub_size", 13f);

                        if (st.Image != null) views.SetImageViewBitmap(Resource.Id.img_chibi_main, st.Image);
                        views.SetTextViewTextSize(Resource.Id.txt_clock_main, (int)Android.Util.ComplexUnitType.Sp, clockSize);
                        views.SetTextViewTextSize(Resource.Id.txt_clock_sec, (int)Android.Util.ComplexUnitType.Sp, clockSize * 0.52f);
                        views.SetTextColor(Resource.Id.txt_clock_main, new Color(colClock));
                        views.SetTextColor(Resource.Id.txt_clock_sec, new Color(colSec));
                        

                        if (charging)
                        {
                            int minsLeft = Math.Max(1, (100 - pct) * 45 / 100);
                            views.SetTextViewText(Resource.Id.txt_charging_status, $"\u26A1 90W \u2022 {pct}% (~{minsLeft}p \u0111\u1EA7y)");
                            views.SetViewVisibility(Resource.Id.txt_charging_status, ViewStates.Visible);
                        }
                        else
                        {
                            views.SetViewVisibility(Resource.Id.txt_charging_status, ViewStates.Gone);
                        }

                        views.SetTextViewText(Resource.Id.txt_quote_daily, QuanGiaData.GetQuote(ctx, st.Category, now, quoteOffset));
                        views.SetTextColor(Resource.Id.txt_quote_daily, new Color(colQuote));
                        views.SetTextViewTextSize(Resource.Id.txt_quote_daily, (int)Android.Util.ComplexUnitType.Sp, subSize);
                        views.SetTextViewText(Resource.Id.txt_date_lunar, $"{thu[(int)now.DayOfWeek]}, {now:dd/MM} \u2022 \u00C2m {lunar.Day}/{lunar.Month}");
                        views.SetTextColor(Resource.Id.txt_date_lunar, new Color(colDate));
                        views.SetTextViewTextSize(Resource.Id.txt_date_lunar, (int)Android.Util.ComplexUnitType.Sp, Math.Max(11f, subSize - 1f));

                        if (showFaceTwo)
                        {
                            views.SetViewVisibility(Resource.Id.face_one, ViewStates.Gone);
                            views.SetViewVisibility(Resource.Id.face_two, ViewStates.Visible);
                            var arcBmp = WeatherAndSunHelper.DrawSunArc(wInfo, now, prefs.GetInt("col_f2_sun", Color.Rgb(51, 65, 85)), prefs.GetInt("font_f2_sun", 0));
                            views.SetImageViewBitmap(Resource.Id.img_sun_arc, arcBmp);

                            var pillBmp = Bitmap.CreateBitmap(320, 76, Bitmap.Config.Argb8888);
                            using (var pc = new Canvas(pillBmp))
                            {
                                bool isHot = wInfo.Temp >= 34;
                                bool isCold = wInfo.Temp <= 21;
                                Color fillC = isHot ? Color.Argb(245, 254, 226, 226) : isCold ? Color.Argb(245, 224, 242, 254) : Color.Argb(242, 255, 255, 255);
                                Color strokeC = isHot ? Color.Argb(220, 239, 68, 68) : isCold ? Color.Argb(220, 14, 165, 233) : Color.Argb(190, 203, 213, 225);
                                using var pp = new Paint(PaintFlags.AntiAlias) { Color = fillC };
                                pc.DrawRoundRect(new RectF(2, 2, 318, 74), 22f, 22f, pp);
                                using var sp = new Paint(PaintFlags.AntiAlias) { Color = strokeC, StrokeWidth = 2.5f };
                                sp.SetStyle(Paint.Style.Stroke);
                                pc.DrawRoundRect(new RectF(2, 2, 318, 74), 22f, 22f, sp);
                            }
                            views.SetImageViewBitmap(Resource.Id.img_pill_bg, pillBmp);
                            views.SetTextViewText(Resource.Id.txt_weather_alert, wInfo.AlertText);
                            int defF2Col = prefs.GetInt("col_f2_alert", Color.Rgb(30, 41, 59)); views.SetTextColor(Resource.Id.txt_weather_alert, wInfo.Temp >= 34 ? Color.Rgb(185, 28, 28) : wInfo.Temp <= 21 ? Color.Rgb(3, 105, 161) : new Color(defF2Col));

                            string miniIc = wInfo.Code >= 51 ? "\U0001F327\uFE0F" : wInfo.Temp >= 34 ? "\U0001F525" : wInfo.Temp <= 21 ? "\u2744\uFE0F" : wInfo.Code >= 2 ? "\u26C5" : "\u2600\uFE0F";
                            views.SetTextViewText(Resource.Id.txt_weather_mini_icon, miniIc);
                            views.SetTextViewText(Resource.Id.txt_temp_main, $"{wInfo.Temp:0}\u00B0C");
                            views.SetTextColor(Resource.Id.txt_temp_main, wInfo.Temp <= 21 ? Color.Rgb(2, 132, 199) : wInfo.Temp >= 34 ? Color.Rgb(220, 38, 38) : Color.Rgb(15, 23, 42));
                            views.SetTextViewText(Resource.Id.txt_temp_range, $"{wInfo.TempMin:0}\u00B0 \u2013 {wInfo.TempMax:0}\u00B0");
                            var wBmp = ChibiBitmapHelper.GetChibi(ctx, wInfo.WeatherDrawable);
                            if (wBmp != null) views.SetImageViewBitmap(Resource.Id.img_chibi_weather, wBmp);
                        }
                        else
                        {
                            views.SetViewVisibility(Resource.Id.face_one, ViewStates.Visible);
                            views.SetViewVisibility(Resource.Id.face_two, ViewStates.Gone);
                        }

                        PendingIntent MakeActPi(string actName, int req)
                        {
                            var i = new Intent(ctx, typeof(WidgetActionActivity));
                            i.PutExtra("act", actName);
                            i.SetData(Android.Net.Uri.Parse($"quanlylich://act/{actName}"));
                            i.AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
                            return PendingIntent.GetActivity(ctx, req, i, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
                        }

                        views.SetOnClickPendingIntent(Resource.Id.clock_click_zone, MakeActPi("CLOCK", id * 10 + 1));
                        views.SetOnClickPendingIntent(Resource.Id.txt_clock_main, MakeActPi("CLOCK", id * 10 + 1));
                        views.SetOnClickPendingIntent(Resource.Id.txt_date_lunar, MakeActPi("APP", id * 10 + 2));
                        views.SetOnClickPendingIntent(Resource.Id.txt_quote_daily, MakeActPi("QUOTE", id * 10 + 3));

                        var flipPi = MakeActPi("FLIP", id * 10 + 4);
                        views.SetOnClickPendingIntent(Resource.Id.img_chibi_main, flipPi);
                        views.SetOnClickPendingIntent(Resource.Id.face_two, flipPi);
                                                                        views.SetOnClickPendingIntent(Resource.Id.img_chibi_weather, flipPi);
                        views.SetOnClickPendingIntent(Resource.Id.img_sun_arc, flipPi);
                        views.SetOnClickPendingIntent(Resource.Id.txt_weather_alert, flipPi);

                        awm.UpdateAppWidget(id, views);
                    }
                }
                catch { }
            });
        }
    }

    [Service(Name = "com.tomk.quanlylich2026.PowerWatchJobService", Permission = "android.permission.BIND_JOB_SERVICE", Exported = true)]
    public class PowerWatchJobService : Android.App.Job.JobService
    {
        public static void Schedule(Context ctx)
        {
            try
            {
                var js = (Android.App.Job.JobScheduler)ctx.GetSystemService(Context.JobSchedulerService);
                var comp = new ComponentName(ctx, Java.Lang.Class.FromType(typeof(PowerWatchJobService)));
                var jb = new Android.App.Job.JobInfo.Builder(202699, comp)
                    .SetRequiresCharging(true)
                    .SetPersisted(true);
                js?.Schedule(jb.Build());
            }
            catch { }
        }

        public override bool OnStartJob(Android.App.Job.JobParameters @params)
        {
            FridayWidgetProvider.RefreshAll(ApplicationContext, false);
            return true;
        }

        public override bool OnStopJob(Android.App.Job.JobParameters @params)
        {
            FridayWidgetProvider.RefreshAll(ApplicationContext, false);
            Schedule(ApplicationContext);
            return false;
        }
    }
}