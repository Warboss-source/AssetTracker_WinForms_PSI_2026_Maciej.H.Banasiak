// ============================================================================
// DarkTheme.cs — paleta kolorów i stałe aplikacji
//
// Autor: Maciej H. Banasiak
// Projekt: Asset Tracker — PSI 2025/2026
//
// DWIE KLASY W TYM PLIKU:
//   AppInfo    — stałe tekstowe aplikacji (nazwa, autor, wersja)
//   DarkTheme  — centralna paleta kolorów dark mode
//
// DLACZEGO CENTRALNA PALETA?
// Gdybym chciał zmienić kolor przycisku "Dodaj" z zielonego na niebieski,
// musiałbym szukać Color.FromArgb(34, 197, 94) w dziesiątkach miejsc w kodzie.
// Zamiast tego zmieniam JEDEN wpis tutaj — wszystkie przyciski aktualizują się.
//
// SKĄD TE KOLORY?
// Paleta jest wzorowana na Tailwind CSS (framework CSS dla stron webowych).
// Slate = szaro-niebieski odcień dla teł i powierzchni
// Indigo = odcień fioletowo-niebieski jako kolor wiodący (akcent)
// ============================================================================

namespace AssetTracker.Forms;

/// <summary>
/// Stałe informacje o aplikacji — używane w tytułach okien, stopkach, logach.
/// Zmiana tutaj automatycznie aktualizuje wszystkie miejsca wyświetlające te dane.
/// </summary>
public static class AppInfo
{
    public const string Author   = "Maciej H. Banasiak";   // Autor projektu
    public const string AppName  = "Asset Tracker";         // Nazwa aplikacji
    public const string SubTitle = "IT Equipment Manager";  // Podtytuł
    public const string Version  = "1.0";
    public static string FullCredit => $"{AppName} v{Version}  ·  {Author}";
}

/// <summary>
/// Centralna paleta kolorów dark mode dla całej aplikacji.
///
/// STRUKTURA PALET (od najciemniejszego do najjaśniejszego):
///
///   Bg       (#0F172A) — najciemniejsze tło, główne okno aplikacji  → slate-950
///   NavBg    (#0A0F1E) — jeszcze ciemniejszy sidebar (dla kontrastu)
///   Surface  (#1E293B) — tło kart, paneli, DataGridView             → slate-800
///   Surface2 (#334155) — tło przycisków drugorzędnych               → slate-700
///   Accent   (#6366F1) — kolor wiodący (indigo) — aktywne zakładki  → indigo-500
///
/// KOLORY STATUSÓW:
///   Success (#22C55E) — sprzęt na stanie, import OK, sukces         → green-500
///   Warning (#EAB308) — gwarancja wygasa, pending_return            → yellow-500
///   Danger  (#EF4444) — zagubiony sprzęt, błąd, usuń               → red-500
///   Info    (#38BDF8) — sprzęt wydany (given)                       → sky-400
/// </summary>
public static class DarkTheme
{
    // ── Tła ──────────────────────────────────────────────────────────────────
    /// <summary>Główne tło aplikacji — najciemniejszy kolor</summary>
    public static readonly Color Bg       = Color.FromArgb(15,  23,  42);   // slate-950 #0F172A

    /// <summary>Tło sidebara — jeszcze ciemniejsze niż Bg dla wizualnego kontrastu</summary>
    public static readonly Color NavBg    = Color.FromArgb(10,  15,  30);   // #0A0F1E

    /// <summary>Tło kart, paneli, DataGridView — lekko jaśniejsze od Bg</summary>
    public static readonly Color Surface  = Color.FromArgb(30,  41,  59);   // slate-800 #1E293B

    /// <summary>Tło przycisków drugorzędnych, separatorów, alternatywnych wierszy</summary>
    public static readonly Color Surface2 = Color.FromArgb(51,  65,  85);   // slate-700 #334155

