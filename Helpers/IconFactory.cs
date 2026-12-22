using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace ElektronikKelepceTakip.Helpers
{
    // Windows'un yerleşik ikon yazı tipinden ikon ve logo üretir
    public static class IconFactory
    {
        public const char Lock = '\uE72E';
        public const char Contact = '\uE77B';
        public const char Shield = '\uEA18';
        public const char HeartFill = '\uEB52';
        public const char Eye = '\uE7B3';
        public const char EyeHidden = '\uED1A';
        public const char Info = '\uE946';
        public const char Building = '\uE825';
        public const char SignIn = '\uE72A';
        public const char MapPin = '\uE707';
        public const char People = '\uE716';
        public const char Document = '\uE8A5';
        public const char Location = '\uE81D';
        public const char List = '\uEA37';
        public const char Chart = '\uE9D2';
        public const char Settings = '\uE713';
        public const char Add = '\uE710';
        public const char Edit = '\uE70F';
        public const char Delete = '\uE74D';
        public const char Download = '\uE896';
        public const char Refresh = '\uE72C';
        public const char Bell = '\uEA8F';
        public const char Sparkle = '\uE945';
        public const char Close = '\uE8BB';
        public const char Minimize = '\uE921';
        public const char Play = '\uE768';
        public const char Pause = '\uE769';
        public const char Demo = '\uE7FC';

        // Windows 11'de "Segoe Fluent Icons", Windows 10'da "Segoe MDL2 Assets" bulunur
        private static readonly string IconFontName =
            FontFamily.Families.Any(f => f.Name == "Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";

        public static Bitmap Glyph(char glyph, int size, Color color)
        {
            var bitmap = new Bitmap(size, size);
            using var g = Graphics.FromImage(bitmap);
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            DrawGlyph(g, glyph, new RectangleF(0, 0, size, size), size * 0.8f, color);
            return bitmap;
        }

        public static Bitmap Logo(int size)
        {
            var bitmap = new Bitmap(size, size);
            using var g = Graphics.FromImage(bitmap);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // Lacivert, köşeleri yuvarlatılmış kare
            using (var path = RoundedRect(new RectangleF(0, 0, size - 1, size - 1), size * 0.25f))
            using (var brush = new SolidBrush(Color.FromArgb(12, 68, 124)))
                g.FillPath(brush, path);

            // İçinde kalkan ve kalp
            var light = Color.FromArgb(181, 212, 244);
            var area = new RectangleF(0, 0, size, size);
            DrawGlyph(g, Shield, area, size * 0.6f, light);
            DrawGlyph(g, HeartFill, area, size * 0.24f, light);
            return bitmap;
        }

        private static void DrawGlyph(Graphics g, char glyph, RectangleF area, float sizeInPixels, Color color)
        {
            using var font = new Font(IconFontName, sizeInPixels, GraphicsUnit.Pixel);
            using var brush = new SolidBrush(color);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(glyph.ToString(), font, brush, area, format);
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}