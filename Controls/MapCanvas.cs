using System.Drawing.Drawing2D;
using System.Drawing.Text;
using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.Simulation;

namespace ElektronikKelepceTakip.Controls
{
    // Sorumluluk alanını, bölgeleri, mağdurları ve izlenen kişileri çizen harita
    public class MapCanvas : Control
    {
        private const float MapMargin = 16f;     // Harita ile kenar arasındaki boşluk (piksel)
        private const float PersonRadius = 7f;
        private const float HitRadius = 14f;     // Tıklamanın bir kişiye "isabet" sayılacağı mesafe (piksel)

        private static readonly Color AreaBack = Color.FromArgb(30, 33, 39);
        private static readonly Color StreetColor = Color.FromArgb(40, 44, 52);
        private static readonly Color DistrictLine = Color.FromArgb(55, 59, 68);
        private static readonly Color DistrictText = Color.FromArgb(92, 97, 107);
        private static readonly Color InfoYellow = Color.FromArgb(230, 200, 60);
        private static readonly Color SignalLostGray = Color.FromArgb(136, 135, 128);

        private readonly Font _smallFont = new("Segoe UI", 8.25f);
        private readonly Font _districtFont = new("Segoe UI Semibold", 8.25f);

        private SimulationService? _simulation;
        private bool _blinkOn;

        // Dünya (metre) → ekran (piksel) dönüşümü
        private float _scale = 1f;
        private float _offsetX;
        private float _offsetY;

        [System.ComponentModel.Browsable(false)]
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int? SelectedPersonId { get; set; }

        public event Action<MonitoredPerson, Point>? PersonClicked;

        public MapCanvas()
        {
            // Titremeyi önlemek için çift tamponlama: önce bellekte çiz, sonra ekrana tek seferde bas
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = AppColors.PageBack;
        }

        public void Attach(SimulationService simulation)
        {
            _simulation = simulation;
            _simulation.Ticked += () =>
            {
                _blinkOn = !_blinkOn;   // Kritik alarmlar her tıkta yanıp sönsün
                Invalidate();           // "Beni yeniden çiz"
            };
        }

        // =====================================================================
        // Çizim
        // =====================================================================
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_simulation == null)
                return;