    /// <summary>Kolor obramowań, separatorów poziomych w gridach</summary>
    public static readonly Color Border   = Color.FromArgb(51,  65,  85);   // slate-700

    // ── Akcent ───────────────────────────────────────────────────────────────
    /// <summary>Kolor wiodący — aktywne zakładki, focus inputów, przyciski primary</summary>
    public static readonly Color Accent   = Color.FromArgb(99,  102, 241);  // indigo-500 #6366F1

    /// <summary>Ciemniejszy akcent — dla efektu hover na przyciskach</summary>
    public static readonly Color AccentHov= Color.FromArgb(79,  70,  229);  // indigo-600 #4F46E5

    // ── Tekst ─────────────────────────────────────────────────────────────────
    /// <summary>Główny kolor tekstu — nagłówki, wartości w gridach (niemal biały)</summary>
    public static readonly Color Text     = Color.FromArgb(241, 245, 249);  // slate-100 #F1F5F9

    /// <summary>Wyciszony tekst — etykiety, podpisy, opisy, skróty klawiszowe</summary>
    public static readonly Color TextMuted= Color.FromArgb(148, 163, 184);  // slate-400 #94A3B8

    // ── Statusy ───────────────────────────────────────────────────────────────
    /// <summary>Kolor sukcesu — sprzęt na stanie (stock), import OK, zapis pomyślny</summary>
    public static readonly Color Success  = Color.FromArgb(34,  197, 94);   // green-500 #22C55E

    /// <summary>Kolor ostrzeżenia — gwarancja wygasa wkrótce, pending_return</summary>
    public static readonly Color Warning  = Color.FromArgb(234, 179, 8);    // yellow-500 #EAB308

    /// <summary>Kolor błędu/zagrożenia — sprzęt lost/missing, wygasła gwarancja, usuń</summary>
    public static readonly Color Danger   = Color.FromArgb(239, 68,  68);   // red-500 #EF4444

    /// <summary>Kolor informacyjny — sprzęt wydany pracownikowi (given)</summary>
    public static readonly Color Info     = Color.FromArgb(56,  189, 248);  // sky-400 #38BDF8

    // ── Nawigacja (sidebar) ───────────────────────────────────────────────────
    /// <summary>Kolor aktywnego/hovered przycisku w sidebarze</summary>
    public static readonly Color NavHover = Color.FromArgb(30,  58,  138);  // blue-900

    /// <summary>Kolor tekstu nieaktywnych przycisków nawigacji</summary>
    public static readonly Color NavText  = Color.FromArgb(186, 200, 230);

    // ── Metody pomocnicze ─────────────────────────────────────────────────────

    /// <summary>
    /// Aplikuje ciemny styl wizualny na DataGridView.
    ///
    /// DLACZEGO METODA ZAMIAST RĘCZNEGO USTAWIANIA?
    /// W aplikacji mamy ~7 DataGridView (sprzęt, pracownicy, biura, naprawy itd.).
    /// Zamiast powtarzać 15 linii kodu w każdym panelu — wywołujemy tę metodę.
    /// Jeśli zmienimy styl — zmiana działa wszędzie od razu.
    ///
    /// KLUCZOWE USTAWIENIA:
    ///   EnableHeadersVisualStyles = false — WYŁĄCZ domyślny Windows styl nagłówków.
    ///   Bez tego nagłówki zawsze mają kolor systemowy (szary/niebieski) i
    ///   ignorują ustawienie ColumnHeadersDefaultCellStyle.BackColor.
    ///   RowHeadersVisible = false — ukrywa szare prostokąty po lewej stronie wierszy.
    /// </summary>
    public static void ApplyToGrid(DataGridView grid)
    {
        grid.BackgroundColor                           = Surface;
        grid.GridColor                                 = Border;
        grid.DefaultCellStyle.BackColor                = Surface;
        grid.DefaultCellStyle.ForeColor                = Text;
        grid.DefaultCellStyle.SelectionBackColor       = Accent;     // zaznaczony wiersz = indigo
        grid.DefaultCellStyle.SelectionForeColor       = Color.White;
        // Co drugi wiersz trochę ciemniejszy — ułatwia czytanie długich tabel
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(22, 32, 52);
        grid.AlternatingRowsDefaultCellStyle.ForeColor = Text;
        // Nagłówki kolumn
        grid.ColumnHeadersDefaultCellStyle.BackColor   = NavBg;
        grid.ColumnHeadersDefaultCellStyle.ForeColor   = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font        = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        grid.EnableHeadersVisualStyles                 = false;      // KLUCZOWE — patrz wyżej
        grid.BorderStyle                               = BorderStyle.None;
        grid.RowHeadersVisible                         = false;      // Ukryj szare nagłówki wierszy
        grid.Font                                      = new Font("Segoe UI", 9.5f);
        grid.CellBorderStyle                           = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.RowTemplate.Height                        = 32;         // Wyższe wiersze = lepsze UX
    }

