using System;
using Android.Content;
using Android.Media;
using Android.Service.QuickSettings;
using Android.Speech.Tts;

namespace LichHay
{
    public class QuanGiaVoiceService : Java.Lang.Object, TextToSpeech.IOnInitListener
    {
        private static TextToSpeech _tts;
        private static string _pendingText;
        private static bool _forcePlay;

        public static void SpeakNow(Context ctx, string text, bool force = false)
        {
            var prefs = ctx.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
            if (!force && !prefs.GetBoolean("voice_enabled", true)) return;

            var now = DateTime.Now;
            if (!force && ((now.Hour == 12 && now.Minute >= 15) || (now.Hour == 13 && now.Minute < 15) || now.Hour >= 22 || now.Hour < 6)) return;

            if (!force && prefs.GetBoolean("voice_headset_only", false))
            {
                var am = (AudioManager)ctx.GetSystemService(Context.AudioService);
                var outs = am?.GetDevices(GetDevicesTargets.Outputs);
                bool hasHeadset = false;
                if (outs != null) foreach (var d in outs) if (d.Type == AudioDeviceType.BluetoothA2dp || d.Type == AudioDeviceType.WiredHeadset || d.Type == AudioDeviceType.WiredHeadphones || d.Type == AudioDeviceType.UsbHeadset) hasHeadset = true;
                if (!hasHeadset) return;
            }

            _pendingText = text;
            _forcePlay = force;
            if (_tts == null) _tts = new TextToSpeech(ctx.ApplicationContext, new QuanGiaVoiceService());
            else SpeakInternal();
        }

        public void OnInit(OperationResult status)
        {
            if (status == OperationResult.Success && _tts != null)
            {
                _tts.SetLanguage(new Java.Util.Locale("vi", "VN"));
                SpeakInternal();
            }
        }

        private static void SpeakInternal()
        {
            if (_tts != null && !string.IsNullOrEmpty(_pendingText))
            {
                _tts.Speak(_pendingText, QueueMode.Flush, null, "QGN_TTS");
                _pendingText = null;
            }
        }
    }

    [Service(Name = "com.tomk.quangianhi2026.QuanGiaQuickTileService", Exported = true, Icon = "@drawable/app_logo", Label = "Qu?n Gia Nh?", Permission = "android.permission.BIND_QUICK_SETTINGS_TILE")]
    public class QuanGiaQuickTileService : TileService
    {
        public override void OnClick()
        {
            base.OnClick();
            var prefs = GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
            bool next = !prefs.GetBoolean("voice_enabled", true);
            prefs.Edit().PutBoolean("voice_enabled", next).Apply();
            if (QsTile != null) { QsTile.State = next ? TileState.Active : TileState.Inactive; QsTile.UpdateTile(); }
        }
    }
}