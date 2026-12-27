using System;
using System.Globalization;

namespace QuanLyLich
{
    public static class LunarCalendarHelper
    {
        private static readonly ChineseLunisolarCalendar Cal = new ChineseLunisolarCalendar();
        private static readonly string[] Can = { "Gi\u00E1p", "\u1EA4t", "B\u00EDnh", "\u0110inh", "M\u1EADu", "K\u1EF7", "Canh", "T\u00E2n", "Nh\u00E2m", "Qu\u00FD" };
        private static readonly string[] Chi = { "T\u00FD", "S\u1EEDu", "D\u1EA7n", "M\u00E3o", "Th\u00ECn", "T\u1EF5", "Ng\u1ECD", "M\u00F9i", "Th\u00E2n", "D\u1EADu", "Tu\u1EA5t", "H\u1EE3i" };

        public static (int Day, int Month, int Year, bool IsLeap) SolarToLunar(DateTime dt)
        {
            try
            {
                int y = Cal.GetYear(dt), m = Cal.GetMonth(dt), d = Cal.GetDayOfMonth(dt), leap = Cal.GetLeapMonth(y);
                bool isLeap = false;
                if (leap > 0) { if (m == leap) { isLeap = true; m--; } else if (m > leap) m--; }
                return (d, m, y, isLeap);
            }
            catch { return (dt.Day, dt.Month, dt.Year, false); }
        }

        public static string GetCanChiYear(int lunarYear) => $"{Can[(lunarYear + 6) % 10]} {Chi[(lunarYear + 8) % 12]}";

        public static string GetCanChiDay(DateTime dt)
        {
            int jd = (int)(dt.Date - new DateTime(1900, 1, 31)).TotalDays + 40;
            return $"{Can[jd % 10]} {Chi[jd % 12]}";
        }

        public static string GetHoangDaoHours(DateTime dt)
        {
            int jd = (int)(dt.Date - new DateTime(1900, 1, 31)).TotalDays + 40;
            return (jd % 6) switch
            {
                0 => "T\u00FD (23-1h), S\u1EEDu (1-3h), Th\u00ECn (7-9h), T\u1EF5 (9-11h), M\u00F9i (13-15h), Tu\u1EA5t (19-21h)",
                1 => "D\u1EA7n (3-5h), M\u00E3o (5-7h), T\u1EF5 (9-11h), Th\u00E2n (15-17h), Tu\u1EA5t (19-21h), H\u1EE3i (21-23h)",
                2 => "T\u00FD (23-1h), S\u1EEDu (1-3h), M\u00E3o (5-7h), Ng\u1ECD (11-13h), Th\u00E2n (15-17h), D\u1EADu (17-19h)",
                3 => "D\u1EA7n (3-5h), Th\u00ECn (7-9h), T\u1EF5 (9-11h), Th\u00E2n (15-17h), D\u1EADu (17-19h), H\u1EE3i (21-23h)",
                4 => "T\u00FD (23-1h), D\u1EA7n (3-5h), M\u00E3o (5-7h), Ng\u1ECD (11-13h), M\u00F9i (13-15h), D\u1EADu (17-19h)",
                _ => "S\u1EEDu (1-3h), Th\u00ECn (7-9h), Ng\u1ECD (11-13h), M\u00F9i (13-15h), Tu\u1EA5t (19-21h), H\u1EE3i (21-23h)"
            };
        }

        public static string GetTietKhi(DateTime dt) => (dt.Month, dt.Day) switch
        {
            (1, < 6) => "\u0110\u00F4ng Ch\u00ED", (1, < 20) => "Ti\u1EC3u H\u00E0n", (1, >= 20) => "\u0110\u1EA1i H\u00E0n",
            (2, < 4) => "\u0110\u1EA1i H\u00E0n", (2, < 19) => "L\u1EADp Xu\u00E2n", (2, >= 19) => "V\u0169 Th\u1EE7y",
            (3, < 6) => "V\u0169 Th\u1EE7y", (3, < 21) => "Kinh Tr\u1EADp", (3, >= 21) => "Xu\u00E2n Ph\u00E2n",
            (4, < 5) => "Xu\u00E2n Ph\u00E2n", (4, < 20) => "Thanh Minh", (4, >= 20) => "C\u1ED1c V\u0169",
            (5, < 6) => "C\u1ED1c V\u0169", (5, < 21) => "L\u1EADp H\u1EA1", (5, >= 21) => "Ti\u1EC3u M\u00E3n",
            (6, < 6) => "Ti\u1EC3u M\u00E3n", (6, < 21) => "Mang Ch\u1EE7ng", (6, >= 21) => "H\u1EA1 Ch\u00ED",
            (7, < 7) => "H\u1EA1 Ch\u00ED", (7, < 23) => "Ti\u1EC3u Th\u1EED", (7, >= 23) => "\u0110\u1EA1i Th\u1EED",
            (8, < 8) => "\u0110\u1EA1i Th\u1EED", (8, < 23) => "L\u1EADp Thu", (8, >= 23) => "X\u1EED Th\u1EED",
            (9, < 8) => "X\u1EED Th\u1EED", (9, < 23) => "B\u1EA1ch L\u1ED9", (9, >= 23) => "Thu Ph\u00E2n",
            (10, < 8) => "Thu Ph\u00E2n", (10, < 23) => "H\u00E0n L\u1ED9", (10, >= 23) => "S\u01B0\u01A1ng Gi\u00E1ng",
            (11, < 7) => "S\u01B0\u01A1ng Gi\u00E1ng", (11, < 22) => "L\u1EADp \u0110\u00F4ng", (11, >= 22) => "Ti\u1EC3u Tuy\u1EBFt",
            (12, < 7) => "Ti\u1EC3u Tuy\u1EBFt", (12, < 22) => "\u0110\u1EA1i Tuy\u1EBFt", _ => "\u0110\u00F4ng Ch\u00ED"
        };
    }
}