using System;
using System.Collections.Generic;
using Android.Content;
using Android.Graphics;

namespace LichHay
{
    public class TimeSlot
    {
        public int Hour { get; set; }
        public int Minute { get; set; }
        public string Title { get; set; }
        public string GridName { get; set; }
        public int Cols { get; set; }
        public int Rows { get; set; }
        public int CellIdx { get; set; }
        public TimeSlot(int h, int m, string t, string g, int c, int r, int idx) { Hour = h; Minute = m; Title = t; GridName = g; Cols = c; Rows = r; CellIdx = idx; }
    }

    public static class QuanGiaData
    {
        public static readonly List<TimeSlot> Slots = new List<TimeSlot>
        {
            new TimeSlot(6, 0, "Th\u1EE9c d\u1EADy", "grid_ngay_1", 3, 2, 0),
            new TimeSlot(6, 30, "C\u1EAFm s\u1EA1c pin", "grid_ngay_1", 3, 2, 1),
            new TimeSlot(7, 0, "Chu\u1EA9n b\u1ECB \u0111i l\u00E0m", "grid_ngay_1", 3, 2, 2),
            new TimeSlot(7, 30, "B\u1EAFt \u0111\u1EA7u \u0111i", "di_lam", 1, 1, 0),
            new TimeSlot(8, 0, "V\u00E0o l\u00E0m", "grid_ngay_1", 3, 2, 3),
            new TimeSlot(9, 15, "T\u1EADp trung", "grid_ngay_1", 3, 2, 4),
            new TimeSlot(10, 30, "\u0110i ch\u1ECDn c\u01A1m", "grid_ngay_1", 3, 2, 5),
            new TimeSlot(11, 50, "R\u1EEDa tay", "grid_ngay_2", 3, 2, 0),
            new TimeSlot(12, 0, "\u0102n c\u01A1m", "grid_ngay_2", 3, 2, 1),
            new TimeSlot(12, 15, "Chu\u1EA9n b\u1ECB ng\u1EE7 tr\u01B0a", "grid_ngay_2", 3, 2, 2),
            new TimeSlot(12, 30, "Ng\u1EE7 tr\u01B0a", "grid_ngay_2", 3, 2, 3),
            new TimeSlot(13, 15, "D\u1EADy chi\u1EC1u", "grid_ngay_2", 3, 2, 4),
            new TimeSlot(13, 45, "L\u00E0m ca chi\u1EC1u", "grid_ngay_2", 3, 2, 5),
            new TimeSlot(15, 15, "T\u0103ng t\u1ED1c chi\u1EC1u", "grid_ngay_3", 3, 2, 0),
            new TimeSlot(17, 0, "Chu\u1EA9n b\u1ECB v\u1EC1", "grid_ngay_3", 3, 2, 1),
            new TimeSlot(17, 30, "Tan ca", "grid_ngay_3", 3, 2, 2),
            new TimeSlot(17, 40, "V\u1EC1 t\u1EDBi nh\u00E0", "grid_ngay_3", 3, 2, 3),
            new TimeSlot(18, 0, "T\u1EAFm r\u1EEDa & \u0102n c\u01A1m t\u1ED1i", "grid_ngay_4", 3, 2, 0),
            new TimeSlot(18, 30, "Ngh\u1EC9 ng\u01A1i", "grid_ngay_4", 3, 2, 2),
            new TimeSlot(20, 30, "Th\u01B0 gi\u00E3n t\u1ED1i", "grid_ngay_5", 3, 2, 0),
            new TimeSlot(22, 0, "\u0110i ng\u1EE7", "grid_ngay_5", 3, 2, 3)
        };

        public static int GetCurrentSlotIndex(DateTime now)
        {
            int curMin = now.Hour * 60 + now.Minute, chosen = Slots.Count - 1;
            for (int i = 0; i < Slots.Count; i++) if (curMin >= Slots[i].Hour * 60 + Slots[i].Minute) chosen = i;
            return chosen;
        }
        public static string DetectEvent(DateTime now, (int Day, int Month, int Year, bool IsLeap) lunar)
        {
            if (now.Month == 1 && now.Day == 28) return "SN_TOMK";
            if (lunar.Month == 1 && lunar.Day >= 1 && lunar.Day <= 3) return "TET_AM";
            if (lunar.Month == 12 && lunar.Day == 23) return "ONG_TAO";
            if (now.Month == 2 && now.Day == 14) return "VALENTINE";
            if (now.Month == 3 && now.Day == 8) return "LE_8_3";
            if (lunar.Month == 3 && lunar.Day == 10) return "GIO_TO";
            if (now.Month == 4 && now.Day == 30) return "LE_30_4";
            if (now.Month == 5 && now.Day == 1) return "LE_1_5";
            if (now.Month == 6 && now.Day == 1) return "THIEU_NHI";
            if (lunar.Month == 7 && lunar.Day == 15) return "VU_LAN";
            if (lunar.Month == 8 && lunar.Day == 15) return "TRUNG_THU";
            if (now.Month == 9 && now.Day == 2) return "QUOC_KHANH";
            if (now.Month == 10 && now.Day == 20) return "LE_20_10";
            if (now.Month == 10 && now.Day == 31) return "HALLOWEEN";
            if (now.Month == 11 && now.Day == 20) return "LE_20_11";
            if (now.Month == 12 && (now.Day == 24 || now.Day == 25)) return "NOEL";
            if (now.Month == 12 && now.Day == 31) return "GIAO_THUA";
            return "";
        }

        public static string GetParticleForEvent(string ev) => ev switch { "TET_AM" or "GIAO_THUA" => "HOA_MAI", "NOEL" => "TUYET", "TRUNG_THU" => "DEN_LONG", "SN_TOMK" => "PHAO_GIAY", _ => "" };

