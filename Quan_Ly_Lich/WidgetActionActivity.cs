using Android.App;
using Android.Content;
using Android.OS;

namespace QuanLyLich
{
    [Activity(Name = "com.tomk.quanlylich2026.WidgetActionActivity", Exported = true, TaskAffinity = "", ExcludeFromRecents = true, NoHistory = true, Theme = "@android:style/Theme.NoDisplay")]
    public class WidgetActionActivity : Activity
    {
        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            string act = Intent?.Data?.LastPathSegment ?? Intent?.GetStringExtra("act") ?? "";
            var prefs = GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);

            if (act == "FLIP")
            {
                bool next = !prefs.GetBoolean("show_face_two", false);
                prefs.Edit().PutBoolean("show_face_two", next).Commit();
                FridayWidgetProvider.RefreshAll(ApplicationContext, false);
            }
            else if (act == "QUOTE")
            {
                int off = prefs.GetInt("quote_offset", 0) + 1;
                prefs.Edit().PutInt("quote_offset", off).Commit();
                FridayWidgetProvider.RefreshAll(ApplicationContext, false);
            }
            else if (act == "CLOCK")
            {
                bool opened = false;
                string[] pkgs = { "com.sec.android.app.clockpackage", "com.android.deskclock", "com.google.android.deskclock" };
                foreach (var p in pkgs)
                {
                    try { var i = PackageManager?.GetLaunchIntentForPackage(p); if (i != null) { i.AddFlags(ActivityFlags.NewTask); StartActivity(i); opened = true; break; } } catch { }
                }
                if (!opened) { try { var i = new Intent(Android.Provider.AlarmClock.ActionShowAlarms); i.AddFlags(ActivityFlags.NewTask); StartActivity(i); } catch { } }
            }
            else if (act == "APP")
            {
                var i = new Intent(ApplicationContext, typeof(MainActivity));
                i.AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
                StartActivity(i);
            }
            Finish();
        }
    }
}