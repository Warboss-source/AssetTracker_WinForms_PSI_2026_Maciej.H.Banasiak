// ============================================================================
// ConnectionForm.cs — okno logowania do bazy danych PostgreSQL
//
// Autor: Maciej H. Banasiak
// Projekt: Asset Tracker — PSI 2025/2026
//
// TO JEST PIERWSZE OKNO które widzi użytkownik po uruchomieniu aplikacji.
//
// ZADANIE:
// Zbiera dane połączenia (host, port, nazwa bazy, użytkownik, hasło)
// i przekazuje je do Database.Configure(). Po pomyślnym połączeniu
// zwraca DialogResult.OK — wtedy Program.cs uruchamia MainForm.
//
// BUDOWANIE UI W KODZIE (bez designera .NET):
// Zamiast przeciągać kontrolki w Visual Studio Designer, buduję UI ręcznie
// w metodzie BuildUI(). Ma to plusy:
//   + Pełna kontrola nad każdym pikselem
//   + Zaokrąglone rogi, gradienty, własny wygląd
//   + Kod wersjonuje się normalnie (XML designera bywa problematyczny)
// Minus: wymaga więcej kodu.
//
// CUSTOM DRAWING (Graphics API):
// WinForms nie obsługuje zaokrąglonych rogów ani gradientów natywnie.
// Używamy zdarzenia Paint + obiektów Graphics, Pen, Brush, GraphicsPath.
// GraphicsPath pozwala tworzyć dowolne kształty (np. zaokrąglony prostokąt).
// ============================================================================

using AssetTracker.Data;

namespace AssetTracker.Forms;

public class ConnectionForm : Form
{
    // Pola tekstowe na dane połączenia — inicjalizowane jako null!
    // "null!" = mówi kompilatorowi "wiem że to null teraz, ale zainicjalizuję przed użyciem"
    private TextBox txtHost = null!, txtPort = null!, txtDb = null!,
                    txtUser = null!, txtPassword = null!;
    private Button btnTest = null!, btnOk = null!, btnCancel = null!;
    private Label  lblStatus = null!;  // Komunikat statusu (sukces/błąd)
    private Panel  _card = null!;       // Panel centralny z formularzem

    public ConnectionForm()
    {
        Text            = $"{AppInfo.AppName} — Połączenie z bazą";
        Size            = new Size(1366, 860);
        MinimumSize     = new Size(1100, 650);
        StartPosition   = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox     = true;
        BackColor       = DarkTheme.Bg;
        BuildUI();
    }

    /// <summary>
    /// Buduje cały interfejs użytkownika programowo.
    ///
    /// STRUKTURA LAYOUTU:
    ///   Form (gradient tło)
    ///   └── wrapper Panel (centrujący kartę)
    ///       └── _card Panel (formularz 520×640px, zaokrąglone rogi)
    ///           ├── pnlHeader (logo + tytuł, 162px)
    ///           ├── txtHost, txtPort, txtDb, txtUser, txtPassword (pola)
    ///           ├── lblStatus (komunikat testu)
    ///           └── btnTest, btnOk, btnCancel (przyciski na dole)
    /// </summary>
    private void BuildUI()
    {
        // Gradient na tle całego okna (od DarkTheme.Bg do ciemniejszego niebieskiego)
        // Paint = zdarzenie rysowania tła — wywołuje się przy każdym odświeżeniu okna
        Paint += (s, e) =>
        {
            using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                ClientRectangle,
                DarkTheme.Bg,
                Color.FromArgb(20, 30, 55),
                System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal);
            e.Graphics.FillRectangle(brush, ClientRectangle);
        };

