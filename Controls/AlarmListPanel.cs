using ElektronikKelepceTakip.Core.Entities;
using ElektronikKelepceTakip.Core.Enums;
using ElektronikKelepceTakip.Helpers;
using ElektronikKelepceTakip.Services.Notifications;
using ElektronikKelepceTakip.Services.Simulation;

namespace ElektronikKelepceTakip.Controls
{
    // Sağ panel: uyarı ve kritik alarmlar (önem sırasına göre) ve mağdurlara giden otomatik mesajlar.
    // "Dikkat" (sarı) seviyesi listede yer almaz, sadece haritadaki renkle gösterilir.
    public class AlarmListPanel : Panel
    {
        private const int AlarmRowHeight = 54;
        private const int MessageRowHeight = 52;

        private readonly SimulationService _simulation;
        private readonly BufferedListBox _alarmList = new();
        private readonly BufferedListBox _messageList = new();
        private readonly Label _lblAlarmHeader;
        private readonly Label _lblMessageHeader;
        private readonly ToolTip _toolTip = new();

        private readonly Font _titleFont = new("Segoe UI Semibold", 9.5f);
        private readonly Font _textFont = new("Segoe UI", 8.75f);
        private readonly Font _timeFont = new("Segoe UI", 8f);

        // Listede bir alarma tıklanınca: harita o kişinin kartını açsın
        public event Action<Alarm>? AlarmSelected;

        public AlarmListPanel(SimulationService simulation, SimulatedSmsService sms)
        {
            _simulation = simulation;
            BackColor = AppColors.PageBack;
            Padding = new Padding(0, 0, 24, 24);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 4,
                BackColor = AppColors.PageBack
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

            _lblAlarmHeader = CreateHeader("Aktif alarmlar");
            _lblMessageHeader = CreateHeader("Mağdurlara giden mesajlar");

            layout.Controls.Add(_lblAlarmHeader, 0, 0);
            layout.Controls.Add(_alarmList, 0, 1);
            layout.Controls.Add(_lblMessageHeader, 0, 2);
            layout.Controls.Add(_messageList, 0, 3);
            Controls.Add(layout);

            SetupList(_alarmList, AlarmRowHeight);
            SetupList(_messageList, MessageRowHeight);

            _alarmList.DrawItem += DrawAlarm;
            _alarmList.Click += (s, e) =>
            {
                if (_alarmList.SelectedItem is Alarm alarm)
                    AlarmSelected?.Invoke(alarm);
            };

            _messageList.DrawItem += DrawMessage;
            // Mesajın tamamı, üzerine gelince ipucu kutusunda görünsün
            _messageList.MouseMove += (s, e) =>
            {
                int index = _messageList.IndexFromPoint(e.Location);
                string text = index >= 0 && _messageList.Items[index] is SentNotification n ? n.Message : "";
                if (_toolTip.GetToolTip(_messageList) != text)
                    _toolTip.SetToolTip(_messageList, text);
            };

            _simulation.Ticked += RefreshAlarms;
            sms.NotificationSent += notification =>
            {
                _messageList.Items.Insert(0, notification);   // En yeni en üstte
                _lblMessageHeader.Text = $"Mağdurlara giden mesajlar ({_messageList.Items.Count})";
            };

            RefreshAlarms();
        }

        private void RefreshAlarms()
        {
            var alarms = _simulation.ActiveAlarms
                .Where(a => a.Severity >= AlarmSeverity.Warning)
                .OrderByDescending(a => a.Severity)      // Kritikler en üstte
                .ThenByDescending(a => a.StartTime)
                .ToArray();

            _lblAlarmHeader.Text = $"Aktif alarmlar ({alarms.Length})";

            var selected = _alarmList.SelectedItem as Alarm;
            int topIndex = _alarmList.TopIndex;

            _alarmList.BeginUpdate();
            _alarmList.Items.Clear();
            if (alarms.Length == 0)
                _alarmList.Items.Add("Aktif alarm yok");
            else
                _alarmList.Items.AddRange(alarms);

            if (selected != null && alarms.Contains(selected))
                _alarmList.SelectedItem = selected;
            if (topIndex < _alarmList.Items.Count)
                _alarmList.TopIndex = topIndex;   // Kaydırma konumu her yenilemede başa dönmesin
            _alarmList.EndUpdate();
        }

