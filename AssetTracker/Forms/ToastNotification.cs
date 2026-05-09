// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// Toast — powiadomienie pop-up w rogu ekranu.
// Toast (static) = wywołanie: Toast.Show(this, 'Zapisano', ToastType.Success)
// ToastForm = właściwa forma z animacją Opacity (fade in/out przez Timer co 16ms).
// TopMost=true = zawsze widoczny nad innymi oknami.
// Auto-close po 3000ms, kliknięcie = natychmiastowe zamknięcie.

namespace AssetTracker.Forms;

/// <summary>
/// Statyczna klasa pomocnicza — pokazuje Toast z dowolnego miejsca w kodzie.
/// 
/// UŻYCIE:
///   Toast.Show(this, "Zapisano pomyślnie", ToastType.Success);
///   Toast.Show(this, "Błąd połączenia",    ToastType.Error);
/// </summary>
public static class Toast
{
    // Referencja do aktualnie wyświetlanego toasta — zamykamy go przed pokazaniem nowego
    private static ToastForm? _current;

    public static void Show(Control owner, string message, ToastType type = ToastType.Info)
    {
        _current?.Close(); // Zamknij poprzedni toast jeśli jeszcze widoczny
        _current = new ToastForm(owner, message, type);
        _current.Show(owner.FindForm()!);
    }
}

/// <summary>Typ toasta — determinuje kolor i ikonę</summary>
public enum ToastType { Success, Error, Warning, Info }

/// <summary>
/// Okno Toast — pojawia się w prawym dolnym rogu ekranu i znika po 3 sekundach.
/// 
/// ANIMACJE:
///   - Fade in:  Opacity 0→1 w 16ms krokach (ok. 200ms całkowite)
///   - Auto-close po 3000ms
///   - Fade out: Opacity 1→0 przed zamknięciem
///   - Klik: natychmiast zamyka z fade out
/// 
/// DLACZEGO WŁASNA FORMA A NIE LABEL?
/// Label nie może być wyświetlony "ponad" innymi kontrolkami.
/// TopMost Form jest zawsze na wierzchu i może mieć Opacity.
/// </summary>
public class ToastForm : Form
{
    private readonly System.Windows.Forms.Timer _timer;     // Auto-close timer
    private readonly System.Windows.Forms.Timer _fadeTimer; // Animacja opacity
    private float _alpha   = 0f;
    private bool  _closing = false;

    public ToastForm(Control owner, string message, ToastType type)
    {
        // Konfiguracja okna — bez ramki, zawsze na wierzchu
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar   = false;
        TopMost         = true;
        StartPosition   = FormStartPosition.Manual;
        BackColor       = DarkTheme.Surface;
        Size            = new Size(380, 52);
        Opacity         = 0; // Start od niewidocznego

        // Kolor i ikona zależne od typu
        var (icon, color) = type switch
        {
            ToastType.Success => ("✔", DarkTheme.Success),
            ToastType.Error   => ("✘", DarkTheme.Danger),
            ToastType.Warning => ("⚠", DarkTheme.Warning),
            _                 => ("ℹ", DarkTheme.Accent)
        };

        // Rysowanie tosta — zaokrąglone rogi, kolorowy pasek po lewej
        Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using var path = RoundedPath(new Rectangle(0, 0, Width - 1, Height - 1), 8);
            using var bg   = new SolidBrush(DarkTheme.Surface);
            g.FillPath(bg, path);
            using var border = new Pen(color, 1);
            g.DrawPath(border, path);

            // Kolorowy pasek po lewej (4px) — wizualny wskaźnik typu
            using var accent = new SolidBrush(color);
            g.FillRectangle(accent, 0, 0, 4, Height);

            // Ikona
            using var icoFont = new Font("Segoe UI", 11, FontStyle.Bold);
            g.DrawString(icon, icoFont, accent, 14, 16);

            // Treść wiadomości
            using var msgFont  = new Font("Segoe UI", 9.5f);
            using var msgBrush = new SolidBrush(DarkTheme.Text);
            g.DrawString(message, msgFont, msgBrush, 36, 17);
        };

        // Pozycja: prawy dolny róg okna właściciela (z marginesem 24/60px)
        var parentForm = owner.FindForm();
        if (parentForm != null)
        {
            var pos = parentForm.Location;
            Location = new Point(
                pos.X + parentForm.Width  - Width  - 24,
                pos.Y + parentForm.Height - Height - 60
            );
        }

        // ── Fade in ──
        _fadeTimer = new System.Windows.Forms.Timer { Interval = 16 }; // ~60fps
        _fadeTimer.Tick += (s, e) =>
        {
            if (!_closing)
            {
                // Pojawia się
                _alpha = Math.Min(1f, _alpha + 0.08f);
                Opacity = _alpha;
                if (_alpha >= 1f) _fadeTimer.Stop();
            }
            else
            {
                // Znika
                _alpha = Math.Max(0f, _alpha - 0.08f);
                Opacity = _alpha;
                if (_alpha <= 0f) { _fadeTimer.Stop(); Close(); }
            }
        };
        _fadeTimer.Start();

        // ── Auto-close po 3 sekundach ──
        _timer = new System.Windows.Forms.Timer { Interval = 3000 };
        _timer.Tick += (s, e) =>
        {
            _timer.Stop();
            _closing = true;   // Uruchom fade out
            _fadeTimer.Start();
        };
        _timer.Start();

        // Klik na toast zamyka go od razu (z fade out)
        Click += (s, e) => { _timer.Stop(); _closing = true; _fadeTimer.Start(); };
    }

    private static System.Drawing.Drawing2D.GraphicsPath RoundedPath(Rectangle r, int radius)
    {
        int d = radius * 2;
        var p = new System.Drawing.Drawing2D.GraphicsPath();
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _timer.Dispose(); _fadeTimer.Dispose(); }
        base.Dispose(disposing);
    }
}