        // Wrapper — Panel który centruje kartę i reaguje na zmianę rozmiaru okna
        var wrapper = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        wrapper.Paint += (s, e) =>
        {
            using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                wrapper.ClientRectangle,
                DarkTheme.Bg, Color.FromArgb(20, 30, 55),
                System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal);
            e.Graphics.FillRectangle(brush, wrapper.ClientRectangle);
        };

        // Karta centralna — stały rozmiar, zaokrąglone rogi
        const int cardW = 520;
        const int cardH = 640;

        _card = new Panel { Width = cardW, Height = cardH, BackColor = DarkTheme.Surface };

        // Paint karty — wypełnienie + obramowanie z zaokrąglonymi rogami
        _card.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var fill = new SolidBrush(DarkTheme.Surface);
            FillRoundedRect(e.Graphics, fill, new Rectangle(0, 0, _card.Width, _card.Height), 16);
            DrawRoundedRect(e.Graphics, new Pen(DarkTheme.Border, 1),
                new Rectangle(0, 0, _card.Width - 1, _card.Height - 1), 16);
        };

        // Centrowanie karty przy zmianie rozmiaru okna
        void CenterCard()
        {
            _card.Left = (wrapper.Width  - cardW) / 2;
            _card.Top  = (wrapper.Height - cardH) / 2;
        }
        wrapper.Resize += (s, e) => CenterCard();
        Load           += (s, e) => CenterCard();  // Pierwsze centrowanie

        // ── Header karty (logo + tytuł) ──────────────────────────────────────
        var pnlHeader = new Panel { Left = 0, Top = 0, Width = cardW, Height = 162, BackColor = Color.Transparent };
        pnlHeader.Paint += (s, e) =>
        {
            var g  = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int cx = cardW / 2;

            // Kółko z gradientem jako logo
            using var gradBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(cx - 36, 18, 72, 72),
                Color.FromArgb(80, 99, 102, 241),   // półprzezroczysty indigo
                Color.FromArgb(40, 79, 70, 229),
                System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal);
            g.FillEllipse(gradBrush, cx - 36, 18, 72, 72);

            // Obramowanie kółka
            using var circlePen = new Pen(DarkTheme.Accent, 2f);
            g.DrawEllipse(circlePen, cx - 36, 18, 72, 72);

            // Litera "V" jako ikona programu (od "Vaultis" — pierwowzór)
            using var vFont  = new Font("Segoe UI", 28, FontStyle.Bold);
            using var vBrush = new SolidBrush(Color.White);
            using var sf     = new StringFormat
                { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("V", vFont, vBrush, new RectangleF(cx - 36, 18, 72, 72), sf);
        };

        // Tytuł aplikacji i podtytuł
        pnlHeader.Controls.Add(new Label
        {
            Text      = AppInfo.AppName,
            Font      = new Font("Segoe UI", 28, FontStyle.Bold),
            ForeColor = Color.White, BackColor = Color.Transparent,
            Left = 0, Top = 90, Width = cardW, Height = 44,
            TextAlign = ContentAlignment.MiddleCenter
        });
        pnlHeader.Controls.Add(new Label
        {
            Text      = $"{AppInfo.SubTitle}  ·  Połącz z bazą PostgreSQL",
            Font      = new Font("Segoe UI", 9.5f),
            ForeColor = DarkTheme.TextMuted, BackColor = Color.Transparent,
            Left = 0, Top = 136, Width = cardW, Height = 22,
            TextAlign = ContentAlignment.MiddleCenter
        });
        _card.Controls.Add(pnlHeader);

        // ── Pola formularza ───────────────────────────────────────────────────
        // Hasło domyślne = PSI_Zaliczenie_2026_Maciej_Banasiak (zgodne z docker-compose.yml)
        int y = 166;
        txtHost     = AddField(_card, "HOST",        "localhost",                        ref y);
        txtPort     = AddField(_card, "PORT",        "5432",                             ref y);
        txtDb       = AddField(_card, "BAZA DANYCH", "asset_tracker",                   ref y);
        txtUser     = AddField(_card, "UŻYTKOWNIK",  "asset_user",                      ref y);
        txtPassword = AddField(_card, "HASŁO",       "PSI_Zaliczenie_2026_Maciej_Banasiak", ref y, true);

        // Etykieta statusu — pojawia się po "Testuj" lub przy błędzie logowania
        lblStatus = new Label
        {
            Left = 20, Top = y + 8, Width = cardW - 40, Height = 24,
            Text = "", Font = new Font("Segoe UI", 9f),
            ForeColor = DarkTheme.TextMuted, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleCenter
        };
        _card.Controls.Add(lblStatus);

        // ── Przyciski ─────────────────────────────────────────────────────────
        int btnY = cardH - 60;

        btnTest   = MakeBtn("Testuj połączenie", DarkTheme.Surface2, DarkTheme.TextMuted);
        btnOk     = MakeBtn("🔌  Połącz",        DarkTheme.Accent,   Color.White);
        btnCancel = MakeBtn("Anuluj",            DarkTheme.NavBg,    DarkTheme.TextMuted);

        btnTest.Left   = 20;  btnTest.Top   = btnY; btnTest.Width   = 180; btnTest.Height = 40;
        btnOk.Left     = 210; btnOk.Top     = btnY; btnOk.Width     = 150; btnOk.Height   = 40;
        btnCancel.Left = 370; btnCancel.Top = btnY; btnCancel.Width  = 130; btnCancel.Height = 40;
        btnCancel.DialogResult = DialogResult.Cancel; // Anuluj = zamknij okno

        btnTest.Click += BtnTest_Click;
        btnOk.Click   += BtnOk_Click;

        _card.Controls.Add(btnTest);
        _card.Controls.Add(btnOk);
        _card.Controls.Add(btnCancel);

        wrapper.Controls.Add(_card);
        Controls.Add(wrapper);
    }

    /// <summary>
    /// Tworzy jedno pole formularza — etykieta nad + TextBox z custom wyglądem.
    /// Parametr ref y = aktualna pozycja Y, metoda przesuwa ją w dół po dodaniu pola.
    /// </summary>
    private TextBox AddField(Panel parent, string labelText, string defaultValue,
                              ref int y, bool isPassword = false)
    {
        // Etykieta nad polem
        var lbl = new Label
        {
            Text = labelText,
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            ForeColor = DarkTheme.Accent, BackColor = Color.Transparent,
            Left = 18, Top = y, Width = 414, Height = 16
        };

        // Wrapper wokół TextBox — daje nam zaokrąglone obramowanie
        var wrap = new Panel
        {
            Left = 18, Top = y + 18, Width = 414, Height = 40,
            BackColor = DarkTheme.Bg
        };
        // Rysuj obramowanie wrappera
        wrap.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            DrawRoundedRect(e.Graphics, new Pen(DarkTheme.Border, 1),
                new Rectangle(0, 0, wrap.Width - 1, wrap.Height - 1), 7);
        };

        var tb = new TextBox
        {
            Left = 12, Top = 10, Width = 386, Text = defaultValue,
            Font = new Font("Segoe UI", 10.5f),
            ForeColor = Color.White, BackColor = DarkTheme.Bg,
            BorderStyle = BorderStyle.None  // Obramowanie robimy przez wrap.Paint
        };
        if (isPassword) tb.PasswordChar = '●';

        // Podświetl obramowanie gdy TextBox jest aktywny (ma focus)
        tb.Enter += (s, e) => { wrap.Paint += HighlightBorder; wrap.Invalidate(); };
        tb.Leave += (s, e) => { wrap.Paint -= HighlightBorder; wrap.Invalidate(); };

        wrap.Controls.Add(tb);
        parent.Controls.Add(lbl);
        parent.Controls.Add(wrap);

        y += 68; // Przesuń Y w dół o wysokość pola + margines
        return tb;
    }

    /// <summary>
    /// Handler malowania aktywnego obramowania (kolor Accent zamiast Border).
    /// Dodawany/usuwany dynamicznie przy Enter/Leave pola tekstowego.
    /// </summary>
    private void HighlightBorder(object? s, PaintEventArgs e)
    {
        if (s is not Panel p) return;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        DrawRoundedRect(e.Graphics, new Pen(DarkTheme.Accent, 1.5f),
            new Rectangle(0, 0, p.Width - 1, p.Height - 1), 7);
    }

    private static Button MakeBtn(string text, Color back, Color fore)
    {
        var b = new Button
        {
            Text = text, BackColor = back, ForeColor = fore,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(back, 0.15f);
        return b;
    }

    // ── Event handlery przycisków ─────────────────────────────────────────────

    private void BtnTest_Click(object? sender, EventArgs e)
    {
        // DoEvents() pozwala WinForms przetworzyć oczekujące zdarzenia UI
        // (w tym odświeżyć etykietę "Łączenie...") zanim zablokujemy wątek UI
        lblStatus.Text      = "⏳ Łączenie...";
        lblStatus.ForeColor = DarkTheme.TextMuted;
        Application.DoEvents();

        Configure();  // Zbuduj connection string z danych w polach
        bool ok = Database.TestConnection();

        lblStatus.Text      = ok ? "✔  Połączenie udane" : "✘  Błąd — sprawdź dane";
        lblStatus.ForeColor = ok ? DarkTheme.Success : DarkTheme.Danger;
    }

    private void BtnOk_Click(object? sender, EventArgs e)
    {
        lblStatus.Text      = "⏳ Łączenie...";
        lblStatus.ForeColor = DarkTheme.TextMuted;
        Application.DoEvents();

        Configure();
        if (Database.TestConnection())
        {
            DialogResult = DialogResult.OK;  // Sygnalizuje Program.cs że można uruchomić MainForm
            Close();
        }
        else
        {
            lblStatus.Text      = "✘  Nie można połączyć z bazą";
            lblStatus.ForeColor = DarkTheme.Danger;
        }
    }

    /// <summary>
    /// Przekazuje dane z pól tekstowych do Database.Configure().
    /// TryParse dla portu — jeśli użytkownik wpisał tekst, używamy 5432 (domyślny port PG).
    /// </summary>
    private void Configure()
    {
        if (!int.TryParse(txtPort.Text, out int port)) port = 5432;
        Database.Configure(txtHost.Text, port, txtDb.Text, txtUser.Text, txtPassword.Text);
    }

    // ── Pomocnicze metody rysowania ───────────────────────────────────────────

    /// <summary>
    /// Tworzy GraphicsPath w kształcie prostokąta z zaokrąglonymi rogami.
    /// GraphicsPath = ścieżka składająca się z linii i łuków.
    /// FillPath/DrawPath używa tej ścieżki do wypełniania i rysowania kształtu.
    /// </summary>
    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle r, int radius)
    {
        int d = radius * 2;  // Średnica łuku = 2 * promień
        var path = new System.Drawing.Drawing2D.GraphicsPath();
        // Dodajemy 4 łuki — po jednym w każdym rogu
        // AddArc(x, y, width, height, startAngle, sweepAngle)
        path.AddArc(r.Left,       r.Top,        d, d, 180, 90);  // Lewy górny
        path.AddArc(r.Right - d,  r.Top,        d, d, 270, 90);  // Prawy górny
        path.AddArc(r.Right - d,  r.Bottom - d, d, d,   0, 90);  // Prawy dolny
        path.AddArc(r.Left,       r.Bottom - d, d, d,  90, 90);  // Lewy dolny
        path.CloseFigure();  // Zamknij ścieżkę łącząc ostatni punkt z pierwszym
        return path;
    }

    private static void DrawRoundedRect(System.Drawing.Graphics g, Pen pen, Rectangle r, int radius)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var path = RoundedPath(r, radius);
        g.DrawPath(pen, path);  // Rysuje kontur
    }

    private static void FillRoundedRect(System.Drawing.Graphics g, Brush brush, Rectangle r, int radius)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var path = RoundedPath(r, radius);
        g.FillPath(brush, path);  // Wypełnia wnętrze
    }
}