        // ---------------------------------------------------------------- Çizim
        private void DrawAlarm(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0)
                return;

            var g = e.Graphics;
            using (var back = new SolidBrush(AppColors.PageBack))
                g.FillRectangle(back, e.Bounds);

            var item = _alarmList.Items[e.Index];
            if (item is not Alarm alarm)
            {
                TextRenderer.DrawText(g, "✓ " + item, _textFont, new Point(e.Bounds.X + 4, e.Bounds.Y + 8), AppColors.Success);
                return;
            }

            var card = new Rectangle(e.Bounds.X, e.Bounds.Y + 3, e.Bounds.Width - 2, e.Bounds.Height - 6);
            bool isSelected = (e.State & DrawItemState.Selected) != 0;
            using (var cardBrush = new SolidBrush(isSelected ? Color.FromArgb(38, 44, 54) : AppColors.CardBack))
                g.FillRectangle(cardBrush, card);

            var color = DisplayText.ColorOf(alarm.Severity);
            using (var bar = new SolidBrush(color))
                g.FillRectangle(bar, card.X, card.Y, 3, card.Height);

            // 1. satır: alarm türü ve saat. 2. satır: kişi (tek satır, sığmazsa "...")
            TextRenderer.DrawText(g, DisplayText.Of(alarm.Type), _titleFont, new Point(card.X + 12, card.Y + 5), color);
            TextRenderer.DrawText(g, alarm.StartTime.ToString("HH:mm:ss"), _timeFont,
                new Rectangle(card.X, card.Y + 6, card.Width - 8, 16), AppColors.MutedText, TextFormatFlags.Right);
            TextRenderer.DrawText(g, alarm.Message, _textFont,
                new Rectangle(card.X + 12, card.Y + 25, card.Width - 20, 18), AppColors.SecondaryText,
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        private void DrawMessage(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || _messageList.Items[e.Index] is not SentNotification notification)
                return;

            var g = e.Graphics;
            using (var back = new SolidBrush(AppColors.PageBack))
                g.FillRectangle(back, e.Bounds);

            var card = new Rectangle(e.Bounds.X, e.Bounds.Y + 3, e.Bounds.Width - 2, e.Bounds.Height - 6);
            using (var cardBrush = new SolidBrush(Color.FromArgb(32, 31, 46)))
                g.FillRectangle(cardBrush, card);

            // Mahremiyet: mağdurun sadece baş harfleri
            TextRenderer.DrawText(g, $"SMS → Mağdur {Initials(notification.RecipientName)}", _titleFont,
                new Point(card.X + 10, card.Y + 5), AppColors.Victim);
            TextRenderer.DrawText(g, notification.Time.ToString("HH:mm:ss"), _timeFont,
                new Rectangle(card.X, card.Y + 6, card.Width - 8, 16), AppColors.MutedText, TextFormatFlags.Right);
            TextRenderer.DrawText(g, notification.Message, _textFont,
                new Rectangle(card.X + 10, card.Y + 25, card.Width - 18, 18), AppColors.SecondaryText,
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        // ---------------------------------------------------------------- Yardımcılar
        private static Label CreateHeader(string text) => new()
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft,
            ForeColor = AppColors.SecondaryText,
            Font = new Font("Segoe UI Semibold", 9.5f),
            Margin = new Padding(0, 0, 0, 6)
        };

        private static void SetupList(ListBox list, int rowHeight)
        {
            list.Dock = DockStyle.Fill;
            list.DrawMode = DrawMode.OwnerDrawFixed;   // Satırları kendimiz çiziyoruz
            list.ItemHeight = rowHeight;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = AppColors.PageBack;
            list.IntegralHeight = false;
            list.Margin = new Padding(0);
        }

        private static string Initials(string fullName) =>
            string.Join("", fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(part => part[0] + "."));

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _toolTip.Dispose();
                _titleFont.Dispose();
                _textFont.Dispose();
                _timeFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // Saniyede iki kez yenilenirken titremesin diye çift tamponlu liste
    internal class BufferedListBox : ListBox
    {
        public BufferedListBox()
        {
            DoubleBuffered = true;
        }
    }
}
