// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// MainForm — główne okno aplikacji.
// Sidebar (DockLeft 230px) + contentPanel (DockFill).
// Lazy init paneli: _dashPanel ??= new DashboardPanel() — tworzone przy pierwszym wejściu.
// Skróty: Ctrl+1..9 przez ProcessCmdKey(), F5 = odśwież aktualny panel.
// Custom Paint sidebaru: pasek akcentu po lewej aktywnego przycisku + ikona + label + skrót.

namespace AssetTracker.Forms;

public class MainForm : Form
{
    private Panel _navPanel = null!;
    private Panel _contentPanel = null!;
    private Button? _activeNavBtn;
    private Dictionary<string, Button> _navBtns = new();
    private Label _lblClock = null!;

    private DashboardPanel?    _dashPanel;
    private AssetsPanel?       _assetsPanel;
    private UsersPanel?        _usersPanel;
    private OfficesPanel?      _officesPanel;
    private LaptopModelsPanel? _modelsPanel;
    private AssignmentsPanel?  _assignmentsPanel;
    private RepairsPanel?      _repairsPanel;
    private ViewsPanel?        _viewsPanel;
    private AuditLogPanel?     _auditPanel;

    public MainForm()
    {
        Text = $"{AppInfo.AppName} — {AppInfo.SubTitle}  ·  {AppInfo.Author}";
        Size = new Size(1366, 860);
        MinimumSize = new Size(1100, 650);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = DarkTheme.Bg;
        KeyPreview = true;  // skróty klawiszowe
        KeyDown += OnKeyDown;
        BuildLayout();
        ShowDashboard();

        // Zegar w sidebarze
        var clockTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        clockTimer.Tick += (s, e) => { if (_lblClock != null) _lblClock.Text = DateTime.Now.ToString("HH:mm:ss"); };
        clockTimer.Start();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Control)
        {
            Action? nav = e.KeyCode switch
            {
                Keys.D1 => ShowDashboard,
                Keys.D2 => ShowAssets,
                Keys.D3 => ShowAssignments,
                Keys.D4 => ShowRepairs,
                Keys.D5 => ShowModels,
                Keys.D6 => ShowUsers,
                Keys.D7 => ShowOffices,
                Keys.D8 => ShowViews,
                Keys.D9 => ShowAudit,
                _ => null
            };
            if (nav != null)
            {
                nav();
                // SuppressKeyPress zapobiega wpisaniu cyfry do aktywnej kontrolki
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }
        }
        if (e.KeyCode == Keys.F5)
        {
            RefreshCurrent();
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }

    // Override ProcessCmdKey — łapie skróty ZANIM kontrolki je przetworzą
    // To jest najbardziej niezawodna metoda dla WinForms
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if ((keyData & Keys.Control) == Keys.Control)
        {
            var key = keyData & ~Keys.Control;
            (Action? nav, string? navKey) = key switch
            {
                Keys.D1 => ((Action)ShowDashboard,  "dashboard"),
                Keys.D2 => (ShowAssets,              "assets"),
                Keys.D3 => (ShowAssignments,         "assign"),
                Keys.D4 => (ShowRepairs,             "repairs"),
                Keys.D5 => (ShowModels,              "models"),
                Keys.D6 => (ShowUsers,               "users"),
                Keys.D7 => (ShowOffices,             "offices"),
                Keys.D8 => (ShowViews,               "views"),
                Keys.D9 => (ShowAudit,               "audit"),
                _       => (null, null)
            };
            if (nav != null)
            {
                nav();
                if (navKey != null && _navBtns.TryGetValue(navKey, out var navBtn))
                    SetActiveNavBtn(navBtn);
                return true;
            }
        }
        if (keyData == Keys.F5) { RefreshCurrent(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private void RefreshCurrent()
    {
        var current = _contentPanel.Controls.Count > 0 ? _contentPanel.Controls[0] : null;
        switch (current)
        {
            case DashboardPanel d:   d.LoadData(); break;
            case AssetsPanel a:      a.LoadData(); break;
            case AssignmentsPanel a: a.LoadData(); break;
            case RepairsPanel r:     r.LoadData(); break;
            case LaptopModelsPanel m:m.LoadData(); break;
            case UsersPanel u:       u.LoadData(); break;
            case OfficesPanel o:     o.LoadData(); break;
            case ViewsPanel v:       v.LoadAll();  break;
            case AuditLogPanel al:   al.LoadData();break;
        }
    }

    private void BuildLayout()
    {
        _navPanel = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = DarkTheme.NavBg };

        // ── Logo ──
        var logo = new Panel { Dock = DockStyle.Top, Height = 76, BackColor = DarkTheme.NavBg };
        logo.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Ikona V w kółku gradientowym
            using var circlePen = new Pen(DarkTheme.Accent, 2f);
            g.DrawEllipse(circlePen, 12, 12, 44, 44);
            using var accentBrush = new SolidBrush(DarkTheme.Accent);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var iconFont = new Font("Segoe UI", 16, FontStyle.Bold);
            g.DrawString("V", iconFont, accentBrush, new RectangleF(12, 12, 44, 44), sf);

            // Nazwa produktu
            using var nameFont = new Font("Segoe UI", 13, FontStyle.Bold);
            using var wb = new SolidBrush(Color.White);
            g.DrawString(AppInfo.AppName, nameFont, wb, 64, 16);
            using var subFont = new Font("Segoe UI", 7.5f);
            using var sb = new SolidBrush(DarkTheme.TextMuted);
            g.DrawString(AppInfo.SubTitle, subFont, sb, 65, 39);

            // Separator
            using var sepPen = new Pen(DarkTheme.Border, 1);
            g.DrawLine(sepPen, 0, 74, 230, 74);
        };

        // ── Sekcja label ──
        var secLabel = new Label
        {
            Text = "  MENU GŁÓWNE",
            Font = new Font("Segoe UI", 7f, FontStyle.Bold),
            ForeColor = Color.FromArgb(71, 85, 105),
            BackColor = DarkTheme.NavBg,
            Dock = DockStyle.Top, Height = 28,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var navItems = new (string icon, string label, string shortcut, string key, Action action)[]
        {
            ("🏠", "Dashboard",         "Ctrl+1", "dashboard", ShowDashboard),
            ("📦", "Sprzęt",            "Ctrl+2", "assets",    ShowAssets),
            ("🔗", "Przypisania",        "Ctrl+3", "assign",    ShowAssignments),
            ("🔧", "Naprawy",            "Ctrl+4", "repairs",   ShowRepairs),
            ("💻", "Modele laptopów",    "Ctrl+5", "models",    ShowModels),
            ("👥", "Pracownicy",         "Ctrl+6", "users",     ShowUsers),
            ("🏢", "Biura",              "Ctrl+7", "offices",   ShowOffices),
            ("📊", "Widoki & Grafy",     "Ctrl+8", "views",     ShowViews),
            ("📋", "Audit Log",          "Ctrl+9", "audit",     ShowAudit),
        };

        var btnList = new List<Button>();
        foreach (var (icon, label, shortcut, key, action) in navItems)
        {
            var btn = new Button
            {
                Dock = DockStyle.Top, Height = 44,
                FlatStyle = FlatStyle.Flat,
                BackColor = DarkTheme.NavBg,
                ForeColor = DarkTheme.NavText,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0),
                Cursor = Cursors.Hand,
                Tag = action
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = DarkTheme.NavHover;

            // Custom paint: ikona + label + skrót
            btn.Paint += (s, e) =>
            {
                if (s is not Button b) return;
                var g = e.Graphics;
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                bool active = b == _activeNavBtn;
                var bg = active ? DarkTheme.NavHover : DarkTheme.NavBg;
                g.FillRectangle(new SolidBrush(bg), b.ClientRectangle);

                // Akcent po lewej dla aktywnego
                if (active)
                    g.FillRectangle(new SolidBrush(DarkTheme.Accent), 0, 6, 3, b.Height - 12);

                // Ikona
                using var icoFont = new Font("Segoe UI Emoji", 12);
                var iBrush = new SolidBrush(active ? Color.White : DarkTheme.NavText);
                g.DrawString(icon, icoFont, iBrush, 16, 12);

                // Label
                using var lblFont = new Font("Segoe UI", 9.5f, active ? FontStyle.Bold : FontStyle.Regular);
                g.DrawString(label, lblFont, iBrush, 46, 13);

                // Skrót (prawej strony)
                using var scFont = new Font("Segoe UI", 7.5f);
                using var scBrush = new SolidBrush(Color.FromArgb(60, 80, 120));
                var scW = g.MeasureString(shortcut, scFont).Width;
                g.DrawString(shortcut, scFont, scBrush, b.Width - scW - 8, 15);
            };

            btn.Click += (s, e) =>
            {
                if (s is Button b) { SetActiveNavBtn(b); ((Action)b.Tag!)(); }
            };
            _navBtns[key] = btn;
            btnList.Add(btn);
        }

        // ── Footer ──
        var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = DarkTheme.NavBg };
        footer.Paint += (s, e) =>
        {
            var g = e.Graphics;
            using var pen = new Pen(DarkTheme.Border, 1);
            g.DrawLine(pen, 0, 0, 230, 0);
        };

        var footerFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Color.Transparent,
            FlowDirection = FlowDirection.TopDown, Padding = new Padding(12, 8, 0, 0)
        };
        footerFlow.Controls.Add(new Label
        {
            Text = $"👤  {Environment.UserName}",
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            ForeColor = DarkTheme.Text, BackColor = Color.Transparent,
            AutoSize = true
        });
        footerFlow.Controls.Add(new Label
        {
            Text = $"✍️  {AppInfo.Author}",
            Font = new Font("Segoe UI", 8f),
            ForeColor = DarkTheme.TextMuted, BackColor = Color.Transparent,
            AutoSize = true
        });
        _lblClock = new Label
        {
            Text = DateTime.Now.ToString("HH:mm:ss"),
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = DarkTheme.TextMuted, BackColor = Color.Transparent,
            AutoSize = true
        };
        footerFlow.Controls.Add(_lblClock);
        footer.Controls.Add(footerFlow);

