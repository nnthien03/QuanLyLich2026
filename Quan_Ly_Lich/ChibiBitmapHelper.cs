using System;
using System.Collections.Concurrent;
using Android.Content;
using Android.Graphics;

namespace QuanLyLich
{
    public static class ChibiBitmapHelper
    {
        private static readonly ConcurrentDictionary<string, Bitmap> Cache = new ConcurrentDictionary<string, Bitmap>();

        public static void ClearCache()
        {
            foreach (var kv in Cache)
                try { kv.Value?.Dispose(); } catch { }
            Cache.Clear();
        }

        public static Bitmap GetChibi(Context ctx, string drawableName, int cols = 1, int rows = 1, int index = 0)
        {
            string key = $"{drawableName}_{cols}x{rows}_{index}";
            if (Cache.TryGetValue(key, out var cached) && cached != null && !cached.IsRecycled) return cached;

            int resId = ctx.Resources.GetIdentifier(drawableName, "drawable", ctx.PackageName);
            if (resId == 0) resId = Resource.Drawable.app_logo;

            using var raw = BitmapFactory.DecodeResource(ctx.Resources, resId, new BitmapFactory.Options { InSampleSize = 1 });
            if (raw == null) return null;

            Bitmap working = raw;
            bool needDisposeWorking = false;
            if (cols > 1 || rows > 1)
            {
                int cw = raw.Width / Math.Max(1, cols), ch = raw.Height / Math.Max(1, rows);
                int col = index % Math.Max(1, cols), row = Math.Min(rows - 1, index / Math.Max(1, cols));
                working = Bitmap.CreateBitmap(raw, col * cw, row * ch, cw, ch);
                needDisposeWorking = true;
            }

            using var trimmed = AutoTrim(working);
            if (needDisposeWorking) working.Dispose();

            float sc = 360f / Math.Max(1, Math.Max(trimmed.Width, trimmed.Height));
            var finalBmp = Bitmap.CreateScaledBitmap(trimmed, Math.Max(1, (int)(trimmed.Width * sc)), Math.Max(1, (int)(trimmed.Height * sc)), true);
            Cache[key] = finalBmp;
            return finalBmp;
        }

        private static Bitmap AutoTrim(Bitmap src)
        {
            int w = src.Width, h = src.Height, minX = w, minY = h, maxX = 0, maxY = 0;
            int[] px = new int[w * h];
            src.GetPixels(px, 0, w, 0, 0, w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (((px[y * w + x] >> 24) & 0xFF) > 25)
                    {
                        if (x < minX) minX = x; if (x > maxX) maxX = x;
                        if (y < minY) minY = y; if (y > maxY) maxY = y;
                    }
            if (maxX <= minX || maxY <= minY) return Bitmap.CreateBitmap(src);
            return Bitmap.CreateBitmap(src, minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