    /// <summary>
    /// Rekurencyjnie aplikuje dark mode na kontrolkę i wszystkie jej dzieci.
    /// Używana przez panele które nie mają własnego custom paintingu.
    ///
    /// WAŻNE: NIE wywołuj na panelach z własnym DrawItem (DarkTabControl) —
    /// nadpisałoby ich niestandardowe rysowanie zakładek.
    ///
    /// Kolejność if/else ma znaczenie — bardziej szczegółowe typy PRZED bazowymi.
    /// FlowLayoutPanel dziedziczy po Panel, więc musi być PRZED Panel.
    /// </summary>
    public static void ApplyToPanel(Control parent)
    {
        parent.BackColor = Surface;
        parent.ForeColor = Text;
        foreach (Control c in parent.Controls)
            ApplyControl(c);
    }

    private static void ApplyControl(Control c)
    {
        if (c is DataGridView dg)
        {
            ApplyToGrid(dg);
        }
        else if (c is FlowLayoutPanel flp)  // PRZED Panel — dziedziczy po Panel!
        {
            flp.BackColor = Color.FromArgb(20, 30, 50);
            ApplyToPanel(flp);
        }
        else if (c is Panel pnl)
        {
            pnl.BackColor = Surface;
            ApplyToPanel(pnl);
        }
        else if (c is Button btn)
        {
            // Nie nadpisuj przycisków z własnym kolorem (Dodaj=zielony, Usuń=czerwony)
            if (btn.BackColor == SystemColors.Control || btn.BackColor == Color.White)
            {
                btn.BackColor = Surface2;
                btn.ForeColor = Text;
            }
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = NavHover;
        }
        else if (c is ComboBox cb)
        {
            cb.BackColor = Color.FromArgb(22, 32, 52);
            cb.ForeColor = Text;
        }
        else if (c is TextBox tb)
        {
            tb.BackColor = Color.FromArgb(22, 32, 52);
            tb.ForeColor = Text;
            tb.BorderStyle = BorderStyle.FixedSingle;
        }
        else if (c is NumericUpDown nud)
        {
            nud.BackColor = Color.FromArgb(22, 32, 52);
            nud.ForeColor = Text;
        }
        else if (c is DateTimePicker dtp)
        {
            dtp.CalendarMonthBackground = Surface;
            dtp.CalendarForeColor       = Text;
            dtp.BackColor               = Color.FromArgb(22, 32, 52);
        }
        else if (c is CheckBox chk)
        {
            chk.BackColor = Color.Transparent;
            chk.ForeColor = Text;
        }
        else if (c is Label lbl)
        {
            lbl.BackColor = Color.Transparent;
            lbl.ForeColor = Text;
        }
        else
        {
            c.BackColor = Surface;
            c.ForeColor = Text;
            ApplyToPanel(c);
        }
    }
}
