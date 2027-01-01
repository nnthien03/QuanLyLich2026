using System;
using System.Collections.Generic;
using Android.Content;
using Android.Graphics;

namespace QuanLyLich
{
    public class TimeSlot
    {
        public int Hour { get; set; }
        public int Minute { get; set; }
        public string Title { get; set; }
        public string DrawableName { get; set; }
        public TimeSlot(int h, int m, string t, string d) { Hour = h; Minute = m; Title = t; DrawableName = d; }
    }

    public static class QuanGiaData
    {
        public static readonly List<TimeSlot> Slots = new List<TimeSlot>
        {
            new TimeSlot(6, 0, "Th\u1EE9c d\u1EADy", "gio_0600_thuc_day"),
            new TimeSlot(6, 30, "\u0102n s\u00E1ng & C\u00E0 ph\u00EA", "gio_0600_thuc_day"),
            new TimeSlot(7, 0, "Chu\u1EA9n b\u1ECB \u0111i l\u00E0m", "gio_0700_chuan_bi"),
            new TimeSlot(7, 30, "B\u1EAFt \u0111\u1EA7u \u0111i", "gio_0730_di_lam"),
            new TimeSlot(8, 0, "V\u00E0o l\u00E0m", "gio_0800_vao_lam"),
            new TimeSlot(9, 15, "T\u1EADp trung", "gio_1345_ca_chieu"),
            new TimeSlot(10, 30, "\u0110i ch\u1ECDn c\u01A1m", "gio_1030_chon_com"),
            new TimeSlot(11, 50, "R\u1EEDa tay", "gio_1150_rua_tay"),
            new TimeSlot(12, 0, "\u0102n c\u01A1m", "gio_1200_an_com"),
            new TimeSlot(12, 15, "Chu\u1EA9n b\u1ECB ng\u1EE7 tr\u01B0a", "gio_1215_chuan_bi_ngu_trua"),
            new TimeSlot(12, 30, "Ng\u1EE7 tr\u01B0a", "gio_1230_ngu_trua"),
            new TimeSlot(13, 15, "D\u1EADy chi\u1EC1u", "gio_1315_day_chieu"),
            new TimeSlot(13, 45, "L\u00E0m ca chi\u1EC1u", "gio_1345_ca_chieu"),
            new TimeSlot(15, 15, "T\u0103ng t\u1ED1c chi\u1EC1u", "gio_1515_tang_toc"),
            new TimeSlot(17, 0, "Chu\u1EA9n b\u1ECB v\u1EC1", "gio_1700_chuan_bi_ve"),
            new TimeSlot(17, 30, "Tan ca", "gio_1730_tan_ca"),
            new TimeSlot(17, 40, "V\u1EC1 t\u1EDBi nh\u00E0", "gio_1740_ve_nha"),
            new TimeSlot(18, 0, "T\u1EAFm r\u1EEDa & \u0102n c\u01A1m t\u1ED1i", "gio_1800_an_toi"),
            new TimeSlot(18, 30, "Ngh\u1EC9 ng\u01A1i", "gio_1830_nghi_ngoi"),
            new TimeSlot(20, 30, "Th\u01B0 gi\u00E3n t\u1ED1i", "gio_2030_thu_gian"),
            new TimeSlot(22, 0, "\u0110i ng\u1EE7", "gio_2200_di_ngu")
        };

        public static int GetCurrentSlotIndex(DateTime now)
        {
            int curMin = now.Hour * 60 + now.Minute, chosen = Slots.Count - 1;
            for (int i = 0; i < Slots.Count; i++) if (curMin >= Slots[i].Hour * 60 + Slots[i].Minute) chosen = i;
            return chosen;
        }

        public static string DetectEvent(DateTime now, (int Day, int Month, int Year, bool IsLeap) lunar)
        {
            if (now.Month == 1 && now.Day == 1) return "TET_DUONG";
            if (now.Month == 1 && now.Day == 28) return "SN_TOMK";
            if (lunar.Month == 1 && lunar.Day >= 1 && lunar.Day <= 3) return "TET_AM";
            if (lunar.Month == 12 && lunar.Day == 23) return "ONG_TAO";
            if (lunar.Month == 12 && (lunar.Day == 29 || lunar.Day == 30)) return "GIAO_THUA";
            if (now.Month == 2 && now.Day == 14) return "VALENTINE";
            if (now.Month == 2 && now.Day == 27) return "THAY_THUOC";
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
            return "";
        }

        public static string GetParticleForEvent(string ev) => ev switch
        {
            "TET_AM" or "GIAO_THUA" => "HOA_MAI",
            "NOEL" => "TUYET",
            "TRUNG_THU" => "DEN_LONG",
            "SN_TOMK" or "TET_DUONG" => "PHAO_GIAY",
            _ => ""
        };

