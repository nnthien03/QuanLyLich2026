using System;
using Android.App;
using Android.Content;
using Android.Runtime;

namespace QuanLyLich
{
    [Application]
    public class QuanGiaApp : Application
    {
        private static PowerInstantReceiver _powerReceiver;

        public QuanGiaApp(IntPtr handle, JniHandleOwnership transfer) : base(handle, transfer) { }

        public override void OnCreate()
        {
            base.OnCreate();
            RegisterPowerReceiver(this);
            PowerWatchJobService.Schedule(this);
        }

        public static void RegisterPowerReceiver(Context ctx)
        {
            if (_powerReceiver != null) return;
            try
            {
                _powerReceiver = new PowerInstantReceiver();
                var filter = new IntentFilter();
                filter.AddAction(Intent.ActionPowerConnected);
                filter.AddAction(Intent.ActionPowerDisconnected);
                filter.AddAction(Intent.ActionScreenOn);
                ctx.ApplicationContext.RegisterReceiver(_powerReceiver, filter);
            }
            catch { }
        }

        private class PowerInstantReceiver : BroadcastReceiver
        {
            public override void OnReceive(Context context, Intent intent)
            {
                FridayWidgetProvider.RefreshAll(context, false);
                FridayWidgetProvider.ScheduleExactNextMinute(context);
            }
        }
    }
}
