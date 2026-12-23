using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Android.Content;
using Android.Graphics;

namespace LichHay
{
    public static class ChibiBitmapHelper
    {
        private static readonly ConcurrentDictionary<string, Bitmap> Cache = new ConcurrentDictionary<string, Bitmap>();

        public static void ClearCache()
        {
            foreach (var kv in Cache) try { kv.Value?.Dispose(); } catch { }
            Cache.Clear();
        }

        public static Bitmap GetChibi(Context ctx, string drawableName, int cols, int rows, int index)
        {
            string key = $"{drawableName}_{cols}x{rows}_{index}";
            if (Cache.TryGetValue(key, out var cached) && cached != null && !cached.IsRecycled) return cached;

            int resId = ctx.Resources.GetIdentifier(drawableName, "drawable", ctx.PackageName);
            if (resId == 0) resId = Resource.Drawable.app_logo;

            var opts = new BitmapFactory.Options { InSampleSize = 2 };
            using var raw = BitmapFactory.DecodeResource(ctx.Resources, resId, opts);
            if (raw == null) return null;

            int cw = raw.Width / Math.Max(1, cols);
            int ch = raw.Height / Math.Max(1, rows);
            int col = index % Math.Max(1, cols);
            int row = Math.Min(rows - 1, index / Math.Max(1, cols));

            int padX = cols > 1 ? cw / 20 : 0; int sx = Math.Max(0, col * cw - padX); int sw = Math.Min(raw.Width - sx, cw + padX * 2); using var cell = Bitmap.CreateBitmap(raw, sx, row * ch, sw, ch);
            using var clean = RemoveWhiteBorder(cell);
            using var trimmed = AutoTrim(clean);

            float sc = 240f / Math.Max(1, Math.Max(trimmed.Width, trimmed.Height));
            var finalBmp = Bitmap.CreateScaledBitmap(trimmed, Math.Max(1, (int)(trimmed.Width * sc)), Math.Max(1, (int)(trimmed.Height * sc)), true);
            Cache[key] = finalBmp;
            return finalBmp;
        }

        private static Bitmap RemoveWhiteBorder(Bitmap src)
        {
            int w = src.Width, h = src.Height;
            int[] px = new int[w * h];
            src.GetPixels(px, 0, w, 0, 0, w, h);
            bool[] vis = new bool[w * h];
            var q = new Queue<int>();

            void TryPush(int x, int y)
            {
                if (x < 0 || x >= w || y < 0 || y >= h) return;
                int i = y * w + x;
                if (vis[i]) return;
                int c = px[i];
                int a = (c >> 24) & 0xFF, r = (c >> 16) & 0xFF, g = (c >> 8) & 0xFF, b = c & 0xFF;
                if (a < 20 || (r > 232 && g > 232 && b > 232)) { vis[i] = true; px[i] = 0; q.Enqueue(i); }
            }

            for (int x = 0; x < w; x++) { TryPush(x, 0); TryPush(x, h - 1); }
            for (int y = 0; y < h; y++) { TryPush(0, y); TryPush(w - 1, y); }

            while (q.Count > 0)
            {
                int cur = q.Dequeue();
                int cx = cur % w, cy = cur / w;
                TryPush(cx + 1, cy); TryPush(cx - 1, cy); TryPush(cx, cy + 1); TryPush(cx, cy - 1);
            }

            var outBmp = Bitmap.CreateBitmap(w, h, Bitmap.Config.Argb8888);
            outBmp.SetPixels(px, 0, w, 0, 0, w, h);
            return outBmp;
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