        public static Bitmap GetEventChibi(Context ctx, string ev) => ev switch
        {
            "SN_TOMK" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_1", 3, 2, 0),
            "VALENTINE" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_1", 3, 2, 1),
            "LE_8_3" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_1", 3, 2, 2),
            "THIEU_NHI" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_1", 3, 2, 3),
            "LE_20_10" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_1", 3, 2, 4),
            "LE_20_11" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_1", 3, 2, 5),
            "TET_AM" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_2", 3, 2, 0),
            "ONG_TAO" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_2", 3, 2, 1),
            "GIO_TO" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_2", 3, 2, 2),
            "VU_LAN" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_2", 3, 2, 3),
            "TRUNG_THU" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_2", 3, 2, 4),
            "GIAO_THUA" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_2", 3, 2, 5),
            "NOEL" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_3", 3, 2, 0),
            "HALLOWEEN" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_3", 3, 2, 1),
            "QUOC_KHANH" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_3", 3, 2, 2),
            "LE_30_4" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_3", 3, 2, 3),
            "LE_1_5" => ChibiBitmapHelper.GetChibi(ctx, "grid_le_3", 3, 2, 4),
            _ => ChibiBitmapHelper.GetChibi(ctx, "grid_le_du_phong", 3, 2, 0)
        };

        public static (Bitmap Image, string Category, string EventName, string ParticleType) ResolveState(
            Context ctx, DateTime now, int batteryPct, bool isCharging, int forcedSlotIdx = -1, string forcedEvent = "")
        {
            var lunar = LunarCalendarHelper.SolarToLunar(now);
            string evCode = !string.IsNullOrEmpty(forcedEvent) ? forcedEvent : DetectEvent(now, lunar);
            string particle = GetParticleForEvent(evCode);
            bool isTopHour = (now.Minute < 5) || !string.IsNullOrEmpty(forcedEvent);

            if (forcedSlotIdx < 0 && string.IsNullOrEmpty(forcedEvent))
            {
                if (isCharging) return (ChibiBitmapHelper.GetChibi(ctx, "grid_trang_thai", 3, 2, 1), "CHARGING", "?ang s?c", particle);
                if (batteryPct < 15) return (ChibiBitmapHelper.GetChibi(ctx, "grid_trang_thai", 3, 2, 0), "LOW_BAT", "Pin y?u", "");
                if (batteryPct >= 100 && now.Minute < 5) return (ChibiBitmapHelper.GetChibi(ctx, "grid_trang_thai", 3, 2, 2), "FULL_BAT", "Pin ??y", particle);
            }
            if (!string.IsNullOrEmpty(evCode) && isTopHour) return (GetEventChibi(ctx, evCode), evCode, evCode, particle);
            if ((lunar.Day == 1 || lunar.Day == 15) && isTopHour && forcedSlotIdx < 0) return (ChibiBitmapHelper.GetChibi(ctx, "ngay_ram", 1, 1, 0), "NGAY_RAM", "Ng?y R?m", particle);

            int slotIdx = forcedSlotIdx >= 0 ? forcedSlotIdx : GetCurrentSlotIndex(now);
            var slot = Slots[slotIdx];
            var prefs = ctx.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
            string cat = (prefs.GetBoolean("sunday_rest", true) && now.DayOfWeek == DayOfWeek.Sunday && slotIdx >= 3 && slotIdx <= 15) ? "SUNDAY_REST" : $"SLOT_{slotIdx}";
            return (ChibiBitmapHelper.GetChibi(ctx, slot.GridName, slot.Cols, slot.Rows, slot.CellIdx), cat, slot.Title, particle);
        }

        public static string GetQuote(string category, DateTime now, int quoteOffset = 0)
        {
            string[] list = category switch
            {
                "CHARGING" => new[] { "Đang sạc nhanh 90W, nghỉ tay một chút nhé!", "N?p ??y n?ng l??ng cho c? m?y v? TomK!" },
                "LOW_BAT" => new[] { "Pin sắp cạn rồi, cắm sạc ngay kẻo tắt nguồn!" },
                "FULL_BAT" => new[] { "Pin đã đầy 100%, rút sạc thôi nào!" },
                "NGAY_RAM" => now.Day == 15 || LunarCalendarHelper.SolarToLunar(now).Day == 15
                    ? new[] { "H?m nay R?m 15 ?L, ch?c TomK b?nh an!", "Ng?y R?m tr?ng tr?n, v?n s? vi?n m?n!" }
                    : new[] { "M?ng 1 ??u th?ng, ch?c TomK c? th?ng may m?n!", "M?ng 1 s?m mai, v?n s? t?t l?nh g? c?a!" },
                "SUNDAY_REST" => new[] { "Ch? Nh?t th?nh th?i, t?n h??ng cu?i tu?n tr?n v?n nh?!" },
                "SN_TOMK" => new[] { "Ch?c m?ng sinh nh?t TomK 28/01! Tu?i m?i r?c r?!" },
                _ when category.StartsWith("SLOT_") => new[] { "Quản Gia Nhí luôn đồng hành cùng TomK từng phút giây!", "Giữ tinh thần thoải mái và uống đủ nước nhé!", "Một ngày suôn sẻ và tràn đầy năng lượng tích cực!" },
                _ => new[] { "Quản Gia Nhí gửi ngàn lời chúc tốt đẹp nhất đến bạn hôm nay!" }
            };
            int idx = (((now.Hour * 60 + now.Minute) / 5) + quoteOffset) % list.Length;
            return list[idx];
        }
    }
}