        public static Bitmap GetEventChibi(Context ctx, string ev)
        {
            string name = ev switch
            {
                "TET_DUONG" => "le_tet_duong",
                "SN_TOMK" => "le_sinh_nhat",
                "VALENTINE" => "le_valentine",
                "LE_8_3" or "LE_20_10" => "le_phu_nu",
                "THIEU_NHI" => "le_thieu_nhi",
                "LE_20_11" => "le_sinh_nhat_alt",
                "THAY_THUOC" => "gio_0915_tap_trung",
                "TET_AM" => "le_tet_nguyen_dan",
                "ONG_TAO" => "le_ong_tao",
                "GIO_TO" => "le_gio_to",
                "VU_LAN" => "le_vu_lan",
                "TRUNG_THU" => (DateTime.Now.Hour % 2 == 0 ? "le_trung_thu" : "le_nha_giao"),
                "GIAO_THUA" => "le_giao_thua",
                "NOEL" => "le_noel",
                "HALLOWEEN" => "le_halloween",
                "QUOC_KHANH" => "le_quoc_khanh",
                "LE_30_4" or "LE_1_5" => (DateTime.Now.Hour % 2 == 0 ? "le_30_4" : "le_co_do_alt"),
                "GIO_AM_LICH" => "le_gio_am_lich",
                _ => "le_sinh_nhat_alt"
            };
            return ChibiBitmapHelper.GetChibi(ctx, name);
        }

        public static (Bitmap Image, string Category, string EventName, string ParticleType) ResolveState(
            Context ctx, DateTime now, int batteryPct, bool isCharging, int forcedSlotIdx = -1, string forcedEvent = "")
        {
            var lunar = LunarCalendarHelper.SolarToLunar(now);
            var prefs = ctx.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private);
            string evCode = !string.IsNullOrEmpty(forcedEvent) ? forcedEvent : DetectEvent(now, lunar);

            if (string.IsNullOrEmpty(evCode))
            {
                string lunarNotes = prefs.GetString("lunar_memorials", "");
                string keyToday = $"{lunar.Day}/{lunar.Month}";
                if (!string.IsNullOrEmpty(lunarNotes) && lunarNotes.Contains(keyToday)) evCode = "GIO_AM_LICH";
            }

            string particle = GetParticleForEvent(evCode);
            bool isTopHour = (now.Minute < 5) || !string.IsNullOrEmpty(forcedEvent);

            if (forcedSlotIdx < 0 && string.IsNullOrEmpty(forcedEvent))
            {
                if (isCharging && batteryPct >= 100) return (ChibiBitmapHelper.GetChibi(ctx, "pin_day_100"), "FULL_BAT", "Pin \u0111\u1EA7y", particle); if (isCharging) return (ChibiBitmapHelper.GetChibi(ctx, "pin_dang_sac"), "CHARGING", "\u0110ang s\u1EA1c", particle); if (batteryPct <= 20) return (ChibiBitmapHelper.GetChibi(ctx, "pin_yeu"), "LOW_BAT", "Pin y\u1EBFu", "");
            }
            if (!string.IsNullOrEmpty(evCode) && isTopHour) return (GetEventChibi(ctx, evCode), evCode, evCode, particle);
            if ((lunar.Day == 1 || lunar.Day == 15) && isTopHour && forcedSlotIdx < 0) return (ChibiBitmapHelper.GetChibi(ctx, "ngay_ram"), "NGAY_RAM", "Ng\u00E0y R\u1EB1m", particle);

            int slotIdx = forcedSlotIdx >= 0 ? forcedSlotIdx : GetCurrentSlotIndex(now);
            var slot = Slots[slotIdx];
            bool isHolidayOff = evCode is "TET_DUONG" or "TET_AM" or "GIAO_THUA" or "GIO_TO" or "LE_30_4" or "LE_1_5" or "QUOC_KHANH";
            bool isRestDay = (isHolidayOff || (prefs.GetBoolean("sunday_rest", true) && now.DayOfWeek == DayOfWeek.Sunday)) && slotIdx >= 2 && slotIdx <= 16 && forcedSlotIdx < 0;
            if (isHolidayOff && slotIdx >= 2 && slotIdx <= 16 && forcedSlotIdx < 0)
                return (GetEventChibi(ctx, evCode), evCode, "Ngh\u1EC9 L\u1EC5", particle);
            if (isRestDay)
            {
                string sunDrw = (now.Hour % 2 == 0) ? "chu_nhat" : "cn_chill_1";
                return (ChibiBitmapHelper.GetChibi(ctx, sunDrw), "SUNDAY_REST", "Ngh\u1EC9 Ch\u1EE7 Nh\u1EADt", particle);
            }
            return (ChibiBitmapHelper.GetChibi(ctx, slot.DrawableName), $"SLOT_{slotIdx}", slot.Title, particle);
        }

        public static string GetQuote(Context ctx, string category, DateTime now, int quoteOffset = 0)
        {
            string key = category == "NGAY_RAM" ? (LunarCalendarHelper.SolarToLunar(now).Day == 15 ? "RAM_15" : "MUNG_1") : category;
            if (!QuanGiaQuotes.Bank.TryGetValue(key, out var list) || list == null || list.Length == 0)
                list = QuanGiaQuotes.Bank["SLOT_0"];
            int qIdx = Math.Abs(((now.Hour * 60 + now.Minute) / 5) + quoteOffset) % list.Length;
            string userName = ctx?.GetSharedPreferences("QuanGiaPrefs", FileCreationMode.Private)?.GetString("user_name", "TomK");
            if (string.IsNullOrWhiteSpace(userName)) userName = "TomK";
            string raw = list[qIdx].Replace("TomK", userName.Trim()).Trim();
            if (raw.Length > 0) raw = char.ToUpper(raw[0], new System.Globalization.CultureInfo("vi-VN")) + raw.Substring(1);
            return raw;
        }
    }
}

