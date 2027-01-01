using System;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;

namespace QuanLyLich
{
    public partial class MainActivity
    {
        public static Typeface ResolveFont(int id) => id switch
        {
            1 => Typeface.Create("sans-serif", TypefaceStyle.Bold),
            2 => Typeface.Create("sans-serif-light", TypefaceStyle.Normal),
            3 => Typeface.Create("serif", TypefaceStyle.Bold),
            4 => Typeface.Create("monospace", TypefaceStyle.Bold),
            _ => Typeface.DefaultBold
        };

        private LinearLayout MakeActionPairRow()
        {
            var row = new LinearLayout(this) { Orientation = Orientation.Horizontal }; row.SetPadding(0, 12, 0, 8);
            var bApp = MakeChipBtn("\u2705 \u00C1p d\u1EE5ng cho t\u1EA5t c\u1EA3", Color.Rgb(236, 253, 245), Color.Rgb(5, 150, 105));
            bApp.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { RightMargin = 8 };
            bApp.Click += (s, e) => { FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); Toast.MakeText(this, "\u0110\u00E3 \u00E1p d\u1EE5ng cho c\u1EA3 2 m\u1EB7t!", ToastLength.Short)?.Show(); };

            var bRst = MakeChipBtn("\u21BA Kh\u00F4i ph\u1EE5c", Color.Rgb(254, 242, 242), Color.Rgb(220, 38, 38));
            bRst.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 8 };
            bRst.Click += (s, e) => {
                _prefs.Edit().PutInt("bg_color", Color.White).PutInt("bg_alpha", 175).PutFloat("bg_radius", 88f).PutFloat("clock_size", 38f).PutFloat("sub_size", 13f)
                    .PutInt("col_clock", Color.Rgb(15, 23, 42)).PutInt("col_sec", Color.Rgb(220, 38, 38)).PutInt("col_quote", Color.Rgb(30, 64, 175)).PutInt("col_date", Color.Rgb(15, 23, 42))
                    .PutInt("col_f2_alert", Color.Rgb(30, 41, 59)).PutInt("col_f2_sun", Color.Rgb(51, 65, 85))
                    .PutInt("font_clock", 0).PutInt("font_sec", 0).PutInt("font_quote", 0).PutInt("font_date", 0).PutInt("font_f2_alert", 0).PutInt("font_f2_sun", 0)
                    .PutBoolean("show_seconds", true).Apply();
                FridayWidgetProvider.RefreshAll(this, false); RenderScreen();
                Toast.MakeText(this, "\u0110\u00E3 kh\u00F4i ph\u1EE5c m\u1EB7c \u0111\u1ECBnh!", ToastLength.Short)?.Show();
            };
            row.AddView(bApp); row.AddView(bRst); return row;
        }

        private void AddFontPickerRow(ViewGroup p, string fontKey)
        {
            var row = new HorizontalScrollView(this) { HorizontalScrollBarEnabled = false };
            var inner = new LinearLayout(this) { Orientation = Orientation.Horizontal }; inner.SetPadding(0, 2, 0, 10);
            int curF = _prefs.GetInt(fontKey, 0);
            string[] fNames = { "H\u1EC7 th\u1ED1ng", "\u0110\u1EADm hi\u1EC7n \u0111\u1EA1i", "Thanh m\u1EA3nh", "C\u1ED5 \u0111i\u1EC3n Serif", "K\u1EF9 thu\u1EADt Mono" };
            for (int i = 0; i < fNames.Length; i++)
            {
                int cap = i; bool act = curF == cap;
                var chip = new TextView(this) { Text = fNames[i], Gravity = GravityFlags.Center };
                chip.SetTextSize(Android.Util.ComplexUnitType.Sp, 11.5f);
                chip.SetTypeface(ResolveFont(cap), act ? TypefaceStyle.Bold : TypefaceStyle.Normal);
                chip.SetTextColor(act ? Color.White : Color.Rgb(51, 65, 85));
                chip.SetPadding(20, 10, 20, 10);
                var g = new GradientDrawable(); g.SetColor(act ? Color.Rgb(37, 99, 235) : Color.Rgb(241, 245, 249)); g.SetCornerRadius(16f);
                chip.Background = g;
                var lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { RightMargin = 10 };
                chip.Click += (s, e) => { _prefs.Edit().PutInt(fontKey, cap).Apply(); RenderScreen(); };
                inner.AddView(chip, lp);
            }
            row.AddView(inner); p.AddView(row);
        }

        private void AddColorPickerRow(ViewGroup p, string title, string prefKey, int defCol, int[] palette)
        {
            var hdr = new LinearLayout(this) { Orientation = Orientation.Horizontal }; hdr.SetPadding(0, 14, 0, 6);
            var tv = new TextView(this) { Text = title, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) }; tv.SetTextSize(Android.Util.ComplexUnitType.Sp, 13.5f); tv.SetTextColor(Color.Rgb(30, 41, 59)); tv.SetTypeface(null, TypefaceStyle.Bold);
            var bRst = new TextView(this) { Text = "\u21BA Kh\u00F4i ph\u1EE5c" }; bRst.SetTextSize(Android.Util.ComplexUnitType.Sp, 12f); bRst.SetTextColor(Color.Rgb(220, 38, 38)); bRst.SetTypeface(null, TypefaceStyle.Bold);
            bRst.Click += (s, e) => { _prefs.Edit().PutInt(prefKey, defCol).Apply(); RenderScreen(); };
            hdr.AddView(tv); hdr.AddView(bRst); p.AddView(hdr);

            var row = new LinearLayout(this) { Orientation = Orientation.Horizontal }; row.SetPadding(0, 2, 0, 8);
            int cur = _prefs.GetInt(prefKey, defCol);
            foreach (var c in palette)
            {
                var dot = new View(this) { LayoutParameters = new LinearLayout.LayoutParams(68, 68) { RightMargin = 14 } };
                var gd = new GradientDrawable(); gd.SetShape(ShapeType.Oval); if (c == -999999) { gd.SetOrientation(GradientDrawable.Orientation.LeftRight); gd.SetColors(new int[] { Color.Rgb(186, 230, 253), Color.Rgb(253, 230, 138) }); } else gd.SetColor(new Color(c));
                gd.SetStroke(cur == c ? 7 : 3, cur == c ? Color.Rgb(37, 99, 235) : Color.Rgb(203, 213, 225));
                dot.Background = gd;
                int cap = c;
                dot.Click += (s, e) => { _prefs.Edit().PutInt(prefKey, cap).Apply(); RenderScreen(); };
                row.AddView(dot);
            }
            p.AddView(row);
        }

        private void AddSliderWithReset(ViewGroup p, string label, int cur, int max, int defVal, Action<int> onVal)
        {
            var hdr = new LinearLayout(this) { Orientation = Orientation.Horizontal }; hdr.SetPadding(0, 12, 0, 4);
            var tv = new TextView(this) { Text = label, LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) }; tv.SetTextSize(Android.Util.ComplexUnitType.Sp, 13.5f); tv.SetTextColor(Color.Rgb(30, 41, 59)); tv.SetTypeface(null, TypefaceStyle.Bold);
            var bRst = new TextView(this) { Text = "\u21BA Kh\u00F4i ph\u1EE5c" }; bRst.SetTextSize(Android.Util.ComplexUnitType.Sp, 12f); bRst.SetTextColor(Color.Rgb(220, 38, 38)); bRst.SetTypeface(null, TypefaceStyle.Bold);
            hdr.AddView(tv); hdr.AddView(bRst); p.AddView(hdr);

            var sb = new SeekBar(this) { Max = max, Progress = Math.Clamp(cur, 0, max) };
            sb.StopTrackingTouch += (s, e) => { onVal(sb.Progress); RenderScreen(); };
            bRst.Click += (s, e) => { sb.Progress = defVal; onVal(defVal); RenderScreen(); };
            p.AddView(sb);
        }
    
        protected ImageView BuildCartoonUpdateBtn(int widthDp, int heightDp)
        {
            float d = Resources.DisplayMetrics.Density;
            int w = (int)(widthDp * d), h = (int)(heightDp * d);
            var bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            using var c = new Canvas(bmp);
            using var paint = new Paint(PaintFlags.AntiAlias);
            var brown = Color.Rgb(93, 50, 25);
            float pad = 4f * d, topOff = h * 0.28f, r = 14f * d;

            paint.SetStyle(Paint.Style.Fill); paint.Color = brown;
            c.DrawRoundRect(new RectF(pad, topOff + 4f * d, w - pad, h - pad), r, r, paint);
            paint.Color = Color.Rgb(255, 196, 107);
            c.DrawRoundRect(new RectF(pad, topOff, w - pad, h - pad - 4f * d), r, r, paint);

            c.Save();
            var clipP = new Path();
            clipP.AddRoundRect(new RectF(pad, topOff, w - pad, h - pad - 4f * d), r, r, Path.Direction.Cw);
            c.ClipPath(clipP);
            paint.Color = Color.Rgb(224, 90, 43);
            c.DrawRect(pad, topOff + (h - topOff - pad - 4f * d) * 0.48f, w - pad, h - pad - 4f * d, paint);
            c.Restore();

            paint.SetStyle(Paint.Style.Stroke); paint.StrokeWidth = 3f * d; paint.Color = brown;
            c.DrawRoundRect(new RectF(pad, topOff, w - pad, h - pad - 4f * d), r, r, paint);

            paint.SetStyle(Paint.Style.Fill); paint.Color = Color.White;
            paint.TextAlign = Paint.Align.Center; paint.SetTypeface(Typeface.DefaultBold);
            paint.TextSize = (h - topOff) * 0.36f;
            c.DrawText("UPDATE", w * 0.5f, h - pad - 8f * d, paint);

            float gx = w * 0.34f, gy = h * 0.31f, rOut = h * 0.25f, rIn = h * 0.19f;
            for (int i = 0; i < 8; i++)
            {
                double ang = i * Math.PI / 4.0;
                c.Save(); c.Translate(gx, gy); c.Rotate((float)(ang * 180.0 / Math.PI));
                paint.SetStyle(Paint.Style.Fill); paint.Color = Color.Rgb(72, 169, 230);
                c.DrawRoundRect(new RectF(-rOut * 0.24f, -rOut * 1.15f, rOut * 0.24f, -rIn * 0.85f), 2f * d, 2f * d, paint);
                paint.SetStyle(Paint.Style.Stroke); paint.StrokeWidth = 2.2f * d; paint.Color = brown;
                c.DrawRoundRect(new RectF(-rOut * 0.24f, -rOut * 1.15f, rOut * 0.24f, -rIn * 0.85f), 2f * d, 2f * d, paint);
                c.Restore();
            }
            paint.SetStyle(Paint.Style.Fill); paint.Color = Color.Rgb(72, 169, 230); c.DrawCircle(gx, gy, rIn, paint);
            paint.SetStyle(Paint.Style.Stroke); paint.StrokeWidth = 2.5f * d; paint.Color = brown; c.DrawCircle(gx, gy, rIn, paint);
            paint.SetStyle(Paint.Style.Fill); paint.Color = Color.Rgb(149, 206, 56); c.DrawCircle(gx, gy, rIn * 0.72f, paint);
            paint.Color = Color.White; c.DrawCircle(gx, gy, rIn * 0.34f, paint);
            paint.SetStyle(Paint.Style.Stroke); paint.Color = brown; c.DrawCircle(gx, gy, rIn * 0.34f, paint);

            float vx = w * 0.68f, vy = h * 0.35f, vs = h * 0.17f;
            Path MakeV(float dy) {
                var pth = new Path();
                pth.MoveTo(vx - vs, vy - vs * 0.5f + dy); pth.LineTo(vx, vy + vs * 0.55f + dy); pth.LineTo(vx + vs, vy - vs * 0.5f + dy);
                pth.LineTo(vx + vs * 0.65f, vy - vs * 0.85f + dy); pth.LineTo(vx, vy - vs * 0.15f + dy); pth.LineTo(vx - vs * 0.65f, vy - vs * 0.85f + dy);
                pth.Close(); return pth;
            }
            var vBot = MakeV(vs * 0.65f); var vTop = MakeV(0);
            paint.SetStyle(Paint.Style.Fill); paint.Color = Color.White; c.DrawPath(vBot, paint);
            paint.SetStyle(Paint.Style.Stroke); paint.StrokeWidth = 2.5f * d; paint.Color = brown; c.DrawPath(vBot, paint);
            paint.SetStyle(Paint.Style.Fill); paint.Color = Color.Rgb(149, 206, 56); c.DrawPath(vTop, paint);
            paint.SetStyle(Paint.Style.Stroke); paint.Color = brown; c.DrawPath(vTop, paint);

            var iv = new ImageView(this) { LayoutParameters = new LinearLayout.LayoutParams(w, h) };
            iv.SetImageBitmap(bmp);
            return iv;
        }

        private static bool _updateDialogOpen = false;
        protected void ShowPrettyUpdateDialog(string title, string badge, string msg, bool isNew, System.Action onUpdate)
        {
            RunOnUiThread(() => {
            if (_updateDialogOpen || IsFinishing || IsDestroyed) return;
            _updateDialogOpen = true;
            var d = new Android.App.AlertDialog.Builder(this).Create();
            d.DismissEvent += (s, e) => _updateDialogOpen = false;
            d.SetCancelable(true);

            var card = new LinearLayout(this) { Orientation = Orientation.Vertical };
            card.SetPadding(48, 44, 48, 40);
            var bg = new GradientDrawable();
            bg.SetColor(Color.White);
            bg.SetCornerRadius(36f);
            bg.SetStroke(4, isNew ? Color.Rgb(245, 158, 11) : Color.Rgb(16, 185, 129));
            card.Background = bg;

            var tvBadge = new TextView(this) { Text = badge, Gravity = GravityFlags.Center };
            tvBadge.SetTextSize(Android.Util.ComplexUnitType.Sp, 12f);
            tvBadge.SetTypeface(null, TypefaceStyle.Bold);
            tvBadge.SetTextColor(isNew ? Color.Rgb(180, 83, 9) : Color.Rgb(4, 120, 87));
            var badgeBg = new GradientDrawable();
            badgeBg.SetColor(isNew ? Color.Rgb(254, 243, 199) : Color.Rgb(209, 250, 229));
            badgeBg.SetCornerRadius(99f);
            tvBadge.Background = badgeBg;
            tvBadge.SetPadding(28, 10, 28, 10);
            var lpB = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.WrapContent, ViewGroup.LayoutParams.WrapContent) { Gravity = GravityFlags.CenterHorizontal, BottomMargin = 20 };
            card.AddView(tvBadge, lpB);

            AddCenteredText(card, title, 19f, Color.Rgb(15, 23, 42), true);
            var tvMsg = new TextView(this) { Text = msg, Gravity = GravityFlags.Center };
            tvMsg.SetTextSize(Android.Util.ComplexUnitType.Sp, 14f);
            tvMsg.SetTextColor(Color.Rgb(71, 85, 105));
            tvMsg.SetLineSpacing(6f, 1.1f);
            tvMsg.SetPadding(8, 16, 8, 32);
            card.AddView(tvMsg);

            TextView MakeDlgBtn(string t, Color bgC, Color fgC)
            {
                var b = new TextView(this) { Text = t, Gravity = GravityFlags.Center, Clickable = true };
                b.SetTextSize(Android.Util.ComplexUnitType.Sp, 14f);
                b.SetTypeface(null, TypefaceStyle.Bold);
                b.SetTextColor(fgC);
                b.SetPadding(16, 26, 16, 26);
                var g = new GradientDrawable(); g.SetColor(bgC); g.SetCornerRadius(24f);
                b.Background = g;
                return b;
            }

            var row = new LinearLayout(this) { Orientation = Orientation.Horizontal };
            if (isNew && onUpdate != null)
            {
                var btnLater = MakeDlgBtn("\u0110\u1EC3 sau", Color.Rgb(241, 245, 249), Color.Rgb(71, 85, 105));
                btnLater.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { RightMargin = 12 };
                btnLater.Click += (s, e) => d.Dismiss();
                var btnGo = MakeDlgBtn("\uD83D\uDE80 C\u1EADp nh\u1EADt ngay", Color.Rgb(234, 88, 12), Color.White);
                btnGo.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1.35f);
                btnGo.Click += (s, e) => { d.Dismiss(); onUpdate(); };
                row.AddView(btnLater); row.AddView(btnGo);
            }
            else
            {
                var btnOk = MakeDlgBtn("\u2728 Tuy\u1EC7t v\u1EDDi", Color.Rgb(16, 185, 129), Color.White);
                btnOk.LayoutParameters = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MatchParent, ViewGroup.LayoutParams.WrapContent);
                btnOk.Click += (s, e) => d.Dismiss();
                row.AddView(btnOk);
            }
            card.AddView(row);
            d.SetView(card);
            d.Window?.SetBackgroundDrawable(new Android.Graphics.Drawables.ColorDrawable(Color.Transparent));
            d.Show();
            });
        }

        public static (bool isRed, string title, string theme) GetDayHolidayInfo(DateTime dt, (int Day, int Month, int Year, bool IsLeap) lu)
        {
            if (lu.Month == 1 && lu.Day >= 1 && lu.Day <= 3) return (true, $"\U0001F33C M\u00D9NG {lu.Day} T\u1EBET NGUY\u00CAN \u0110\u00C1N", "TET");
            if (lu.Month == 12 && lu.Day == 23) return (true, "\U0001F41F \u00D4NG C\u00D4NG \u00D4NG T\u00C1O", "TET");
            if (lu.Month == 12 && lu.Day >= 29) return (true, "\U0001F386 \u0110\u00CAM GIAO TH\u1EEAA", "TET");
            if (lu.Month == 8 && lu.Day == 15) return (true, "\U0001F315 T\u1EBET TRUNG THU (R\u1EB0M TH\u00C1NG 8)", "RAM");
            if (lu.Month == 3 && lu.Day == 10) return (true, "\U0001F3DB GI\u1ED6 T\u1ED4 H\u00D9NG V\u01AF\u01A0NG (10/3 \u00C2L)", "LE_DO");
            if (dt.Month == 1 && dt.Day == 1) return (true, "\U0001F386 T\u1EBET D\u01AF\u01A0NG L\u1ECACH (01/01)", "LE_DO");
            if (dt.Month == 2 && dt.Day == 14) return (true, "\U0001F496 L\u1EC4 T\u00CCNH NH\u00C2N (14/02)", "HONG");
            if (dt.Month == 2 && dt.Day == 27) return (true, "\U0001FA7A NG\u00C0Y TH\u1EA6Y THU\u1ED0C VI\u1EC6T NAM", "LE_DO");
            if (dt.Month == 3 && dt.Day == 8) return (true, "\U0001F339 QU\u1ED0C T\u1EBE PH\u1EE4 N\u1EEE (08/03)", "HONG");
            if (dt.Month == 4 && dt.Day == 30) return (true, "\U0001F1FB\U0001F1F3 GI\u1EA2I PH\u00D3NG MI\u1EC0N NAM (30/04)", "LE_DO");
            if (dt.Month == 5 && dt.Day == 1) return (true, "\U0001F389 QU\u1ED0C T\u1EBE LAO \u0110\u1ED8NG (01/05)", "LE_DO");
            if (dt.Month == 9 && dt.Day == 2) return (true, "\U0001F1FB\U0001F1F3 QU\u1ED0C KH\u00C1NH VI\u1EC6T NAM (02/09)", "LE_DO");
            if (dt.Month == 10 && dt.Day == 20) return (true, "\U0001F490 NG\u00C0Y PH\u1EE4 N\u1EEE VI\u1EC6T NAM (20/10)", "HONG");
            if (dt.Month == 11 && dt.Day == 24) return (true, "\U0001F3EE NG\u00C0Y V\u0102N H\u00D3A VI\u1EC6T NAM (24/11)", "LE_DO");
            if (dt.Month == 11 && dt.Day == 20) return (true, "\U0001F393 NG\u00C0Y NH\u00C0 GI\u00C1O VI\u1EC6T NAM (20/11)", "HONG");
            if (dt.Month == 12 && dt.Day == 25) return (true, "\U0001F384 L\u1EC4 GI\u00C1NG SINH (NOEL)", "NOEL");
            if (lu.Day == 15) return (true, $"\U0001F315 NG\u00C0Y R\u1EB0M TH\u00C1NG {lu.Month}", "RAM");
            if (lu.Day == 1) return (true, $"\U0001F311 M\u00D9NG 1 TH\u00C1NG {lu.Month} \u00C2M L\u1ECACH", "MUNG1");
            return (dt.DayOfWeek == DayOfWeek.Sunday, "", "NORMAL");
        }

        private BitmapDrawable DrawBlocThemeBg(string theme)
        {
            int w = 640, h = 520;
            var bmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            using var c = new Canvas(bmp);
            int c1 = Color.White, c2 = Color.White;
            if (theme == "TET") { c1 = Color.Rgb(255, 251, 235); c2 = Color.Rgb(254, 243, 199); }
            else if (theme == "RAM") { c1 = Color.Rgb(238, 242, 255); c2 = Color.Rgb(224, 231, 255); }
            else if (theme == "MUNG1") { c1 = Color.Rgb(255, 241, 242); c2 = Color.Rgb(254, 249, 195); }
            else if (theme == "LE_DO") { c1 = Color.Rgb(254, 242, 242); c2 = Color.Rgb(254, 243, 199); }
            else if (theme == "HONG") { c1 = Color.Rgb(253, 242, 248); c2 = Color.Rgb(252, 231, 243); }
            else if (theme == "NOEL") { c1 = Color.Rgb(240, 253, 244); c2 = Color.Rgb(254, 242, 242); }
            using var bgP = new Paint(PaintFlags.AntiAlias);
            bgP.SetShader(new LinearGradient(0, 0, w, h, c1, c2, Shader.TileMode.Clamp));
            c.DrawRoundRect(new RectF(0, 0, w, h), 32f, 32f, bgP);

            void DrawMai(float fx, float fy, float r)
            {
                using var pet = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(165, 250, 204, 21) };
                for (int i = 0; i < 5; i++) { double a = i * 2 * Math.PI / 5 - Math.PI / 2; c.DrawCircle(fx + (float)(r * Math.Cos(a)), fy + (float)(r * Math.Sin(a)), r * 0.62f, pet); }
                using var mid = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(190, 220, 38, 38) }; c.DrawCircle(fx, fy, r * 0.32f, mid);
            }
            if (theme == "TET" || theme == "MUNG1")
            {
                using var br = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(90, 120, 53, 15), StrokeWidth = 5f };
                c.DrawLine(0, 140, 145, 75, br); c.DrawLine(w, 160, w - 140, 90, br);
                DrawMai(65, 110, 18f); DrawMai(135, 78, 15f); DrawMai(95, 155, 13f);
                DrawMai(w - 75, 125, 18f); DrawMai(w - 135, 92, 14f);
            }
            else if (theme == "RAM")
            {
                using var halo = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(65, 250, 204, 21) }; c.DrawCircle(w - 95, 115, 58f, halo);
                using var moon = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(170, 253, 224, 71) }; c.DrawCircle(w - 95, 115, 36f, moon);
                using var cl = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(140, 255, 255, 255) };
                c.DrawCircle(w - 130, 142, 18f, cl); c.DrawCircle(w - 108, 145, 22f, cl); c.DrawCircle(w - 82, 144, 17f, cl);
                c.DrawCircle(85, 120, 16f, cl); c.DrawCircle(108, 122, 20f, cl);
            }
            else if (theme == "LE_DO")
            {
                using var star = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(110, 245, 158, 11), StrokeWidth = 3.5f };
                foreach (var pt in new[] { (80f, 115f), (w - 85f, 120f) })
                {
                    for (int k = 0; k < 8; k++) { double a = k * Math.PI / 4; c.DrawLine(pt.Item1 + (float)(10 * Math.Cos(a)), pt.Item2 + (float)(10 * Math.Sin(a)), pt.Item1 + (float)(28 * Math.Cos(a)), pt.Item2 + (float)(28 * Math.Sin(a)), star); }
                }
            }
            else if (theme == "HONG")
            {
                using var pk = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(110, 244, 114, 182) };
                c.DrawCircle(78, 115, 16f, pk); c.DrawCircle(108, 142, 12f, pk); c.DrawCircle(w - 80, 118, 16f, pk); c.DrawCircle(w - 112, 145, 12f, pk);
            }
            else if (theme == "NOEL")
            {
                using var sn = new Paint(PaintFlags.AntiAlias) { Color = Color.Argb(160, 147, 197, 253), StrokeWidth = 3f };
                foreach (var pt in new[] { (82f, 118f), (w - 84f, 122f) })
                {
                    for (int k = 0; k < 6; k++) { double a = k * Math.PI / 3; c.DrawLine(pt.Item1 - (float)(20 * Math.Cos(a)), pt.Item2 - (float)(20 * Math.Sin(a)), pt.Item1 + (float)(20 * Math.Cos(a)), pt.Item2 + (float)(20 * Math.Sin(a)), sn); }
                }
            }
            return new BitmapDrawable(Resources, bmp);
        }
    }
}
