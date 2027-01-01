using System;
using System.Collections.Generic;
using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Hardware;
using Android.OS;
using Android.Views;
using Android.Widget;

namespace QuanLyLich
{
    [Activity(Name = "com.tomk.quanlylich2026.MainActivity", Label = "Qu\u1EA3n L\u00FD L\u1ECBch", MainLauncher = true, Exported = true)]
    public partial class MainActivity : Activity, ISensorEventListener
    {
        private LinearLayout _contentBox, _pinnedTopBox;
        private ISharedPreferences _prefs;
        private int _currentTab = 0, _settingsPage = 0, _viewYear = DateTime.Now.Year;
        private DateTime _selectedDate = DateTime.Now.Date;
        private SensorManager _sensorMgr;
        private long _lastShake = 0;
        private readonly List<TextView> _tabLabels = new List<TextView>();
        private float _touchStartX, _touchStartY;
        private bool _hasSwiped;
        private ImageView _headerUpdateBtn;

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState); if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu) OnBackInvokedDispatcher.RegisterOnBackInvokedCallback(0, new ModernBackCallback(OnBackPressed));
            ChibiBitmapHelper.ClearCache();
            _prefs = GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
            if (Build.VERSION.SdkInt >= BuildVersionCodes.Lollipop)
            {
                Window.SetStatusBarColor(Color.Rgb(242, 244, 248));
                if (Build.VERSION.SdkInt >= BuildVersionCodes.M) Window.DecorView.SystemUiFlags = SystemUiFlags.LightStatusBar;
            }
            var root = new LinearLayout(this) { Orientation = Orientation.Vertical };
            root.SetFitsSystemWindows(true); root.SetBackgroundColor(Color.Rgb(242, 244, 248));
            var header = new LinearLayout(this) { Orientation = Orientation.Horizontal }; header.SetGravity(GravityFlags.CenterVertical); header.SetPadding(36, 44, 32, 12);
            var tvTitle = new TextView(this) { Text = "QU\u1EA2N L\u00DD L\u1ECBCH 2026", LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) };
            tvTitle.SetTextSize(Android.Util.ComplexUnitType.Sp, 22); tvTitle.SetTextColor(Color.Rgb(15, 23, 42)); tvTitle.SetTypeface(null, TypefaceStyle.Bold);
            _headerUpdateBtn = BuildCartoonUpdateBtn(92, 54); _headerUpdateBtn.Visibility = ViewStates.Gone;
            _headerUpdateBtn.Click += async (s, e) => await CheckAppUpdateAsync(false);
            header.AddView(tvTitle); header.AddView(_headerUpdateBtn); root.AddView(header);
            _pinnedTopBox = new LinearLayout(this) { Orientation = Orientation.Vertical }; _pinnedTopBox.SetPadding(28, 0, 28, 4); root.AddView(_pinnedTopBox);
            var scroll = new ScrollView(this) { LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, 0, 1f) };
            _contentBox = new LinearLayout(this) { Orientation = Orientation.Vertical }; _contentBox.SetPadding(28, 8, 28, 32); scroll.AddView(_contentBox); root.AddView(scroll);
            var nav = new LinearLayout(this) { Orientation = Orientation.Horizontal }; nav.SetBackgroundColor(Color.White); nav.SetPadding(16, 14, 16, 24);
            string[] tabs = { "\U0001F4C5 L\u1ECACH NG\u00C0Y", "\U0001F5D3 L\u1ECACH TH\u00C1NG", "\u2699 TI\u1EC6N \u00CDCH" };
            _tabLabels.Clear();
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var box = new LinearLayout(this) { Orientation = Orientation.Horizontal, LayoutParameters = new LinearLayout.LayoutParams(0, 96, 1f) { LeftMargin = 6, RightMargin = 6 } }; box.SetGravity(GravityFlags.Center);
                var tv = new TextView(this) { Text = tabs[i], Gravity = GravityFlags.Center, LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.MatchParent) };
                tv.SetTextSize(Android.Util.ComplexUnitType.Sp, 14f); tv.SetTypeface(null, TypefaceStyle.Bold);
                box.AddView(tv); box.Click += (s, e) => { _currentTab = idx; _settingsPage = 0; RenderScreen(); };
                _tabLabels.Add(tv); nav.AddView(box);
            }
            root.AddView(nav); SetContentView(root);
            if (Build.VERSION.SdkInt >= BuildVersionCodes.M) RequestPermissions(new[] { Android.Manifest.Permission.AccessFineLocation, Android.Manifest.Permission.AccessCoarseLocation }, 99);
            _sensorMgr = (SensorManager)GetSystemService(SensorService); RenderScreen();
            _contentBox.PostDelayed(() => { try { System.Threading.Tasks.Task.Run(() => FridayWidgetProvider.RefreshAll(this, false)); FridayWidgetProvider.ScheduleExactNextMinute(this); PowerWatchJobService.Schedule(this); } catch { } }, 500);
        }

        public override bool DispatchTouchEvent(MotionEvent ev)
        {
            if ((_currentTab == 0 || _currentTab == 1) && ev != null)
            {
                if (ev.Action == MotionEventActions.Down) { _touchStartX = ev.GetX(); _touchStartY = ev.GetY(); _hasSwiped = false; }
                else if (ev.Action == MotionEventActions.Move && !_hasSwiped)
                {
                    float dx = ev.GetX() - _touchStartX, dy = ev.GetY() - _touchStartY;
                    if (Math.Abs(dx) > 120 && Math.Abs(dx) > Math.Abs(dy) * 1.4f) { _hasSwiped = true; if (_currentTab == 0) _selectedDate = dx < 0 ? _selectedDate.AddMonths(1) : _selectedDate.AddMonths(-1); else _viewYear += (dx < 0 ? 1 : -1); RenderScreen(); return true; }
                }
                else if (ev.Action == MotionEventActions.Up && _hasSwiped) return true;
            }
            return base.DispatchTouchEvent(ev);
        }

        protected override void OnResume() { base.OnResume(); _sensorMgr?.RegisterListener(this, _sensorMgr.GetDefaultSensor(SensorType.Accelerometer), SensorDelay.Ui); }
        protected override void OnPause() { base.OnPause(); _sensorMgr?.UnregisterListener(this); }
        public void OnAccuracyChanged(Sensor sensor, SensorStatus accuracy) { }
        public void OnSensorChanged(SensorEvent e) { if (_currentTab == 0 && e.Sensor.Type == SensorType.Accelerometer && Math.Sqrt(e.Values[0]*e.Values[0]+e.Values[1]*e.Values[1]+e.Values[2]*e.Values[2]) > 22 && Java.Lang.JavaSystem.CurrentTimeMillis() - _lastShake > 1500) { _lastShake = Java.Lang.JavaSystem.CurrentTimeMillis(); DrawFortuneStick(); }
            _ = CheckAppUpdateAsync(true);
        }

        private async System.Threading.Tasks.Task CheckAppUpdateAsync(bool silent)
        {
            if (!silent) Toast.MakeText(this, "\u0110ang ki\u1EC3m tra phi\u00EAn b\u1EA3n m\u1EDBi...", ToastLength.Short)?.Show();
            try
            {
                var pkg = PackageManager.GetPackageInfo(PackageName, 0);
                long curBuild = Build.VERSION.SdkInt >= BuildVersionCodes.P ? pkg.LongVersionCode : pkg.VersionCode;
                using var http = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(15) };
                http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0");
                string ghBase = "https://github" + ".com/nnthien03/QuanLyLich2026/releases";
                string rawUrl = "https://raw.githubusercontent" + ".com/nnthien03/QuanLyLich2026/main/latest.txt?t=" + DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                string rawTag = (await http.GetStringAsync(rawUrl)).Trim();
                if (string.IsNullOrWhiteSpace(rawTag))
                {
                    if (!silent) ShowPrettyUpdateDialog("Kh\u00F4ng t\u00ECm th\u1EA5y b\u1EA3n ph\u00E1t h\u00E0nh", "\u26A0\uFE0F CH\u01AFA C\u00D3 RELEASE", "Ch\u01B0a t\u00ECm th\u1EA5y b\u1EA3n c\u1EADp nh\u1EADt n\u00E0o tr\u00EAn GitHub Releases.", false, null);
                    return;
                }
                string tag = rawTag.TrimStart('v', 'V');
                string[] parts = tag.Split("-b");
                string rDisp = parts[0];
                long rBuild = parts.Length > 1 && long.TryParse(parts[1], out var b) ? b : 0;
                bool hasNew = rBuild > 0 ? (rBuild > curBuild) : (rDisp != pkg.VersionName);
                string apkUrl = $"{ghBase}/download/{rawTag}/QuanLyLich_2026.apk";

                if (!hasNew)
                {
                    if (!silent) ShowPrettyUpdateDialog("\u0110\u00E3 c\u1EADp nh\u1EADt b\u1EA3n m\u1EDBi nh\u1EA5t", $"\u2705 PHI\u00CAN B\u1EA2N v{pkg.VersionName} (Build {curBuild})", "\u1EE8ng d\u1EE5ng Qu\u1EA3n L\u00FD L\u1ECBch 2026 c\u1EE7a b\u1EA1n \u0111ang \u1EDF phi\u00EAn b\u1EA3n m\u1EDBi nh\u1EA5t, kh\u00F4ng c\u1EA7n c\u1EADp nh\u1EADt th\u00EAm.", false, null);
                    return;
                }

                if (_headerUpdateBtn != null) _headerUpdateBtn.Visibility = ViewStates.Visible;
                string newLabel = rBuild > 0 ? $"v{rDisp} (Build {rBuild})" : $"v{tag}";
                ShowPrettyUpdateDialog(
                    "\U0001F389 C\u00F3 phi\u00EAn b\u1EA3n m\u1EDBi!",
                    $"\u2B06\uFE0F v{pkg.VersionName} (Build {curBuild}) \u2192 {newLabel}",
                    "\u0110\u00E3 c\u00F3 b\u1EA3n n\u00E2ng c\u1EA5p m\u1EDBi tr\u00EAn GitHub. B\u1EA5m C\u1EADp nh\u1EADt ngay \u0111\u1EC3 t\u1EA3i v\u00E0 c\u00E0i \u0111\u1EB7t t\u1EF1 \u0111\u1ED9ng!",
                    true,
                    async () =>
                    {
                        try
                        {
                            Toast.MakeText(this, $"\u0110ang t\u1EA3i {newLabel}...", ToastLength.Long)?.Show();
                            using var dlHttp = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromMinutes(3) };
                            dlHttp.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0");
                            byte[] bytes = await dlHttp.GetByteArrayAsync(apkUrl);
                            var apkFile = new Java.IO.File(CacheDir, "update.apk");
                            if (apkFile.Exists()) apkFile.Delete();
                            System.IO.File.WriteAllBytes(apkFile.AbsolutePath, bytes);
                            if (Build.VERSION.SdkInt >= BuildVersionCodes.O && !PackageManager.CanRequestPackageInstalls())
                            {
                                Toast.MakeText(this, "Vui l\u00F2ng b\u1EADt quy\u1EC1n C\u00E0i \u0111\u1EB7t \u1EE9ng d\u1EE5ng kh\u00F4ng x\u00E1c \u0111\u1ECBnh r\u1ED3i b\u1EA5m C\u1EADp nh\u1EADt l\u1EA1i!", ToastLength.Long)?.Show();
                                StartActivity(new Intent(Android.Provider.Settings.ActionManageUnknownAppSources, Android.Net.Uri.Parse("package:" + PackageName)));
                                return;
                            }
                            var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(this, "com.tomk.quanlylich2026.fileprovider", apkFile);
                            var intent = new Intent(Intent.ActionView);
                            intent.SetDataAndType(uri, "application/vnd.android.package-archive");
                            intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NewTask);
                            StartActivity(intent);
                        }
                        catch (Exception ex) { ShowAlert("L\u1ED7i t\u1EA3i c\u1EADp nh\u1EADt", ex.Message); }
                    });
            }
            catch (Exception ex) { if (!silent) ShowAlert("L\u1ED7i ki\u1EC3m tra c\u1EADp nh\u1EADt", ex.Message); }
        }

        private void RenderScreen()
        {
            for (int i = 0; i < _tabLabels.Count; i++) { _tabLabels[i].SetTextColor(i == _currentTab ? Color.Rgb(29, 78, 216) : Color.Rgb(100, 116, 139)); var pill = new GradientDrawable(); pill.SetColor(i == _currentTab ? Color.Rgb(239, 246, 255) : Color.Transparent); pill.SetCornerRadius(24f); _tabLabels[i].Background = pill; }
            _pinnedTopBox.RemoveAllViews(); _contentBox.RemoveAllViews();
            if (_currentTab == 0) RenderDayTab(); else if (_currentTab == 1) RenderMonthTab(); else RenderSettingsTab();
        }

        private void RenderDayTab()
        {
            var sel = _selectedDate; var lunar = LunarCalendarHelper.SolarToLunar(sel);
            string[] thu = { "CH\u1EE6 NH\u1EACT", "TH\u1EE8 HAI", "TH\u1EE8 BA", "TH\u1EE8 T\u01AF", "TH\u1EE8 N\u0102M", "TH\u1EE8 S\u00C1U", "TH\u1EE8 B\u1EA2Y" };
            var hol = GetDayHolidayInfo(sel, lunar);
            var blocCard = MakeWhiteCard(); blocCard.SetPadding(0, 0, 0, 24);
            if (hol.theme != "NORMAL") blocCard.Background = DrawBlocThemeBg(hol.theme);
            var topStrip = new LinearLayout(this) { Orientation = Orientation.Horizontal }; topStrip.SetPadding(28, 18, 28, 18);
            int[] stripCols = hol.theme == "RAM" ? new int[] { Color.Rgb(49, 46, 129), Color.Rgb(79, 70, 229) } : (hol.isRed ? new int[] { Color.Rgb(185, 28, 28), Color.Rgb(220, 38, 38) } : new int[] { Color.Rgb(30, 64, 175), Color.Rgb(37, 99, 235) });
            var gdTop = new GradientDrawable(GradientDrawable.Orientation.LeftRight, stripCols);
            gdTop.SetCornerRadii(new float[] { 30f, 30f, 30f, 30f, 0f, 0f, 0f, 0f }); topStrip.Background = gdTop;
            var tvMth = new TextView(this) { Text = $"TH\u00C1NG {sel.Month} / {sel.Year}", LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) };
            tvMth.SetTextSize(Android.Util.ComplexUnitType.Sp, 15f); tvMth.SetTextColor(Color.White); tvMth.SetTypeface(null, TypefaceStyle.Bold);
            string tagTxt = !string.IsNullOrEmpty(hol.title) ? (lunar.Day == 15 ? "\U0001F315 NG\u00C0Y R\u1EB0M" : (lunar.Day == 1 ? "\U0001F311 M\u00D9NG 1" : "\U0001F38A NG\u00C0Y L\u1EC4")) : (sel.Date == DateTime.Now.Date ? "\u2728 H\u00D4M NAY" : "L\u1ECACH V\u1EA0N NI\u00CAN");
            var tvTag = new TextView(this) { Text = tagTxt }; tvTag.SetTextSize(Android.Util.ComplexUnitType.Sp, 13f); tvTag.SetTextColor(Color.Rgb(253, 224, 71)); tvTag.SetTypeface(null, TypefaceStyle.Bold);
            topStrip.AddView(tvMth); topStrip.AddView(tvTag); blocCard.AddView(topStrip);

            var bodyBloc = new LinearLayout(this) { Orientation = Orientation.Vertical }; bodyBloc.SetPadding(24, 16, 24, 0);
            AddCenteredText(bodyBloc, thu[(int)sel.DayOfWeek], 15.5f, hol.isRed ? Color.Rgb(220, 38, 38) : Color.Rgb(29, 78, 216), true);

            var dayRow = new LinearLayout(this) { Orientation = Orientation.Horizontal }; dayRow.SetGravity(GravityFlags.Center);
            Color decCol = hol.isRed ? Color.Rgb(245, 158, 11) : Color.Rgb(147, 197, 253);
            var tvDecL = new TextView(this) { Text = hol.theme == "RAM" ? "\U0001F315" : "\u2740" }; tvDecL.SetTextSize(Android.Util.ComplexUnitType.Sp, 22); tvDecL.SetTextColor(decCol); tvDecL.SetPadding(0, 0, 24, 0);
            var tvDay = new TextView(this) { Text = sel.Day.ToString(), Gravity = GravityFlags.Center };
            tvDay.SetTextSize(Android.Util.ComplexUnitType.Sp, 84); tvDay.SetTextColor(hol.isRed ? Color.Rgb(220, 38, 38) : Color.Rgb(15, 23, 42)); tvDay.SetTypeface(null, TypefaceStyle.Bold);
            var tvDecR = new TextView(this) { Text = hol.theme == "RAM" ? "\U0001F315" : "\u2740" }; tvDecR.SetTextSize(Android.Util.ComplexUnitType.Sp, 22); tvDecR.SetTextColor(decCol); tvDecR.SetPadding(24, 0, 0, 0);
            dayRow.AddView(tvDecL); dayRow.AddView(tvDay); dayRow.AddView(tvDecR); bodyBloc.AddView(dayRow);
            if (!string.IsNullOrEmpty(hol.title)) AddPillBadge(bodyBloc, hol.title, hol.theme == "RAM" ? Color.Rgb(224, 231, 255) : Color.Rgb(254, 226, 226), hol.theme == "RAM" ? Color.Rgb(67, 56, 202) : Color.Rgb(185, 28, 28));

            var infoSplit = new LinearLayout(this) { Orientation = Orientation.Horizontal }; infoSplit.SetPadding(0, 10, 0, 10);
            var gdSplit = new GradientDrawable(); gdSplit.SetColor(Color.Rgb(248, 250, 252)); gdSplit.SetCornerRadius(22f); gdSplit.SetStroke(2, Color.Rgb(226, 232, 240));
            infoSplit.Background = gdSplit;

            var colL = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) }; colL.SetPadding(12, 12, 12, 12);
            AddCenteredText(colL, "\u00C2M L\u1ECACH", 10.5f, Color.Rgb(100, 116, 139), true);
            AddCenteredText(colL, $"{lunar.Day} / {lunar.Month}", 18f, Color.Rgb(29, 78, 216), true);

            var vDiv = new View(this) { LayoutParameters = new LinearLayout.LayoutParams(2, ViewGroup.LayoutParams.MatchParent) { TopMargin = 14, BottomMargin = 14 } }; vDiv.SetBackgroundColor(Color.Rgb(226, 232, 240));

            var colR = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.3f) }; colR.SetPadding(12, 12, 12, 12);
            AddCenteredText(colR, $"N\u0103m {LunarCalendarHelper.GetCanChiYear(lunar.Year)}", 12.5f, Color.Rgb(30, 41, 59), true);
            AddCenteredText(colR, $"Ng\u00E0y {LunarCalendarHelper.GetCanChiDay(sel)}", 12.5f, Color.Rgb(71, 85, 105), true);

            infoSplit.AddView(colL); infoSplit.AddView(vDiv); infoSplit.AddView(colR); bodyBloc.AddView(infoSplit);
            AddCenteredText(bodyBloc, $"\u23F0 Gi\u1EDD Ho\u00E0ng \u0110\u1EA1o: {LunarCalendarHelper.GetHoangDaoHours(sel)}", 11.5f, Color.Rgb(71, 85, 105), false);
            AddPillBadge(bodyBloc, $"\u2728 Ti\u1EBFt {LunarCalendarHelper.GetTietKhi(sel)} \u2022 Ng\u00E0y Ho\u00E0ng \u0110\u1EA1o (T\u1ED1t)", Color.Rgb(236, 253, 245), Color.Rgb(5, 150, 105));
            blocCard.AddView(bodyBloc); _contentBox.AddView(blocCard);

            var calCard = MakeWhiteCard();
            var calTop = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            var tvYm = new TextView(this) { Text = $"{sel.Year}/{sel.Month:00}", LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) };
            tvYm.SetTextSize(Android.Util.ComplexUnitType.Sp, 18); tvYm.SetTextColor(Color.Rgb(15, 23, 42)); tvYm.SetTypeface(null, TypefaceStyle.Bold);
            var btnTd = MakeChipBtn("H\u00D4M NAY", Color.Rgb(239, 246, 255), Color.Rgb(29, 78, 216)); btnTd.Click += (s, e) => { _selectedDate = DateTime.Now.Date; RenderScreen(); };
            calTop.AddView(tvYm); calTop.AddView(btnTd); calCard.AddView(calTop);

            var dowRow = new LinearLayout(this) { Orientation = Orientation.Horizontal }; dowRow.SetPadding(0, 12, 0, 6);
            foreach (var dw in new[] { "T2", "T3", "T4", "T5", "T6", "T7", "CN" }) { var td = new TextView(this) { Text = dw, Gravity = GravityFlags.Center, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) }; td.SetTextSize(Android.Util.ComplexUnitType.Sp, 13.5f); td.SetTextColor(Color.Rgb(29, 78, 216)); td.SetTypeface(null, TypefaceStyle.Bold); dowRow.AddView(td); }
            calCard.AddView(dowRow);

            int daysInMonth = DateTime.DaysInMonth(sel.Year, sel.Month), firstOffset = ((int)new DateTime(sel.Year, sel.Month, 1).DayOfWeek + 6) % 7;
            for (int r = 0; r < ((firstOffset + daysInMonth + 6) / 7); r++)
            {
                var wRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                for (int cIdx = 0; cIdx < 7; cIdx++)
                {
                    int dNum = r * 7 + cIdx - firstOffset + 1;
                    var cell = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) }; cell.SetPadding(4, 10, 4, 10);
                    if (dNum >= 1 && dNum <= daysInMonth)
                    {
                        var dt = new DateTime(sel.Year, sel.Month, dNum); var lu = LunarCalendarHelper.SolarToLunar(dt); bool isSel = dt.Date == sel.Date;
                        if (isSel) { var bg = new GradientDrawable(); bg.SetColor(Color.Rgb(29, 78, 216)); bg.SetCornerRadius(20f); cell.Background = bg; }
                        var hDay = GetDayHolidayInfo(dt, lu);
                        var t1 = new TextView(this) { Text = dNum.ToString(), Gravity = GravityFlags.Center }; t1.SetTextSize(Android.Util.ComplexUnitType.Sp, 15.5f); t1.SetTextColor(isSel ? Color.White : (hDay.isRed ? Color.Rgb(220, 38, 38) : Color.Rgb(30, 41, 59))); t1.SetTypeface(null, TypefaceStyle.Bold);
                        var t2 = new TextView(this) { Text = lu.Day == 1 ? $"1/{lu.Month}" : lu.Day.ToString(), Gravity = GravityFlags.Center }; t2.SetTextSize(Android.Util.ComplexUnitType.Sp, 11.5f); t2.SetTextColor(isSel ? Color.Rgb(219, 234, 254) : (lu.Day == 1 || lu.Day == 15 ? Color.Rgb(220, 38, 38) : Color.Rgb(148, 163, 184)));
                        cell.AddView(t1); cell.AddView(t2); cell.Click += (s, e) => { _selectedDate = dt; RenderScreen(); };
                    }
                    wRow.AddView(cell);
                }
                calCard.AddView(wRow);
            }
            _contentBox.AddView(calCard);

            var gRow1 = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            gRow1.AddView(MakeFeatureTile("\uD83C\uDF3F", "M\u1EC7nh Qu\u00FD M\u00F9i", "\u00C1p m\u00E0u may m\u1EAFn", Color.Rgb(5, 150, 105), () => { _prefs.Edit().PutInt("bg_color", Color.Rgb(209, 250, 229)).Apply(); FridayWidgetProvider.RefreshAll(this, false); Toast.MakeText(this, "\u0110\u00E3 \u00E1p m\u00E0u h\u1EE3p m\u1EC7nh!", ToastLength.Short)?.Show(); }));
            gRow1.AddView(MakeFeatureTile("\uD83C\uDF8B", "Gieo Qu\u1EBB X\u0103m", "L\u1EAFc m\u00E1y ho\u1EB7c ch\u1EA1m", Color.Rgb(220, 38, 38), () => DrawFortuneStick()));
            _contentBox.AddView(gRow1);

            var gRow2 = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            gRow2.AddView(MakeFeatureTile("\uD83C\uDF5C", "G\u1EE3i \u00DD M\u00F3n Ngon", "AI ch\u1ECDn theo gi\u1EDD", Color.Rgb(234, 88, 12), () => ShowSmartFoodPicker()));
            gRow2.AddView(MakeFeatureTile("\uD83D\uDEF5", "V\u1ECB Tr\u00ED G\u1EEDi Xe", _prefs.GetString("parking_spot", "Ch\u1EA1m \u0111\u1EC3 l\u01B0u ch\u1ED7"), Color.Rgb(29, 78, 216), () => PromptInput("V\u1ECB Tr\u00ED G\u1EEDi Xe", "H\u1EA7m B2 C\u1ED9t G14", val => { _prefs.Edit().PutString("parking_spot", $"{val} ({DateTime.Now:HH:mm})").Apply(); RenderScreen(); })));
            _contentBox.AddView(gRow2);
        }

        private void RenderMonthTab()
        {
            var now = DateTime.Now.Date; var yearCard = MakeWhiteCard();
            var topBar = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            var tvYear = new TextView(this) { Text = _viewYear.ToString(), LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) };
            tvYear.SetTextSize(Android.Util.ComplexUnitType.Sp, 26); tvYear.SetTextColor(Color.Rgb(15, 23, 42)); tvYear.SetTypeface(null, TypefaceStyle.Bold);
            var bNow = MakeChipBtn("H\u00D4M NAY", Color.Rgb(239, 246, 255), Color.Rgb(29, 78, 216)); bNow.Click += (s, e) => { _viewYear = now.Year; _selectedDate = now; _currentTab = 0; RenderScreen(); };
            topBar.AddView(tvYear); topBar.AddView(bNow); yearCard.AddView(topBar);
            for (int r = 0; r < 4; r++)
            {
                var rowBox = new LinearLayout(this) { Orientation = Orientation.Horizontal }; rowBox.SetPadding(0, 12, 0, 6);
                for (int col = 0; col < 3; col++)
                {
                    int m = r * 3 + col + 1; bool isCurM = (_viewYear == now.Year && m == now.Month);
                    var mBox = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 4, RightMargin = 4 } }; mBox.SetPadding(8, 8, 8, 8);
                    if (isCurM) { var gd = new GradientDrawable(); gd.SetColor(Color.Rgb(248, 250, 252)); gd.SetStroke(3, Color.Rgb(59, 130, 246)); gd.SetCornerRadius(16f); mBox.Background = gd; }
                    var tvM = new TextView(this) { Text = $"Thg {m}" }; tvM.SetTextSize(Android.Util.ComplexUnitType.Sp, 15f); tvM.SetTextColor(isCurM ? Color.Rgb(29, 78, 216) : Color.Rgb(15, 23, 42)); tvM.SetTypeface(null, TypefaceStyle.Bold); mBox.AddView(tvM);
                    int days = DateTime.DaysInMonth(_viewYear, m), off = ((int)new DateTime(_viewYear, m, 1).DayOfWeek + 6) % 7;
                    for (int wr = 0; wr < 6; wr++)
                    {
                        var wRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                        for (int wc = 0; wc < 7; wc++)
                        {
                            int dNum = wr * 7 + wc - off + 1;
                            var td = new TextView(this) { Text = (dNum >= 1 && dNum <= days) ? dNum.ToString() : "", Gravity = GravityFlags.Center, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) };
                            td.SetTextSize(Android.Util.ComplexUnitType.Sp, 10f); bool isTd = (isCurM && dNum == now.Day);
                            if (isTd) { var bgd = new GradientDrawable(); bgd.SetColor(Color.Rgb(29, 78, 216)); bgd.SetCornerRadius(12f); td.Background = bgd; td.SetTextColor(Color.White); td.SetTypeface(null, TypefaceStyle.Bold); }
                            else td.SetTextColor((wc == 5 || wc == 6) ? Color.Rgb(59, 130, 246) : Color.Rgb(51, 65, 85));
                            wRow.AddView(td);
                        }
                        mBox.AddView(wRow);
                    }
                    int capM = m; mBox.Click += (s, e) => { _selectedDate = new DateTime(_viewYear, capM, 1); _currentTab = 0; RenderScreen(); };
                    rowBox.AddView(mBox);
                }
                yearCard.AddView(rowBox);
            }
            _contentBox.AddView(yearCard);
        }

        private void RenderSettingsTab()
        {
            var now = DateTime.Now;
            var st = QuanGiaData.ResolveState(this, now, 80, false, _prefs.GetInt("test_slot", -1), _prefs.GetString("test_event", ""));
            if (_settingsPage == 1 || _settingsPage == 2)
            {
                var prevCard = MakeWhiteCard(); var bgPrev = new GradientDrawable(); int bgCol = _prefs.GetInt("bg_color", Color.White);
                if (bgCol == -999999) { bgPrev.SetOrientation(GradientDrawable.Orientation.LeftRight); bgPrev.SetColors(new int[] { Color.Argb(_prefs.GetInt("bg_alpha", 175), 224, 242, 254), Color.Argb(_prefs.GetInt("bg_alpha", 175), 254, 245, 228) }); } else bgPrev.SetColor(Color.Argb(_prefs.GetInt("bg_alpha", 175), Color.GetRedComponent(bgCol), Color.GetGreenComponent(bgCol), Color.GetBlueComponent(bgCol)));
                bgPrev.SetCornerRadius(_prefs.GetFloat("bg_radius", 88f)); prevCard.Background = bgPrev;
                var pRow = new LinearLayout(this) { Orientation = Orientation.Horizontal }; var imgP = new ImageView(this) { LayoutParameters = new LinearLayout.LayoutParams(165, 165) };
                if (st.Image != null) imgP.SetImageBitmap(st.Image); pRow.AddView(imgP);
                var pText = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) };
                var tvClock = new TextView(this) { Text = _prefs.GetInt("test_slot", -1) >= 0 ? $"{QuanGiaData.Slots[_prefs.GetInt("test_slot", 0)].Hour:00}:{QuanGiaData.Slots[_prefs.GetInt("test_slot", 0)].Minute:00}:00" : now.ToString("HH:mm:ss"), Gravity = GravityFlags.Center };
                tvClock.SetTextSize(Android.Util.ComplexUnitType.Sp, 30f); tvClock.SetTextColor(new Color(_prefs.GetInt("col_clock", Color.Rgb(15, 23, 42)))); tvClock.SetTypeface(ResolveFont(_prefs.GetInt("font_clock", 0)), TypefaceStyle.Bold); pText.AddView(tvClock);
                var tvQ = new TextView(this) { Text = QuanGiaData.GetQuote(this, st.Category, now), Gravity = GravityFlags.Center };
                tvQ.SetTextSize(Android.Util.ComplexUnitType.Sp, 13f); tvQ.SetTextColor(new Color(_prefs.GetInt("col_quote", Color.Rgb(30, 64, 175)))); tvQ.SetTypeface(ResolveFont(_prefs.GetInt("font_quote", 0)), TypefaceStyle.Bold); pText.AddView(tvQ);
                string[] thuVn = { "Ch\u1EE7 Nh\u1EADt", "Th\u1EE9 Hai", "Th\u1EE9 Ba", "Th\u1EE9 T\u01B0", "Th\u1EE9 N\u0103m", "Th\u1EE9 S\u00E1u", "Th\u1EE9 B\u1EA3y" }; var lu = LunarCalendarHelper.SolarToLunar(now);
                var tvD = new TextView(this) { Text = $"{thuVn[(int)now.DayOfWeek]}, {now:dd/MM} \u2022 \u00C2m {lu.Day}/{lu.Month}", Gravity = GravityFlags.Center };
                tvD.SetTextSize(Android.Util.ComplexUnitType.Sp, 12f); tvD.SetTextColor(new Color(_prefs.GetInt("col_date", Color.Rgb(15, 23, 42)))); tvD.SetTypeface(ResolveFont(_prefs.GetInt("font_date", 0)), TypefaceStyle.Bold); pText.AddView(tvD);
                pRow.AddView(pText); prevCard.AddView(pRow); _pinnedTopBox.AddView(prevCard);
            }
            if (_settingsPage > 0) { var btnBack = MakeChipBtn("\u2190 Quay l\u1EA1i 5 m\u1EE5c Ti\u1EC7n \u00CDch & C\u00E0i \u0110\u1EB7t", Color.Rgb(226, 232, 240), Color.Rgb(15, 23, 42)); btnBack.Click += (s, e) => { _settingsPage = 0; _prefs.Edit().PutInt("test_slot", -1).PutString("test_event", "").Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); }; _pinnedTopBox.AddView(btnBack); }
            if (_settingsPage == 0)
            {
                var menuCard = MakeWhiteCard();
                AddMenuRow(menuCard, "1. \U0001F441 Ki\u1EC3m tra & M\u00F4 ph\u1ECFng Widget", "Test nhanh 21 m\u1ED1c gi\u1EDD, 19 ng\u00E0y l\u1EC5 & ch\u1ECDn ng\u00E0y b\u1EA5t k\u1EF3", () => { _settingsPage = 1; RenderScreen(); });
                AddMenuRow(menuCard, "2. \U0001F3A8 Giao di\u1EC7n Widget & Ghim m\u00E0n h\u00ECnh", "Ch\u1EC9nh m\u00E0u & font M\u1EB7t 1, M\u1EB7t 2 & ghim 4x2", () => { _settingsPage = 2; RenderScreen(); });
                AddMenuRow(menuCard, "3. \U0001F50A Th\u00F4ng b\u00E1o & Gi\u1ECDng n\u00F3i Ti\u1EBFng Vi\u1EC7t", "Gi\u1ECDng \u0111\u1ECDc TTS, ngh\u1EC9 Ch\u1EE7 Nh\u1EADt & tai nghe", () => { _settingsPage = 3; RenderScreen(); });
                AddMenuRow(menuCard, "4. \U0001F4E6 S\u1ED5 Gi\u1ED7 \u00C2m L\u1ECBch & H\u1ED9p Th\u1EDDi Gian", "L\u01B0u ng\u00E0y gi\u1ED7/sinh nh\u1EADt \u00C2L & S\u1ED5 l\u01B0u ni\u1EC7m", () => { _settingsPage = 4; RenderScreen(); });
                AddMenuRow(menuCard, "5. \u2139 Th\u00F4ng tin \u1EE9ng d\u1EE5ng & B\u1EA3n quy\u1EC1n", "Phi\u00EAn b\u1EA3n, ng\u00E0y c\u00E0i \u0111\u1EB7t & b\u1EA3n quy\u1EC1n TomK", () => { _settingsPage = 5; RenderScreen(); });
                _contentBox.AddView(menuCard);
            }
            else if (_settingsPage == 1)
            {
                int curSlot = _prefs.GetInt("test_slot", -1); string curEv = _prefs.GetString("test_event", ""); var barCard = MakeWhiteCard();
                AddCenteredText(barCard, curSlot >= 0 ? $"\U0001F7E1 M\u00F4 ph\u1ECFng gi\u1EDD: {QuanGiaData.Slots[curSlot].Hour:00}:{QuanGiaData.Slots[curSlot].Minute:00}" : (!string.IsNullOrEmpty(curEv) ? $"\U0001F7E1 M\u00F4 ph\u1ECFng l\u1EC5: {curEv}" : "\U0001F7E2 \u0110ang ch\u1EA1y th\u1EDDi gian th\u1EF1c"), 13.5f, curSlot >= 0 || !string.IsNullOrEmpty(curEv) ? Color.Rgb(180, 83, 9) : Color.Rgb(5, 150, 105), true);
                var quickRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                var bReal = MakeChipBtn("\U0001F504 V\u1EC1 gi\u1EDD th\u1EADt", Color.Rgb(254, 242, 242), Color.Rgb(220, 38, 38)); bReal.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { RightMargin = 6 }; bReal.Click += (s, e) => { _prefs.Edit().PutInt("test_slot", -1).PutString("test_event", "").Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); };
                var bDate = MakeChipBtn("\U0001F4C5 Ch\u1ECDn ng\u00E0y b\u1EA5t k\u1EF3", Color.Rgb(236, 253, 245), Color.Rgb(5, 150, 105)); bDate.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 6 }; bDate.Click += (s, e) => { var d = DateTime.Now; new DatePickerDialog(this, (sender, args) => { var picked = new DateTime(args.Year, args.Month + 1, args.DayOfMonth, d.Hour, d.Minute, 0); var stP = QuanGiaData.ResolveState(this, picked, 80, false); _prefs.Edit().PutInt("test_slot", -1).PutString("test_event", stP.Category.StartsWith("SLOT_") ? "" : stP.Category).Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); }, d.Year, d.Month - 1, d.Day).Show(); };
                quickRow.AddView(bReal); quickRow.AddView(bDate); barCard.AddView(quickRow); _contentBox.AddView(barCard);
                var slotCard = MakeWhiteCard(); AddCenteredText(slotCard, "\u23F0 21 M\u1ED0C GI\u1EDC SINH HO\u1EA0T", 14f, Color.Rgb(30, 64, 175), true);
                for (int r = 0; r < QuanGiaData.Slots.Count; r += 3) { var gr = new LinearLayout(this) { Orientation = Orientation.Horizontal }; for (int c = 0; c < 3; c++) { int idx = r + c; if (idx >= QuanGiaData.Slots.Count) { gr.AddView(new View(this) { LayoutParameters = new LinearLayout.LayoutParams(0, 1, 1f) }); continue; } var sl = QuanGiaData.Slots[idx]; bool act = curSlot == idx; var b = MakeChipBtn($"{sl.Hour:00}:{sl.Minute:00}\n{sl.Title}", act ? Color.Rgb(37, 99, 235) : Color.Rgb(248, 250, 252), act ? Color.White : Color.Rgb(30, 41, 59)); b.SetTextSize(Android.Util.ComplexUnitType.Sp, 11f); b.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 3, RightMargin = 3, TopMargin = 3, BottomMargin = 3 }; b.Click += (s, e) => { _prefs.Edit().PutString("test_event", "").PutInt("test_slot", idx).Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); }; gr.AddView(b); } slotCard.AddView(gr); }
                _contentBox.AddView(slotCard);
                var evCard = MakeWhiteCard(); AddCenteredText(evCard, "\U0001F38A NG\u00C0Y L\u1EC4 & S\u1EF0 KI\u1EC6N N\u0102M", 14f, Color.Rgb(180, 83, 9), true);
                var evList = new (string code, string label)[] { ("TET_DUONG", "01/01 T\u1EBFt D\u01B0\u01A1ng"), ("SN_TOMK", "28/01 SN TomK"), ("ONG_TAO", "23 Ch\u1EA1p \u00D4ng T\u00E1o"), ("GIAO_THUA", "Giao Th\u1EEBa"), ("TET_AM", "T\u1EBFt Nguy\u00EAn \u0110\u00E1n"), ("VALENTINE", "14/02 Valentine"), ("THAY_THUOC", "27/02 Th\u1EA7y thu\u1ED1c"), ("LE_8_3", "08/03 Qu\u1ED1c t\u1EBF PN"), ("GIO_TO", "10/03 Gi\u1ED7 T\u1ED5"), ("LE_30_4", "30/04 Th\u1ED1ng nh\u1EA5t"), ("LE_1_5", "01/05 Lao \u0111\u1ED9ng"), ("QUOC_KHANH", "02/09 Qu\u1ED1c kh\u00E1nh"), ("TRUNG_THU", "15/08 Trung Thu"), ("LE_20_10", "20/10 Ph\u1EE5 n\u1EEF VN"), ("HALLOWEEN", "31/10 Halloween"), ("LE_20_11", "20/11 Nh\u00E0 gi\u00E1o"), ("NOEL", "25/12 Gi\u00E1ng sinh"), ("GIO_AM_LICH", "Ng\u00E0y Gi\u1ED7 \u00C2L") };
                for (int r = 0; r < evList.Length; r += 3) { var gr = new LinearLayout(this) { Orientation = Orientation.Horizontal }; for (int c = 0; c < 3; c++) { int idx = r + c; if (idx >= evList.Length) { gr.AddView(new View(this) { LayoutParameters = new LinearLayout.LayoutParams(0, 1, 1f) }); continue; } var item = evList[idx]; bool act = curEv == item.code; var b = MakeChipBtn(item.label, act ? Color.Rgb(234, 88, 12) : Color.Rgb(255, 251, 235), act ? Color.White : Color.Rgb(120, 53, 15)); b.SetTextSize(Android.Util.ComplexUnitType.Sp, 11f); b.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 3, RightMargin = 3, TopMargin = 3, BottomMargin = 3 }; b.Click += (s, e) => { _prefs.Edit().PutInt("test_slot", -1).PutString("test_event", item.code).Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); }; gr.AddView(b); } evCard.AddView(gr); }
                _contentBox.AddView(evCard);
            }
            else if (_settingsPage == 2)
            {
                var card1 = MakeWhiteCard(); AddCenteredText(card1, "\U0001F3A8 TH\u1EBA 1: T\u00D9Y CH\u1EC8NH M\u1EB6T 1 (L\u1ECACH & \u0110\u1ED2NG H\u1ED2)", 14f, Color.Rgb(30, 64, 175), true);
                AddColorPickerRow(card1, "1. M\u00E0u N\u1EC1n Widget:", "bg_color", Color.White, new int[] { Color.White, -999999, Color.Rgb(15, 23, 42), Color.Rgb(209, 250, 229), Color.Rgb(219, 234, 254), Color.Rgb(254, 243, 199), Color.Rgb(252, 231, 243) });
                AddColorPickerRow(card1, "2. M\u00E0u & Font Gi\u1EDD (HH:mm):", "col_clock", Color.Rgb(15, 23, 42), new int[] { Color.Rgb(15, 23, 42), Color.White, Color.Rgb(29, 78, 216), Color.Rgb(5, 150, 105), Color.Rgb(217, 119, 6), Color.Rgb(220, 38, 38) }); AddFontPickerRow(card1, "font_clock");
                AddColorPickerRow(card1, "3. M\u00E0u & Font Gi\u00E2y (:ss):", "col_sec", Color.Rgb(220, 38, 38), new int[] { Color.Rgb(220, 38, 38), Color.Rgb(234, 88, 12), Color.Rgb(29, 78, 216), Color.Rgb(5, 150, 105), Color.Rgb(15, 23, 42), Color.White }); AddFontPickerRow(card1, "font_sec");
                AddColorPickerRow(card1, "4. M\u00E0u & Font C\u00E2u Ch\u00E2m Ng\u00F4n:", "col_quote", Color.Rgb(30, 64, 175), new int[] { Color.Rgb(30, 64, 175), Color.Rgb(15, 23, 42), Color.White, Color.Rgb(5, 150, 105), Color.Rgb(180, 83, 9), Color.Rgb(190, 24, 93) }); AddFontPickerRow(card1, "font_quote");
                AddColorPickerRow(card1, "5. M\u00E0u & Font Ng\u00E0y \u00C2m / D\u01B0\u01A1ng:", "col_date", Color.Rgb(15, 23, 42), new int[] { Color.Rgb(15, 23, 42), Color.White, Color.Rgb(30, 64, 175), Color.Rgb(185, 28, 28), Color.Rgb(4, 120, 87), Color.Rgb(180, 83, 9) }); AddFontPickerRow(card1, "font_date");
                AddSliderWithReset(card1, "\u0110\u1ED9 trong su\u1ED1t n\u1EC1n:", _prefs.GetInt("bg_alpha", 175), 255, 175, v => _prefs.Edit().PutInt("bg_alpha", v).Apply());
                AddSliderWithReset(card1, "\u0110\u1ED9 bo g\u00F3c Widget:", (int)_prefs.GetFloat("bg_radius", 88f), 120, 88, v => _prefs.Edit().PutFloat("bg_radius", v).Apply());
                AddSliderWithReset(card1, "C\u1EE1 ch\u1EEF \u0110\u1ED3ng h\u1ED3 (22sp - 54sp):", (int)_prefs.GetFloat("clock_size", 38f) - 22, 32, 16, v => _prefs.Edit().PutFloat("clock_size", v + 22).Apply());
                AddSliderWithReset(card1, "C\u1EE1 ch\u1EEF Ch\u00E2m ng\u00F4n & Ng\u00E0y (11sp - 18sp):", (int)_prefs.GetFloat("sub_size", 13f) - 11, 7, 2, v => _prefs.Edit().PutFloat("sub_size", v + 11).Apply());
                AddToggle(card1, "Hi\u1EC3n th\u1ECB gi\u00E2y (:ss) tr\u00EAn \u0111\u1ED3ng h\u1ED3", "show_seconds", true); _contentBox.AddView(card1);
                var card2 = MakeWhiteCard(); AddCenteredText(card2, "\u2600\uFE0F TH\u1EBA 2: T\u00D9Y CH\u1EC8NH M\u1EB6T 2 (TH\u1EDCI TI\u1EBET & M\u1EB6T TR\u1EDCI)", 14f, Color.Rgb(180, 83, 9), true);
                AddColorPickerRow(card2, "1. M\u00E0u & Font Th\u1EBB \u0110\u1ECBa \u0110i\u1EC3m / Th\u1EDDi Ti\u1EBFt:", "col_f2_alert", Color.Rgb(30, 41, 59), new int[] { Color.Rgb(30, 41, 59), Color.Rgb(15, 23, 42), Color.Rgb(29, 78, 216), Color.Rgb(5, 150, 105), Color.Rgb(180, 83, 9), Color.Rgb(185, 28, 28) }); AddFontPickerRow(card2, "font_f2_alert");
                AddColorPickerRow(card2, "2. M\u00E0u & Font Gi\u1EDD M\u1EB7t Tr\u1EDDi (06:00 - 17:45):", "col_f2_sun", Color.Rgb(51, 65, 85), new int[] { Color.Rgb(51, 65, 85), Color.Rgb(15, 23, 42), Color.White, Color.Rgb(217, 119, 6), Color.Rgb(30, 64, 175), Color.Rgb(5, 150, 105) }); AddFontPickerRow(card2, "font_f2_sun");
                card2.AddView(MakeActionPairRow());
                var bPin = MakeChipBtn("\U0001F4CC Ghim Widget 4x2 ra m\u00E0n h\u00ECnh ch\u00EDnh", Color.Rgb(239, 246, 255), Color.Rgb(29, 78, 216));
                bPin.Click += (s, e) => { if (Build.VERSION.SdkInt >= BuildVersionCodes.O) { var awm = AppWidgetManager.GetInstance(this); if (awm != null && awm.IsRequestPinAppWidgetSupported) awm.RequestPinAppWidget(new ComponentName(this, Java.Lang.Class.FromType(typeof(FridayWidgetProvider))), null, null); } };
                card2.AddView(bPin); _contentBox.AddView(card2);
            }
            if (_settingsPage > 0) { var btnBack = MakeChipBtn("\u2190 Quay l\u1EA1i 5 m\u1EE5c Ti\u1EC7n \u00CDch & C\u00E0i \u0110\u1EB7t", Color.Rgb(226, 232, 240), Color.Rgb(15, 23, 42)); btnBack.Click += (s, e) => { _settingsPage = 0; _prefs.Edit().PutInt("test_slot", -1).PutString("test_event", "").Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); }; _pinnedTopBox.AddView(btnBack); }
            if (_settingsPage == 0)
            {
                var menuCard = MakeWhiteCard();
                AddMenuRow(menuCard, "1. \U0001F441 Ki\u1EC3m tra & M\u00F4 ph\u1ECFng Widget", "Test nhanh 21 m\u1ED1c gi\u1EDD, 19 ng\u00E0y l\u1EC5 & ch\u1ECDn ng\u00E0y b\u1EA5t k\u1EF3", () => { _settingsPage = 1; RenderScreen(); });
                AddMenuRow(menuCard, "2. \U0001F3A8 Giao di\u1EC7n Widget & Ghim m\u00E0n h\u00ECnh", "Ch\u1EC9nh m\u00E0u & font M\u1EB7t 1, M\u1EB7t 2 & ghim 4x2", () => { _settingsPage = 2; RenderScreen(); });
                AddMenuRow(menuCard, "3. \U0001F50A Th\u00F4ng b\u00E1o & Gi\u1ECDng n\u00F3i Ti\u1EBFng Vi\u1EC7t", "Gi\u1ECDng \u0111\u1ECDc TTS, ngh\u1EC9 Ch\u1EE7 Nh\u1EADt & tai nghe", () => { _settingsPage = 3; RenderScreen(); });
                AddMenuRow(menuCard, "4. \U0001F4E6 S\u1ED5 Gi\u1ED7 \u00C2m L\u1ECBch & H\u1ED9p Th\u1EDDi Gian", "L\u01B0u ng\u00E0y gi\u1ED7/sinh nh\u1EADt \u00C2L & S\u1ED5 l\u01B0u ni\u1EC7m", () => { _settingsPage = 4; RenderScreen(); });
                AddMenuRow(menuCard, "5. \u2139 Th\u00F4ng tin \u1EE9ng d\u1EE5ng & B\u1EA3n quy\u1EC1n", "Phi\u00EAn b\u1EA3n, ng\u00E0y c\u00E0i \u0111\u1EB7t & b\u1EA3n quy\u1EC1n TomK", () => { _settingsPage = 5; RenderScreen(); });
                _contentBox.AddView(menuCard);
            }
            else if (_settingsPage == 1)
            {
                int curSlot = _prefs.GetInt("test_slot", -1); string curEv = _prefs.GetString("test_event", ""); var barCard = MakeWhiteCard();
                AddCenteredText(barCard, curSlot >= 0 ? $"\U0001F7E1 M\u00F4 ph\u1ECFng gi\u1EDD: {QuanGiaData.Slots[curSlot].Hour:00}:{QuanGiaData.Slots[curSlot].Minute:00}" : (!string.IsNullOrEmpty(curEv) ? $"\U0001F7E1 M\u00F4 ph\u1ECFng l\u1EC5: {curEv}" : "\U0001F7E2 \u0110ang ch\u1EA1y th\u1EDDi gian th\u1EF1c"), 13.5f, curSlot >= 0 || !string.IsNullOrEmpty(curEv) ? Color.Rgb(180, 83, 9) : Color.Rgb(5, 150, 105), true);
                var quickRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
                var bReal = MakeChipBtn("\U0001F504 V\u1EC1 gi\u1EDD th\u1EADt", Color.Rgb(254, 242, 242), Color.Rgb(220, 38, 38)); bReal.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { RightMargin = 6 }; bReal.Click += (s, e) => { _prefs.Edit().PutInt("test_slot", -1).PutString("test_event", "").Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); };
                var bDate = MakeChipBtn("\U0001F4C5 Ch\u1ECDn ng\u00E0y b\u1EA5t k\u1EF3", Color.Rgb(236, 253, 245), Color.Rgb(5, 150, 105)); bDate.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 6 }; bDate.Click += (s, e) => { var d = DateTime.Now; new DatePickerDialog(this, (sender, args) => { var picked = new DateTime(args.Year, args.Month + 1, args.DayOfMonth, d.Hour, d.Minute, 0); var stP = QuanGiaData.ResolveState(this, picked, 80, false); _prefs.Edit().PutInt("test_slot", -1).PutString("test_event", stP.Category.StartsWith("SLOT_") ? "" : stP.Category).Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); }, d.Year, d.Month - 1, d.Day).Show(); };
                quickRow.AddView(bReal); quickRow.AddView(bDate); barCard.AddView(quickRow); _contentBox.AddView(barCard);
                var slotCard = MakeWhiteCard(); AddCenteredText(slotCard, "\u23F0 21 M\u1ED0C GI\u1EDC SINH HO\u1EA0T", 14f, Color.Rgb(30, 64, 175), true);
                for (int r = 0; r < QuanGiaData.Slots.Count; r += 3) { var gr = new LinearLayout(this) { Orientation = Orientation.Horizontal }; for (int c = 0; c < 3; c++) { int idx = r + c; if (idx >= QuanGiaData.Slots.Count) { gr.AddView(new View(this) { LayoutParameters = new LinearLayout.LayoutParams(0, 1, 1f) }); continue; } var sl = QuanGiaData.Slots[idx]; bool act = curSlot == idx; var b = MakeChipBtn($"{sl.Hour:00}:{sl.Minute:00}\n{sl.Title}", act ? Color.Rgb(37, 99, 235) : Color.Rgb(248, 250, 252), act ? Color.White : Color.Rgb(30, 41, 59)); b.SetTextSize(Android.Util.ComplexUnitType.Sp, 11f); b.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 3, RightMargin = 3, TopMargin = 3, BottomMargin = 3 }; b.Click += (s, e) => { _prefs.Edit().PutString("test_event", "").PutInt("test_slot", idx).Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); }; gr.AddView(b); } slotCard.AddView(gr); }
                _contentBox.AddView(slotCard);
                var evCard = MakeWhiteCard(); AddCenteredText(evCard, "\U0001F38A NG\u00C0Y L\u1EC4 & S\u1EF0 KI\u1EC6N N\u0102M", 14f, Color.Rgb(180, 83, 9), true);
                var evList = new (string code, string label)[] { ("TET_DUONG", "01/01 T\u1EBFt D\u01B0\u01A1ng"), ("SN_TOMK", "28/01 SN TomK"), ("ONG_TAO", "23 Ch\u1EA1p \u00D4ng T\u00E1o"), ("GIAO_THUA", "Giao Th\u1EEBa"), ("TET_AM", "T\u1EBFt Nguy\u00EAn \u0110\u00E1n"), ("VALENTINE", "14/02 Valentine"), ("THAY_THUOC", "27/02 Th\u1EA7y thu\u1ED1c"), ("LE_8_3", "08/03 Qu\u1ED1c t\u1EBF PN"), ("GIO_TO", "10/03 Gi\u1ED7 T\u1ED5"), ("LE_30_4", "30/04 Th\u1ED1ng nh\u1EA5t"), ("LE_1_5", "01/05 Lao \u0111\u1ED9ng"), ("QUOC_KHANH", "02/09 Qu\u1ED1c kh\u00E1nh"), ("TRUNG_THU", "15/08 Trung Thu"), ("LE_20_10", "20/10 Ph\u1EE5 n\u1EEF VN"), ("HALLOWEEN", "31/10 Halloween"), ("LE_20_11", "20/11 Nh\u00E0 gi\u00E1o"), ("NOEL", "25/12 Gi\u00E1ng sinh"), ("GIO_AM_LICH", "Ng\u00E0y Gi\u1ED7 \u00C2L") };
                for (int r = 0; r < evList.Length; r += 3) { var gr = new LinearLayout(this) { Orientation = Orientation.Horizontal }; for (int c = 0; c < 3; c++) { int idx = r + c; if (idx >= evList.Length) { gr.AddView(new View(this) { LayoutParameters = new LinearLayout.LayoutParams(0, 1, 1f) }); continue; } var item = evList[idx]; bool act = curEv == item.code; var b = MakeChipBtn(item.label, act ? Color.Rgb(234, 88, 12) : Color.Rgb(255, 251, 235), act ? Color.White : Color.Rgb(120, 53, 15)); b.SetTextSize(Android.Util.ComplexUnitType.Sp, 11f); b.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 3, RightMargin = 3, TopMargin = 3, BottomMargin = 3 }; b.Click += (s, e) => { _prefs.Edit().PutInt("test_slot", -1).PutString("test_event", item.code).Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); }; gr.AddView(b); } evCard.AddView(gr); }
                _contentBox.AddView(evCard);
            }
            else if (_settingsPage == 3)
            {
                var card = MakeWhiteCard();
                AddToggle(card, "B\u1EADt gi\u1ECDng \u0111\u1ECDc ti\u1EBFng Vi\u1EC7t (TTS)", "voice_enabled", true);
                AddToggle(card, "Ch\u1EC9 \u0111\u1ECDc khi \u0111eo tai nghe", "voice_headset_only", false);
                AddToggle(card, "Ch\u1EBF \u0111\u1ED9 ngh\u1EC9 ng\u01A1i Ch\u1EE7 Nh\u1EADt", "sunday_rest", true);
                var bT = MakeChipBtn("Nghe th\u1EED gi\u1ECDng Qu\u1EA3n L\u00FD L\u1ECBch", Color.Rgb(239, 246, 255), Color.Rgb(29, 78, 216)); bT.Click += (s, e) => QuanGiaVoiceService.SpeakNow(this, "Xin ch\u00E0o TomK, Qu\u1EA3n L\u00FD L\u1ECBch 2026 \u0111ang \u0111\u1ED3ng h\u00E0nh c\u00F9ng b\u1EA1n!", true); card.AddView(bT); _contentBox.AddView(card);
            }
            else if (_settingsPage == 4)
            {
                var card = MakeWhiteCard();
                var bGio = MakeChipBtn("Th\u00EAm ng\u00E0y Gi\u1ED7 / Sinh nh\u1EADt \u00C2m l\u1ECBch (VD: 15/7)", Color.Rgb(254, 242, 242), Color.Rgb(220, 38, 38));
                bGio.Click += (s, e) => PromptInput("S\u1ED5 Gi\u1ED7 \u00C2m L\u1ECBch", "VD: 15/7 Gi\u1ED7 \u00F4ng", val => { _prefs.Edit().PutString("lunar_memorials", _prefs.GetString("lunar_memorials", "") + "\n" + val).Apply(); FridayWidgetProvider.RefreshAll(this, false); });
                var bN = MakeChipBtn($"\u0110\u1ED5i t\u00EAn x\u01B0ng h\u00F4 ({_prefs.GetString("user_name", "TomK")})", Color.Rgb(239, 246, 255), Color.Rgb(29, 78, 216)); bN.Click += (s, e) => PromptInput("\u0110\u1ED5i T\u00EAn", "Nh\u1EADp t\u00EAn", val => { _prefs.Edit().PutString("user_name", val).Apply(); FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); });
                var bC = MakeChipBtn("H\u1ED9p Th\u1EDDi Gian", Color.Rgb(245, 243, 255), Color.Rgb(109, 40, 217)); bC.Click += (s, e) => PromptInput("H\u1ED9p Th\u1EDDi Gian", "L\u1EDDi nh\u1EAFn...", val => { _prefs.Edit().PutString("time_capsules", _prefs.GetString("time_capsules", "") + $"\n[{DateTime.Now:dd/MM/yyyy}]: {val}").Apply(); });
                var bS = MakeChipBtn("Xem S\u1ED5 Gi\u1ED7 & S\u1ED5 L\u01B0u Ni\u1EC7m", Color.Rgb(255, 247, 237), Color.Rgb(234, 88, 12)); bS.Click += (s, e) => ShowAlert("S\u1ED5 Gi\u1ED7 \u00C2L & L\u01B0u Ni\u1EC7m", "Ng\u00E0y \u00C2m l\u1ECBch:" + _prefs.GetString("lunar_memorials", " (Tr\u1ED1ng)") + "\n\nH\u1ED9p th\u1EDDi gian:" + _prefs.GetString("time_capsules", " (Tr\u1ED1ng)"));
                card.AddView(bGio); card.AddView(bN); card.AddView(bC); card.AddView(bS); _contentBox.AddView(card);
            }
            else if (_settingsPage == 5)
            {
                var card = MakeWhiteCard();
                var logo = new ImageView(this) { LayoutParameters = new LinearLayout.LayoutParams(150, 150) { Gravity = GravityFlags.CenterHorizontal } }; logo.SetImageResource(Resource.Drawable.app_logo); card.AddView(logo);
                var pkg = PackageManager.GetPackageInfo(PackageName, 0);
                var ins = DateTimeOffset.FromUnixTimeMilliseconds(pkg.FirstInstallTime).LocalDateTime;
                var upd = DateTimeOffset.FromUnixTimeMilliseconds(pkg.LastUpdateTime).LocalDateTime;
                AddCenteredText(card, "Qu\u1EA3n L\u00FD L\u1ECBch 2026 Pro", 17, Color.Rgb(15, 23, 42), true);
                AddCenteredText(card, $"Phi\u00EAn b\u1EA3n: {pkg.VersionName}\nC\u00E0i \u0111\u1EB7t: {ins:dd/MM/yyyy HH:mm} \u2022 C\u1EADp nh\u1EADt: {upd:dd/MM/yyyy HH:mm}\n\u00A9 2026 Qu\u1EA3n L\u00FD L\u1ECBch \u2022 B\u1EA3n quy\u1EC1n thu\u1ED9c v\u1EC1 TomK.", 12.5f, Color.Rgb(71, 85, 105), false);
                var bUpd = BuildCartoonUpdateBtn(156, 88);
                ((LinearLayout.LayoutParams)bUpd.LayoutParameters).Gravity = GravityFlags.CenterHorizontal;
                ((LinearLayout.LayoutParams)bUpd.LayoutParameters).TopMargin = 16;
                bUpd.Click += async (s, e) => await CheckAppUpdateAsync(false);
                card.AddView(bUpd);
                _contentBox.AddView(card);
            }
        }

        private async void ShowSmartFoodPicker()
        {
            int h = DateTime.Now.Hour; var w = await WeatherAndSunHelper.FetchWeatherAsync(this);
            string period = h switch { >= 5 and < 10 => "B\u1EEFa S\u00E1ng", >= 10 and < 14 => "B\u1EEFa Tr\u01B0a", >= 14 and < 17 => "B\u1EEFa X\u1EBF", >= 17 and < 21 => "B\u1EEFa T\u1ED1i", _ => "B\u1EEFa Khuya" };
            var pool = h switch
            {
                >= 5 and < 10 => new[] { ("Ph\u1EDF b\u00F2 t\u00E1i n\u1EA1m", "N\u01B0\u1EDBc d\u00F9ng n\u00F3ng \u0111\u00E1nh th\u1EE9c n\u0103ng l\u01B0\u1EE3ng!"), ("B\u00E1nh m\u00EC \u1ED1p la pate", "Nhanh g\u1ECDn, \u0111\u1EE7 \u0111\u1EA1m cho bu\u1ED5i s\u00E1ng!") },
                >= 10 and < 14 => new[] { ("C\u01A1m t\u1EA5m s\u01B0\u1EDDn b\u00EC ch\u1EA3", "Ch\u1EAFc b\u1EE5ng gi\u00FAp chi\u1EC1u l\u00E0m vi\u1EC7c b\u1EC1n s\u1EE9c!"), ("B\u00FAn th\u1ECBt n\u01B0\u1EDBng ch\u1EA3 gi\u00F2", "Thanh m\u00E1t c\u1EF1c d\u1EC5 ch\u1ECBu gi\u1EEFa tr\u01B0a!") },
                >= 14 and < 17 => new[] { ("G\u1ECFi cu\u1ED1n t\u00F4m th\u1ECBt", "X\u1EBF chi\u1EC1u \u0103n nh\u1EB9 nhi\u1EC1u rau xanh!"), ("B\u00E1nh flan caramen", "Ng\u1ECDt d\u1ECBu gi\u00FAp t\u1EC9nh t\u00E1o cu\u1ED1i chi\u1EC1u!") },
                >= 17 and < 21 => new[] { ("Ph\u1EDF g\u00E0 ta l\u00E1 chanh", "Thanh ng\u1ECDt, \u1EA5m b\u1EE5ng d\u1EC5 ng\u1EE7!"), ("Ch\u00E1o g\u00E0 x\u00E9 phay", "Nh\u1EB9 nh\u00E0ng \u1EA5m b\u1EE5ng cho bu\u1ED5i t\u1ED1i!") },
                _ => new[] { ("S\u1EEFa \u1EA5m pha m\u1EADt ong", "D\u1ECBu d\u1EA1 d\u00E0y v\u00E0 ng\u1EE7 s\u00E2u gi\u1EA5c!"), ("Ch\u00E1o tr\u1EAFng h\u1ED9t v\u1ECBt mu\u1ED1i", "Si\u00EAu nh\u1EB9 b\u1EE5ng tr\u01B0\u1EDBc khi ng\u1EE7!") }
            };
            var dlg = new Dialog(this); dlg.RequestWindowFeature((int)WindowFeatures.NoTitle); dlg.Window?.SetBackgroundDrawable(new ColorDrawable(Color.Transparent));
            var box = MakeWhiteCard(); box.SetPadding(34, 30, 34, 30);
            AddCenteredText(box, $"AI G\u1EE3i \u00DD {period} ({DateTime.Now:HH:mm})", 17.5f, Color.Rgb(15, 23, 42), true);
            AddCenteredText(box, $"Th\u1EDDi ti\u1EBFt {w.Temp:0}\u00B0C \u2022 Ph\u00E2n t\u00EDch cho TomK", 11.5f, Color.Rgb(29, 78, 216), true);
            var tvRes = new TextView(this) { Gravity = GravityFlags.Center }; var bgR = new GradientDrawable(); bgR.SetColor(Color.Rgb(255, 247, 237)); bgR.SetCornerRadius(24f); tvRes.Background = bgR; tvRes.SetTextColor(Color.Rgb(234, 88, 12)); tvRes.SetTextSize(Android.Util.ComplexUnitType.Sp, 18); tvRes.SetTypeface(null, TypefaceStyle.Bold); tvRes.SetPadding(20, 26, 20, 26); box.AddView(tvRes);
            var tvWhy = new TextView(this) { Gravity = GravityFlags.Center }; tvWhy.SetTextSize(Android.Util.ComplexUnitType.Sp, 14f); tvWhy.SetTextColor(Color.Rgb(71, 85, 105)); tvWhy.SetPadding(8, 8, 8, 18); box.AddView(tvWhy);
            var btnRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            var bSpin = MakeChipBtn("\u0110\u1ED5i m\u00F3n kh\u00E1c", Color.Rgb(239, 246, 255), Color.Rgb(29, 78, 216)); bSpin.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            var bOk = MakeChipBtn("Ch\u1ED1t \u0111\u01A1n!", Color.Rgb(236, 253, 245), Color.Rgb(5, 150, 105)); bOk.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f); bOk.Click += (s, e) => dlg.Dismiss();
            btnRow.AddView(bSpin); btnRow.AddView(bOk); box.AddView(btnRow);
            var rnd = new Random(); Action spin = () => { bSpin.Enabled = false; tvWhy.Text = "AI \u0111ang ph\u00E2n t\u00EDch..."; for (int s = 0; s < 9; s++) { int cs = s; tvRes.PostDelayed(() => { var p = pool[rnd.Next(pool.Length)]; tvRes.Text = p.Item1; if (cs == 8) { tvWhy.Text = p.Item2; bSpin.Enabled = true; tvRes.PerformHapticFeedback(FeedbackConstants.KeyboardTap); } }, s * 75); } };
            bSpin.Click += (s, e) => spin(); dlg.SetContentView(box); dlg.Window?.SetLayout((int)(Resources.DisplayMetrics.WidthPixels * 0.88), ViewGroup.LayoutParams.WrapContent); dlg.Show(); spin();
        }

        private void DrawFortuneStick()
        {
            var pool = new[] { ("Qu\u1EBB \u0110\u1EA1i C\u00E1t \u2022 S\u1ED1 01", "M\u1ECDi d\u1EF1 \u0111\u1ECBnh h\u00F4m nay \u0111\u1EC1u hanh th\u00F4ng, qu\u00FD nh\u00E2n ph\u00F9 tr\u1EE3!"), ("Qu\u1EBB Th\u01B0\u1EE3ng C\u00E1t \u2022 S\u1ED1 08", "T\u00E0i l\u1ED9c g\u00F5 c\u1EEFa, tinh th\u1EA7n ph\u01A1i ph\u1EDBi, g\u1EB7p nhi\u1EC1u may m\u1EAFn!"), ("Qu\u1EBB Trung C\u00E1t \u2022 S\u1ED1 16", "T\u00E2m t\u0129nh v\u1EA1n s\u1EF1 an, ki\u00EAn tr\u00EC s\u1EBD g\u1EB7t h\u00E1i th\u00E0nh qu\u1EA3 x\u1EE9ng \u0111\u00E1ng!") };
            var dlg = new Dialog(this); dlg.RequestWindowFeature((int)WindowFeatures.NoTitle); dlg.Window?.SetBackgroundDrawable(new ColorDrawable(Color.Transparent));
            var box = MakeWhiteCard(); box.SetPadding(34, 30, 34, 30);
            AddCenteredText(box, "\U0001F38B Gieo Qu\u1EBB X\u0103m Linh \u1EE8ng", 18f, Color.Rgb(15, 23, 42), true);
            var tvTube = new TextView(this) { Text = "\U0001F38B", Gravity = GravityFlags.Center }; tvTube.SetTextSize(Android.Util.ComplexUnitType.Sp, 46); box.AddView(tvTube);
            var tvTitle = new TextView(this) { Gravity = GravityFlags.Center }; var bgT = new GradientDrawable(); bgT.SetColor(Color.Rgb(254, 242, 242)); bgT.SetCornerRadius(24f); tvTitle.Background = bgT; tvTitle.SetTextColor(Color.Rgb(220, 38, 38)); tvTitle.SetTextSize(Android.Util.ComplexUnitType.Sp, 17); tvTitle.SetTypeface(null, TypefaceStyle.Bold); tvTitle.SetPadding(20, 20, 20, 20); box.AddView(tvTitle);
            var tvDesc = new TextView(this) { Gravity = GravityFlags.Center }; tvDesc.SetTextSize(Android.Util.ComplexUnitType.Sp, 13f); tvDesc.SetTextColor(Color.Rgb(51, 65, 85)); tvDesc.SetPadding(8, 10, 8, 18); box.AddView(tvDesc);
            var btnRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            var bAgain = MakeChipBtn("X\u00F3c L\u1EA1i Qu\u1EBB", Color.Rgb(254, 242, 242), Color.Rgb(220, 38, 38)); bAgain.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f);
            var bClose = MakeChipBtn("Nh\u1EADn Qu\u1EBB", Color.Rgb(236, 253, 245), Color.Rgb(5, 150, 105)); bClose.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f); bClose.Click += (s, e) => dlg.Dismiss();
            btnRow.AddView(bAgain); btnRow.AddView(bClose); box.AddView(btnRow);
            var rnd = new Random(); Action shake = () => { bAgain.Enabled = false; tvDesc.Text = "\u0110ang x\u00F3c \u1ED1ng x\u0103m xin qu\u1EBB..."; for (int s = 0; s < 10; s++) { int cs = s; tvTube.PostDelayed(() => { tvTube.Rotation = (cs % 2 == 0) ? -18f : 18f; var p = pool[rnd.Next(pool.Length)]; tvTitle.Text = p.Item1; if (cs == 9) { tvTube.Rotation = 0f; tvDesc.Text = p.Item2; bAgain.Enabled = true; tvTube.PerformHapticFeedback(FeedbackConstants.LongPress); _prefs.Edit().PutString("last_fortune", $"{DateTime.Now:dd/MM}: {p.Item1}").Apply(); } }, s * 75); } };
            bAgain.Click += (s, e) => shake(); dlg.SetContentView(box); dlg.Window?.SetLayout((int)(Resources.DisplayMetrics.WidthPixels * 0.90), ViewGroup.LayoutParams.WrapContent); dlg.Show(); shake();
        }

        private LinearLayout MakeFeatureTile(string icon, string title, string sub, Color accent, Action onClick) { var t = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 6, RightMargin = 6, TopMargin = 6, BottomMargin = 6 } }; var gd = new GradientDrawable(); gd.SetColor(Color.White); gd.SetCornerRadius(28f); gd.SetStroke(2, Color.Rgb(226, 232, 240)); t.Background = gd; t.SetPadding(22, 20, 22, 20); var tvI = new TextView(this) { Text = icon }; tvI.SetTextSize(Android.Util.ComplexUnitType.Sp, 24); var tvT = new TextView(this) { Text = title }; tvT.SetTextSize(Android.Util.ComplexUnitType.Sp, 15.5f); tvT.SetTextColor(Color.Rgb(15, 23, 42)); tvT.SetTypeface(null, TypefaceStyle.Bold); var tvS = new TextView(this) { Text = sub }; tvS.SetTextSize(Android.Util.ComplexUnitType.Sp, 13f); tvS.SetTextColor(accent); tvS.SetTypeface(null, TypefaceStyle.Bold); t.AddView(tvI); t.AddView(tvT); t.AddView(tvS); t.Click += (s, e) => onClick(); return t; }
        private void AddMenuRow(ViewGroup p, string title, string sub, Action onClick) { var r = new LinearLayout(this) { Orientation = Orientation.Horizontal }; r.SetPadding(8, 22, 8, 22); var c = new LinearLayout(this) { Orientation = Orientation.Vertical, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) }; var t1 = new TextView(this) { Text = title }; t1.SetTextSize(Android.Util.ComplexUnitType.Sp, 16f); t1.SetTextColor(Color.Rgb(15, 23, 42)); t1.SetTypeface(null, TypefaceStyle.Bold); var t2 = new TextView(this) { Text = sub }; t2.SetTextSize(Android.Util.ComplexUnitType.Sp, 13f); t2.SetTextColor(Color.Rgb(100, 116, 139)); c.AddView(t1); c.AddView(t2); r.AddView(c); r.Click += (s, e) => onClick(); p.AddView(r); }
        private LinearLayout MakeWhiteCard() { var c = new LinearLayout(this) { Orientation = Orientation.Vertical }; var gd = new GradientDrawable(); gd.SetColor(Color.White); gd.SetCornerRadius(32f); gd.SetStroke(2, Color.Rgb(226, 232, 240)); c.Background = gd; c.SetPadding(26, 24, 26, 24); var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent); lp.SetMargins(0, 10, 0, 14); c.LayoutParameters = lp; return c; }
        private void AddCenteredText(ViewGroup p, string text, float size, Color color, bool bold) { var tv = new TextView(this) { Text = text, Gravity = GravityFlags.Center, LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent) }; tv.SetTextSize(Android.Util.ComplexUnitType.Sp, size); tv.SetTextColor(color); if (bold) tv.SetTypeface(null, TypefaceStyle.Bold); tv.SetPadding(0, 4, 0, 6); p.AddView(tv); }
        private void AddPillBadge(ViewGroup p, string text, Color bg, Color fg) { var tv = new TextView(this) { Text = text, Gravity = GravityFlags.Center }; var gd = new GradientDrawable(); gd.SetColor(bg); gd.SetCornerRadius(24f); tv.Background = gd; tv.SetTextColor(fg); tv.SetTextSize(Android.Util.ComplexUnitType.Sp, 15f); tv.SetTypeface(null, TypefaceStyle.Bold); tv.SetPadding(24, 12, 24, 12); var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent); lp.SetMargins(0, 8, 0, 8); tv.LayoutParameters = lp; p.AddView(tv); }
        private TextView MakeChipBtn(string text, Color bg, Color fg) { var tv = new TextView(this) { Text = text, Gravity = GravityFlags.Center }; var gd = new GradientDrawable(); gd.SetColor(bg); gd.SetCornerRadius(20f); gd.SetStroke(2, Color.Rgb(226, 232, 240)); tv.Background = gd; tv.SetTextColor(fg); tv.SetTextSize(Android.Util.ComplexUnitType.Sp, 13.5f); tv.SetTypeface(null, TypefaceStyle.Bold); tv.SetPadding(18, 14, 18, 14); var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent); lp.SetMargins(6, 6, 6, 6); tv.LayoutParameters = lp; return tv; }
        private void AddSlider(ViewGroup p, string label, int cur, int max, Action<int> onVal) { var tv = new TextView(this) { Text = label }; tv.SetTextSize(Android.Util.ComplexUnitType.Sp, 14f); tv.SetTextColor(Color.Rgb(51, 65, 85)); tv.SetPadding(0, 12, 0, 4); p.AddView(tv); var sb = new SeekBar(this) { Max = max, Progress = Math.Clamp(cur, 0, max) }; sb.StopTrackingTouch += (s, e) => onVal(sb.Progress); p.AddView(sb); }
        private void AddToggle(ViewGroup p, string label, string key, bool def) { var sw = new Switch(this) { Text = label, Checked = _prefs.GetBoolean(key, def) }; sw.SetTextColor(Color.Rgb(30, 41, 59)); sw.SetPadding(4, 14, 4, 14); sw.CheckedChange += (s, e) => { _prefs.Edit().PutBoolean(key, e.IsChecked).Apply(); FridayWidgetProvider.RefreshAll(this, false); }; p.AddView(sw); }
        private void ShowAlert(string title, string msg) => new AlertDialog.Builder(this).SetTitle(title).SetMessage(msg).SetPositiveButton("\u0110\u00F3ng", (s, e) => { }).Show();
        private void PromptInput(string title, string hint, Action<string> onOk) { var et = new EditText(this) { Hint = hint }; new AlertDialog.Builder(this).SetTitle(title).SetView(et).SetPositiveButton("L\u01B0u", (s, e) => { if (!string.IsNullOrWhiteSpace(et.Text)) onOk(et.Text.Trim()); }).SetNegativeButton("H\u1EE7y", (s, e) => { }).Show(); }

        private class ModernBackCallback : Java.Lang.Object, Android.Window.IOnBackInvokedCallback { readonly Action _a; public ModernBackCallback(Action a) => _a = a; public void OnBackInvoked() => _a(); }
        public override void OnBackPressed()
        {
            if (_currentTab == 2 && _settingsPage > 0) { _settingsPage = 0; RenderScreen(); return; }
            if (_currentTab != 0) { _currentTab = 0; _settingsPage = 0; RenderScreen(); return; }
            MoveTaskToBack(true);
        }

        public override bool OnKeyDown(Keycode keyCode, KeyEvent e)
        {
            if (keyCode == Keycode.Back) { OnBackPressed(); return true; }
            return base.OnKeyDown(keyCode, e);
        }
    }
}