        // ── F5 hint ──
        var hintPanel = new Panel { Dock = DockStyle.Bottom, Height = 24, BackColor = DarkTheme.NavBg };
        hintPanel.Paint += (s, e) =>
        {
            using var f = new Font("Segoe UI", 7.5f);
            using var b = new SolidBrush(Color.FromArgb(50, 70, 100));
            e.Graphics.DrawString("F5 = odśwież  ·  Ctrl+1–9 = nawigacja", f, b, 8, 5);
        };

        _navPanel.Controls.Add(footer);
        _navPanel.Controls.Add(hintPanel);
        for (int i = btnList.Count - 1; i >= 0; i--)
            _navPanel.Controls.Add(btnList[i]);
        _navPanel.Controls.Add(secLabel);
        _navPanel.Controls.Add(logo);

        _contentPanel = new Panel { Dock = DockStyle.Fill, BackColor = DarkTheme.Bg };

        Controls.Add(_contentPanel);
        Controls.Add(_navPanel);

        SetActiveNavBtn(btnList[0]);
    }

    private void SetActiveNavBtn(Button btn)
    {
        _activeNavBtn?.Invalidate();
        _activeNavBtn = btn;
        btn.Invalidate();
    }

    private void ShowPanel(Control panel)
    {
        _contentPanel.Controls.Clear();
        panel.Dock = DockStyle.Fill;
        _contentPanel.Controls.Add(panel);
    }

    public void NavigateTo(string target)
    {
        switch (target)
        {
            case "dashboard": ShowDashboard();  break;
            case "assets":    ShowAssets();     break;
            case "assign":    ShowAssignments();break;
            case "repairs":   ShowRepairs();    break;
            case "models":    ShowModels();     break;
            case "views":     ShowViews();      break;
            case "users":     ShowUsers();      break;
            case "offices":   ShowOffices();    break;
            case "audit":     ShowAudit();      break;
        }
        if (_navBtns.TryGetValue(target, out var btn))
            SetActiveNavBtn(btn);
    }

    private void ShowDashboard()    { _dashPanel       ??= new DashboardPanel();    ShowPanel(_dashPanel);       _dashPanel.LoadData(); }
    private void ShowAssets()       { _assetsPanel     ??= new AssetsPanel();        ShowPanel(_assetsPanel);     _assetsPanel.LoadData(); }
    private void ShowAssignments()  { _assignmentsPanel??= new AssignmentsPanel();   ShowPanel(_assignmentsPanel);_assignmentsPanel.LoadData(); }
    private void ShowRepairs()      { _repairsPanel    ??= new RepairsPanel();       ShowPanel(_repairsPanel);    _repairsPanel.LoadData(); }
    private void ShowModels()       { _modelsPanel     ??= new LaptopModelsPanel();  ShowPanel(_modelsPanel);     _modelsPanel.LoadData(); }
    private void ShowUsers()        { _usersPanel      ??= new UsersPanel();         ShowPanel(_usersPanel);      _usersPanel.LoadData(); }
    private void ShowOffices()      { _officesPanel    ??= new OfficesPanel();       ShowPanel(_officesPanel);    _officesPanel.LoadData(); }
    private void ShowViews()        { _viewsPanel      ??= new ViewsPanel();         ShowPanel(_viewsPanel);      _viewsPanel.LoadAll(); }
    private void ShowAudit()        { _auditPanel      ??= new AuditLogPanel();      ShowPanel(_auditPanel);      _auditPanel.LoadData(); }
}
