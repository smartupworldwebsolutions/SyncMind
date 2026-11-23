using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;

namespace OmniAIHub
{
    public static class StoreAssetGenerator
    {
        public static void GenerateAll(string assetsDir)
        {
            Directory.CreateDirectory(assetsDir);

            CreateSquareBadge(Path.Combine(assetsDir, "Square44x44Logo.png"), 44, "OH");
            CreateSquareBadge(Path.Combine(assetsDir, "Square71x71Logo.png"), 71, "OH");
            CreateSquareBadge(Path.Combine(assetsDir, "Square150x150Logo.png"), 150, "OH");
            CreateSquareBadge(Path.Combine(assetsDir, "Square310x310Logo.png"), 310, "OH");
            CreateSquareBadge(Path.Combine(assetsDir, "StoreLogo.png"), 50, "OH");
            CreateWideTile(Path.Combine(assetsDir, "Wide310x150Logo.png"), 310, 150, "OmniAI Hub");
        }

        private static void CreateSquareBadge(string path, int size, string label)
        {
            using var bmp = new Bitmap(size, size);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            var rect = new Rectangle(0, 0, size, size);
            using var brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(20, 26, 40),
                Color.FromArgb(14, 72, 132),
                LinearGradientMode.ForwardDiagonal);
            g.FillRectangle(brush, rect);

            int pad = Math.Max(2, size / 10);
            using var ringPen = new Pen(Color.FromArgb(96, 192, 255), Math.Max(1.5f, size / 24f));
            g.DrawEllipse(ringPen, pad, pad, size - pad * 2, size - pad * 2);

            float fontSize = Math.Max(8f, size * 0.30f);
            using var font = new Font("Segoe UI", fontSize, FontStyle.Bold, GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(label, font, textBrush, new RectangleF(0, 0, size, size), sf);

            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }

        private static void CreateWideTile(string path, int width, int height, string title)
        {
            using var bmp = new Bitmap(width, height);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            var rect = new Rectangle(0, 0, width, height);
            using var brush = new LinearGradientBrush(
                rect,
                Color.FromArgb(20, 26, 40),
                Color.FromArgb(14, 72, 132),
                LinearGradientMode.Horizontal);
            g.FillRectangle(brush, rect);

            using var font = new Font("Segoe UI", 34f, FontStyle.Bold, GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(title, font, textBrush, new RectangleF(0, 0, width, height), sf);

            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
    }
}
