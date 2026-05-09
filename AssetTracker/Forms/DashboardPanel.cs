// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// DashboardPanel — ekran główny z podsumowaniem.
// Karty statystyk (MakeCard): custom Paint — ikona + wartość + etykieta + pasek koloru.
// Panel aktywności: ostatnie 10 przypisań z kolorami (aktywne/zwrócone).
// Szybkie akcje: NavigateTo() przez btn.FindForm() as MainForm.

using AssetTracker.Data;

namespace AssetTracker.Forms;

public class DashboardPanel : UserControl
{
    private FlowLayoutPanel _cardsPanel = null!;
    private Panel _activityPanel = null!;
    private Panel _quickPanel = null!;

    public DashboardPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = DarkTheme.Bg;
        BuildLayout();
    }

    private void BuildLayout()
    {
        // ── Nagłówek ──
        var header = new Panel { Dock = DockStyle.Top, Height = 88, BackColor = DarkTheme.Bg };
        header.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            string hour = DateTime.Now.Hour < 18 ? "Dzień dobry" : "Dobry wieczór";
            using var titleFont = new Font("Segoe UI", 20, FontStyle.Bold);
            using var subFont   = new Font("Segoe UI", 9.5f);
            using var titleBrush= new SolidBrush(Color.White);
            using var subBrush  = new SolidBrush(DarkTheme.TextMuted);
            g.DrawString($"{hour}, {Environment.UserName}!", titleFont, titleBrush, 20, 12);
            g.DrawString($"{AppInfo.AppName}  ·  {DateTime.Now:dddd, d MMMM yyyy}", subFont, subBrush, 22, 50);
            // Linia akcentu
            using var grad = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(0, 82, header.Width / 2, 3),
                DarkTheme.Accent, Color.Transparent,
                System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
            g.FillRectangle(grad, 0, 82, header.Width / 2, 3);
        };

        // ── Karty statystyk ──
        _cardsPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 126,
            BackColor = DarkTheme.Bg,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(16, 8, 0, 0),
            WrapContents = false,
            AutoScroll = false
        };

        // ── Dolna sekcja ──
        var bottom = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2, RowCount = 1,
            BackColor = DarkTheme.Bg,
            Padding = new Padding(16, 8, 16, 16)
        };
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));

        _activityPanel = new Panel { Dock = DockStyle.Fill, BackColor = DarkTheme.Surface, Margin = new Padding(0, 0, 8, 0) };
        _quickPanel    = new Panel { Dock = DockStyle.Fill, BackColor = DarkTheme.Surface, Margin = new Padding(8, 0, 0, 0) };

        BuildQuickPanel(_quickPanel);

        bottom.Controls.Add(_activityPanel, 0, 0);
        bottom.Controls.Add(_quickPanel,    1, 0);

        Controls.Add(bottom);
        Controls.Add(_cardsPanel);
        Controls.Add(header);
    }

    public void LoadData()
    {
        try
        {
            var assets      = Repository.GetAssets();
            var users       = Repository.GetUsers();
            var assignments = Repository.GetAssignments();
            var repairs     = Repository.GetRepairs();
            var warrantyData= Repository.GetActiveAssignments();

            int totalAssets  = assets.Count;
            int inStock      = assets.Count(a => a.Status == "stock");
            int given        = assets.Count(a => a.Status == "given");
            int missing      = assets.Count(a => a.Status is "missing" or "lost");
            int activeAssign = assignments.Count(a => a.ReturnedAt == null);
            int openRepairs  = repairs.Count(r => r.Status == "in_progress");
            int activeUsers  = users.Count(u => u.Active);
            int expiringSoon = warrantyData.Count(a => a.WarrantyStatus == "expiring_soon");
            int expired      = warrantyData.Count(a => a.WarrantyStatus == "expired");

            _cardsPanel.Controls.Clear();
            var cards = new (string icon, string label, int value, Color accent)[]
            {
                ("📦", "Sprzęt łącznie",     totalAssets,  DarkTheme.Accent),
                ("✅", "Na stanie",           inStock,      DarkTheme.Success),
                ("👤", "Wydane",              given,        DarkTheme.Info),
                ("🔗", "Aktywne przypisania", activeAssign, Color.FromArgb(168, 85, 247)),
                ("🔧", "Naprawy w toku",      openRepairs,  DarkTheme.Warning),
                ("⚠️", "Gwarancja wygasa",   expiringSoon, DarkTheme.Warning),
                ("❌", "Gwarancja wygasła",   expired,      DarkTheme.Danger),
                ("👥", "Pracownicy",          activeUsers,  DarkTheme.TextMuted),
            };
            foreach (var (icon, label, value, accent) in cards)
                _cardsPanel.Controls.Add(MakeCard(icon, label, value.ToString(), accent));

            // Aktywność
            BuildActivityPanel(_activityPanel, assignments.Take(10).ToList());
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Błąd dashboardu", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ── Karta statystyk ──────────────────────────────────────────────────────
    private static Panel MakeCard(string icon, string label, string value, Color accent)
    {
        var card = new Panel
        {
            Width = 140, Height = 96,
            BackColor = DarkTheme.Surface,
            Margin = new Padding(0, 0, 10, 0)
        };
        card.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using var path = RoundedPath(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 8);
            using var fill = new SolidBrush(DarkTheme.Surface);
            g.FillPath(fill, path);
            using var borderPen = new Pen(Color.FromArgb(50, accent.R, accent.G, accent.B), 1);
            g.DrawPath(borderPen, path);

            // Pasek akcentu na dole
            using var accentBrush = new SolidBrush(accent);
            g.FillRectangle(accentBrush, 0, card.Height - 3, card.Width, 3);

            // Ikona
            using var icoFont = new Font("Segoe UI Emoji", 16);
            using var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            g.DrawString(icon, icoFont, accentBrush, new RectangleF(10, 6, 36, 36), sf);

            // Wartość
            using var valFont  = new Font("Segoe UI", 19, FontStyle.Bold);
            using var valBrush = new SolidBrush(Color.White);
            g.DrawString(value, valFont, valBrush, 10, 38);

            // Label
            using var lblFont  = new Font("Segoe UI", 7.5f);
            using var lblBrush = new SolidBrush(DarkTheme.TextMuted);
            var txtW = g.MeasureString(label, lblFont).Width;
            // Zawijanie jeśli za długie
            if (txtW > card.Width - 16)
            {
                var words = label.Split(' ');
                string line1 = words[0], line2 = string.Join(" ", words.Skip(1));
                g.DrawString(line1, lblFont, lblBrush, 10, 70);
                g.DrawString(line2, lblFont, lblBrush, 10, 81);
            }
            else
                g.DrawString(label, lblFont, lblBrush, 10, 73);
        };
        return card;
    }

    // ── Panel aktywności ─────────────────────────────────────────────────────
    private static void BuildActivityPanel(Panel panel, List<Models.AssetAssignment> recent)
    {
        panel.Controls.Clear();
        panel.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var path = RoundedPath(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), 8);
            using var fill = new SolidBrush(DarkTheme.Surface);
            g.FillPath(fill, path);
            using var pen = new Pen(DarkTheme.Border, 1);
            g.DrawPath(pen, path);
        };

        var title = new Label
        {
            Text = "🕐  Ostatnia aktywność",
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = DarkTheme.Text, BackColor = Color.Transparent,
            Dock = DockStyle.Top, Height = 38,
            Padding = new Padding(14, 10, 0, 0)
        };
        var sep = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = DarkTheme.Border };

        // ScrollPanel dla wierszy
        var scroll = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            AutoScroll = true
        };

        int rowY = 4;
        foreach (var a in recent)
        {
            bool active = a.ReturnedAt == null;
            string ico = active ? "🔗" : "↩";
            Color clr = active ? DarkTheme.Success : DarkTheme.TextMuted;

            var row = new Panel
            {
                Left = 0, Top = rowY,
                Width = panel.Width, Height = 32,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right
            };

            string sn   = a.SerialNumber;
            string user = a.UserName;
            string dt   = (a.ReturnedAt ?? a.AssignedAt).ToString("dd.MM.yy");
            bool isActive = active;
            Color rowClr = clr;

            row.Paint += (s, e) =>
            {
                var g = e.Graphics;
                using var icoFont = new Font("Segoe UI Emoji", 10);
                using var icoBrush = new SolidBrush(rowClr);
                g.DrawString(ico, icoFont, icoBrush, 10, 8);

                using var txtFont  = new Font("Segoe UI", 9f);
                using var txtBrush = new SolidBrush(DarkTheme.Text);
                g.DrawString($"{sn}  →  {user}", txtFont, txtBrush, 32, 9);

                using var dtFont  = new Font("Segoe UI", 8f);
                using var dtBrush = new SolidBrush(DarkTheme.TextMuted);
                float dtW = g.MeasureString(dt, dtFont).Width;
                g.DrawString(dt, dtFont, dtBrush, row.Width - dtW - 12, 10);

                g.DrawLine(new Pen(DarkTheme.Border, 1), 10, 31, row.Width - 10, 31);
            };
            scroll.Controls.Add(row);
            rowY += 32;
        }

        panel.Controls.Add(scroll);
        panel.Controls.Add(sep);
        panel.Controls.Add(title);
    }

    // ── Panel szybkich akcji ─────────────────────────────────────────────────
    private static void BuildQuickPanel(Panel panel)
    {
        panel.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var path = RoundedPath(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), 8);
            using var fill = new SolidBrush(DarkTheme.Surface);
            g.FillPath(fill, path);
            using var pen = new Pen(DarkTheme.Border, 1);
            g.DrawPath(pen, path);
        };

        var title = new Label
        {
            Text = "⚡  Szybkie akcje",
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            ForeColor = DarkTheme.Text, BackColor = Color.Transparent,
            Dock = DockStyle.Top, Height = 38,
            Padding = new Padding(14, 10, 0, 0)
        };
        var sep = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = DarkTheme.Border };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Color.Transparent,
            FlowDirection = FlowDirection.TopDown,
            Padding = new Padding(12, 10, 12, 10),
            WrapContents = false,
            AutoScroll = false
        };
        // Dynamicznie dostosuj szerokość przycisków do panelu
        panel.SizeChanged += (s, e) =>
        {
            foreach (Control c in flow.Controls)
                c.Width = Math.Max(100, flow.Width - 28);
        };

        var actions = new (string text, Color color, string nav)[]
        {
            ("➕  Dodaj sprzęt",     DarkTheme.Success,                   "assets"),
            ("🔗  Nowe przypisanie", DarkTheme.Accent,                    "assign"),
            ("🔧  Zgłoś naprawę",   DarkTheme.Warning,                   "repairs"),
            ("📊  Statystyki",      Color.FromArgb(168, 85, 247),        "views"),
        };

        foreach (var (text, color, nav) in actions)
        {
            var btn = new Button
            {
                Text = text, Height = 38,
                Width = 220,
                Dock = DockStyle.None,
                Margin = new Padding(0, 0, 0, 8),
                BackColor = Color.FromArgb(30, color.R, color.G, color.B),
                ForeColor = color,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(60, color.R, color.G, color.B);
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(60, color.R, color.G, color.B);
            string navTarget = nav;
            btn.Click += (s, e) =>
            {
                if (btn.FindForm() is MainForm mf)
                    mf.NavigateTo(navTarget);
            };
            flow.Controls.Add(btn);
        }

        panel.Controls.Add(flow);
        panel.Controls.Add(sep);
        panel.Controls.Add(title);
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle r, int radius)
    {
        int d = radius * 2;
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        path.AddArc(r.Left, r.Top, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}
