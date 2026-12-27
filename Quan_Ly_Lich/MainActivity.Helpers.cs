using System;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.Views;
using Android.Widget;

namespace QuanLyLich
{
    public partial class MainActivity
    {
        private LinearLayout MakeActionPairRow()
        {
            var row = new LinearLayout(this) { Orientation = Orientation.Horizontal }; row.SetPadding(0, 8, 0, 8);
            var bApp = MakeChipBtn("\u2705 \u00C1p d\u1EE5ng t\u1EA5t c\u1EA3", Color.Rgb(236, 253, 245), Color.Rgb(5, 150, 105));
            bApp.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { RightMargin = 6 };
            bApp.Click += (s, e) => { FridayWidgetProvider.RefreshAll(this, false); RenderScreen(); Toast.MakeText(this, "\u0110\u00E3 \u00E1p d\u1EE5ng!", ToastLength.Short)?.Show(); };

            var bRst = MakeChipBtn("\u21BA Kh\u00F4i ph\u1EE5c to\u00E0n b\u1ED9", Color.Rgb(254, 242, 242), Color.Rgb(220, 38, 38));
            bRst.LayoutParameters = new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f) { LeftMargin = 6 };
            bRst.Click += (s, e) => {
                _prefs.Edit().PutInt("bg_color", Color.White).PutInt("bg_alpha", 175).PutFloat("bg_radius", 88f).PutFloat("clock_size", 38f).PutFloat("sub_size", 13f)
                    .PutInt("col_clock", Color.Rgb(15, 23, 42)).PutInt("col_sec", Color.Rgb(220, 38, 38)).PutInt("col_quote", Color.Rgb(30, 64, 175)).PutInt("col_date", Color.Rgb(15, 23, 42)).PutBoolean("show_seconds", true).Apply();
                FridayWidgetProvider.RefreshAll(this, false); RenderScreen();
                Toast.MakeText(this, "\u0110\u00E3 kh\u00F4i ph\u1EE5c!", ToastLength.Short)?.Show();
            };
            row.AddView(bApp); row.AddView(bRst); return row;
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
    }
}

