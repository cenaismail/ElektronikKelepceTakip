using ElektronikKelepceTakip.Helpers;

namespace ElektronikKelepceTakip.Controls
{
    // Ekranın sağ alt köşesinde beliren, birkaç saniye sonra kendiliğinden kapanan bildirim
    public class ToastForm : Form
    {
        private const int ToastWidth = 360;
        private const int ToastHeight = 88;
        private const int Gap = 10;
        private const int MaxToasts = 4;
        private const int RightPanelWidth = 360;   // Sağdaki alarm panelinin üstüne binmesin

        // Açık bildirimler: alt alta dizmek için
        private static readonly List<ToastForm> OpenToasts = new();

        private readonly Form _ownerForm;
        private readonly Color _accent;
        private readonly System.Windows.Forms.Timer _closeTimer = new() { Interval = 6000 };

        // Bildirim açılınca görevlinin o an kullandığı pencereden odağı çalmasın
        protected override bool ShowWithoutActivation => true;

        private ToastForm(Form ownerForm, string title, string message, Color accent)
        {
            _ownerForm = ownerForm;
            _accent = accent;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Size = new Size(ToastWidth, ToastHeight);
            BackColor = AppColors.CardBack;
            Padding = new Padding(16, 10, 12, 10);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;

            var lblTitle = new Label
            {
                Text = title,
                Dock = DockStyle.Top,
                Height = 24,
                ForeColor = accent,
                Font = new Font("Segoe UI Semibold", 10.5f)
            };
            var lblMessage = new Label
            {
                Text = message,
                Dock = DockStyle.Fill,
                ForeColor = AppColors.PrimaryText,
                Font = new Font("Segoe UI", 9f)
            };

            Controls.Add(lblTitle);
            Controls.Add(lblMessage);
            lblMessage.BringToFront();   // Önce başlık üste yerleşsin, mesaj kalan alanı doldursun

            // Tıklayınca kapansın
            foreach (Control control in new Control[] { this, lblTitle, lblMessage })
                control.Click += (s, e) => Close();

            _closeTimer.Tick += (s, e) => Close();
        }

        public static void ShowToast(Form owner, string title, string message, Color accent)
        {
            if (owner.IsDisposed || !owner.Visible)
                return;

            // En fazla 4 bildirim: fazlası gelirse en eskisini kapat
            if (OpenToasts.Count >= MaxToasts)
                OpenToasts[0].Close();

            var toast = new ToastForm(owner, title, message, accent);
            OpenToasts.Add(toast);
            toast.FormClosed += (s, e) =>
            {
                OpenToasts.Remove(toast);
                toast._closeTimer.Dispose();
                RepositionAll();
            };

            RepositionAll();
            toast.Show(owner);
            toast._closeTimer.Start();
        }

        // En yeni bildirim en altta, eskiler onun üstünde
        private static void RepositionAll()
        {
            for (int i = 0; i < OpenToasts.Count; i++)
            {
                var toast = OpenToasts[i];
                var area = toast._ownerForm.RectangleToScreen(toast._ownerForm.ClientRectangle);
                int fromBottom = OpenToasts.Count - 1 - i;

                toast.Location = new Point(
                    area.Right - RightPanelWidth - ToastWidth - 20,
                    area.Bottom - (ToastHeight + Gap) * (fromBottom + 1) - 10);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            using var bar = new SolidBrush(_accent);
            e.Graphics.FillRectangle(bar, 0, 0, 4, Height);

            using var border = new Pen(Color.FromArgb(58, 61, 69));
            e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
        }
    }
}