            UpdateTransform();

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            DrawArea(g);
            DrawZones(g);
            DrawVictims(g);
            DrawPeople(g);
        }

        private void DrawArea(Graphics g)
        {
            var ctx = _simulation!.Context;
            var topLeft = ToScreen(0, 0);
            var area = new RectangleF(topLeft.X, topLeft.Y, ToScreen(ctx.AreaWidth), ToScreen(ctx.AreaHeight));

            using (var back = new SolidBrush(AreaBack))
                g.FillRectangle(back, area);

            // Ara sokaklar
            using (var lane = new Pen(StreetColor, Math.Max(1f, ToScreen(6))))
            {
                for (float y = 150; y < ctx.AreaHeight; y += 300)
                    g.DrawLine(lane, ToScreen(0, y), ToScreen(ctx.AreaWidth, y));
                for (float x = 250; x < ctx.AreaWidth; x += 500)
                    g.DrawLine(lane, ToScreen(x, 0), ToScreen(x, ctx.AreaHeight));
            }

            // Ana caddeler
            using (var street = new Pen(StreetColor, Math.Max(3f, ToScreen(16))))
            {
                foreach (float y in new[] { 300f, 900f })
                    g.DrawLine(street, ToScreen(0, y), ToScreen(ctx.AreaWidth, y));
                foreach (float x in new[] { 500f, 1500f })
                    g.DrawLine(street, ToScreen(x, 0), ToScreen(x, ctx.AreaHeight));
            }

            // Mahalle sınırları ve adları
            using (var district = new Pen(DistrictLine, 1f) { DashStyle = DashStyle.Dash })
            {
                g.DrawLine(district, ToScreen(ctx.AreaWidth / 2, 0), ToScreen(ctx.AreaWidth / 2, ctx.AreaHeight));
                g.DrawLine(district, ToScreen(0, ctx.AreaHeight / 2), ToScreen(ctx.AreaWidth, ctx.AreaHeight / 2));
            }

            using (var text = new SolidBrush(DistrictText))
            {
                g.DrawString("CUMHURİYET MAH.", _districtFont, text, ToScreen(20, 20));
                g.DrawString("YILDIZ MAH.", _districtFont, text, ToScreen(ctx.AreaWidth / 2 + 20, 20));
                g.DrawString("FATİH MAH.", _districtFont, text, ToScreen(20, ctx.AreaHeight / 2 + 20));
                g.DrawString("BAHÇELİEVLER MAH.", _districtFont, text, ToScreen(ctx.AreaWidth / 2 + 20, ctx.AreaHeight / 2 + 20));
            }

            // Sorumluluk alanının sınırı
            using (var border = new Pen(Color.FromArgb(140, AppColors.Accent), 1.5f) { DashStyle = DashStyle.Dash })
                g.DrawRectangle(border, area.X, area.Y, area.Width, area.Height);
        }

        private void DrawZones(Graphics g)
        {
            foreach (var zone in _simulation!.Context.Zones)
            {
                using var path = new GraphicsPath();
                RectangleF bounds;

                // Çizim arayüzün işi: Core katmanı çizim bilmez.
                // Bu yüzden şekli burada, bölgenin türüne göre seçiyoruz.
                switch (zone)
                {
                    case CircleZone circle:
                        var center = ToScreen(circle.CenterX, circle.CenterY);
                        float r = ToScreen(circle.Radius);
                        bounds = new RectangleF(center.X - r, center.Y - r, r * 2, r * 2);
                        path.AddEllipse(bounds);
                        break;

                    case RectangleZone rect:
                        var corner = ToScreen(rect.Left, rect.Top);
                        bounds = new RectangleF(corner.X, corner.Y, ToScreen(rect.Width), ToScreen(rect.Height));
                        path.AddRectangle(bounds);
                        break;

                    default:
                        continue;
                }

                using (var fill = new SolidBrush(Color.FromArgb(28, AppColors.Critical)))
                    g.FillPath(fill, path);
                using (var pen = new Pen(Color.FromArgb(170, AppColors.Critical), 1.2f) { DashStyle = DashStyle.Dash })
                    g.DrawPath(pen, path);

                DrawCenteredText(g, zone.Name, Color.FromArgb(240, 149, 149),
                    new PointF(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2));
            }
        }

        private void DrawVictims(Graphics g)
        {
            foreach (var victim in _simulation!.Victims)
            {
                var orders = _simulation.Context.ProtectionOrders
                    .Where(o => o.VictimId == victim.Id && o.IsActive)
                    .ToList();
                if (orders.Count == 0)
                    continue;

                // Koruma halkası: tedbir kararındaki mesafe kadar
                var p = ToScreen(victim.X, victim.Y);
                float radius = ToScreen(orders.Max(o => o.MinDistanceMeters));
                var circle = new RectangleF(p.X - radius, p.Y - radius, radius * 2, radius * 2);

                using (var fill = new SolidBrush(Color.FromArgb(22, AppColors.Victim)))
                    g.FillEllipse(fill, circle);
                using (var pen = new Pen(Color.FromArgb(160, AppColors.Victim), 1.2f) { DashStyle = DashStyle.Dash })
                    g.DrawEllipse(pen, circle);

                FillDot(g, p, 6, AppColors.Victim);

                // Mahremiyet: mağdurun adı haritada açıkça yazılmaz, sadece baş harfleri
                DrawCenteredText(g, $"Mağdur {victim.FirstName[0]}.{victim.LastName[0]}.", AppColors.Victim,
                    new PointF(p.X, p.Y - 16));
            }
        }

        private void DrawPeople(Graphics g)
        {
            // Her kişi için en ciddi aktif alarm
            var worstAlarms = _simulation!.ActiveAlarms
                .GroupBy(a => a.MonitoredPersonId)
                .ToDictionary(grp => grp.Key, grp => grp.OrderByDescending(a => a.Severity).First());

            foreach (var person in _simulation.People)
            {
                var p = ToScreen(person.X, person.Y);
                worstAlarms.TryGetValue(person.Id, out var worst);
                bool transferred = person.Status == MonitoringStatus.Transferred;
                var color = transferred ? Color.FromArgb(90, SignalLostGray) : GetPersonColor(worst);

                // Kritik durumda yanıp sönen hale
                if (worst?.Severity == AlarmSeverity.Critical && _blinkOn)
                {
                    using var halo = new SolidBrush(Color.FromArgb(70, color));
                    g.FillEllipse(halo, p.X - 16, p.Y - 16, 32, 32);
                }

                // Seçili kişinin etrafında halka
                if (person.Id == SelectedPersonId)
                {
                    using var ring = new Pen(AppColors.AccentSoft, 2f);
                    g.DrawEllipse(ring, p.X - 12, p.Y - 12, 24, 24);
                }

                FillDot(g, p, PersonRadius, color);
                string label = $"{person.FirstName} {person.LastName[0]}." + (transferred ? " · devredildi" : "");
                DrawCenteredText(g, label, transferred ? AppColors.MutedText : AppColors.SecondaryText,
                    new PointF(p.X, p.Y + 16));
            }
        }

        private static Color GetPersonColor(Alarm? worst) => worst switch
        {
            null => AppColors.Success,                                  // Yeşil: sorun yok
            { Type: AlarmType.SignalLoss } => SignalLostGray,           // Gri: sinyal yok
            { Severity: AlarmSeverity.Critical } => AppColors.Critical, // Kırmızı
            { Severity: AlarmSeverity.Warning } => AppColors.Warning,   // Turuncu
            _ => InfoYellow                                             // Sarı: dikkat
        };

        // =====================================================================
        // Tıklama: hangi kişiye tıklandı?
        // =====================================================================
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (_simulation == null)
                return;

            var nearest = _simulation.People
                .Select(person => new { Person = person, Distance = Distance(ToScreen(person.X, person.Y), e.Location) })
                .Where(x => x.Distance <= HitRadius)
                .OrderBy(x => x.Distance)
                .FirstOrDefault();

            if (nearest == null)
                return;

            SelectedPersonId = nearest.Person.Id;
            PersonClicked?.Invoke(nearest.Person, e.Location);
            Invalidate();
        }

        // =====================================================================
        // Yardımcılar
        // =====================================================================
        // Bir kişinin haritadaki ekran konumu (alarm listesinden kart açmak için)
        public Point? GetScreenPosition(int personId)
        {
            var person = _simulation?.People.FirstOrDefault(p => p.Id == personId);
            if (person == null)
                return null;

            UpdateTransform();
            return Point.Round(ToScreen(person.X, person.Y));
        }

        private void UpdateTransform()
        {
            var ctx = _simulation!.Context;
            float scaleX = (Width - 2 * MapMargin) / ctx.AreaWidth;
            float scaleY = (Height - 2 * MapMargin) / ctx.AreaHeight;

            // En-boy oranı bozulmasın: iki yönden küçük olanı kullan, haritayı ortala
            _scale = Math.Max(0.01f, Math.Min(scaleX, scaleY));
            _offsetX = (Width - ctx.AreaWidth * _scale) / 2;
            _offsetY = (Height - ctx.AreaHeight * _scale) / 2;
        }

        private PointF ToScreen(float x, float y) => new(_offsetX + x * _scale, _offsetY + y * _scale);
        private float ToScreen(float meters) => meters * _scale;

        private static float Distance(PointF a, Point b)
        {
            float dx = a.X - b.X;
            float dy = a.Y - b.Y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        private static void FillDot(Graphics g, PointF center, float radius, Color color)
        {
            using var brush = new SolidBrush(color);
            using var outline = new Pen(AppColors.PageBack, 2f);
            g.FillEllipse(brush, center.X - radius, center.Y - radius, radius * 2, radius * 2);
            g.DrawEllipse(outline, center.X - radius, center.Y - radius, radius * 2, radius * 2);
        }

        private void DrawCenteredText(Graphics g, string text, Color color, PointF center)
        {
            var size = g.MeasureString(text, _smallFont);
            var rect = new RectangleF(center.X - size.Width / 2, center.Y - size.Height / 2, size.Width, size.Height);

            // Yazılar üst üste binince okunabilsin diye arkasında yarı saydam koyu zemin
            using (var back = new SolidBrush(Color.FromArgb(170, 22, 24, 29)))
                g.FillRectangle(back, rect.X - 2, rect.Y, rect.Width + 4, rect.Height);

            using var brush = new SolidBrush(color);
            g.DrawString(text, _smallFont, brush, rect.X, rect.Y);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _smallFont.Dispose();
                _districtFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}