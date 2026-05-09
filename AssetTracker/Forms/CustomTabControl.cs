// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// DarkTabControl — własna implementacja zakładek bez systemowych białych pasków.
// Budowa: FlowLayoutPanel (przyciski zakładek) + Panel (zawartość).
// Przełączenie: zmiana Visible stron + kolory przycisków (Accent/Surface2).
// UpdateTabTitle(index, text) — dynamiczne liczniki w tytułach zakładek.

namespace AssetTracker.Forms;

/// <summary>
/// Własna implementacja zakładek (tab control) bez systemowych białych pasków.
/// 
/// DLACZEGO NIE UŻYWAMY TabControl Z WINFORMS?
/// Systemowy TabControl rysuje biały pasek ponad zakładkami który jest
/// renderowany przez Windows i nie daje się usunąć żadną właściwością.
/// Nawet TabAppearance.FlatButtons i OwnerDrawFixed nie pomagają w pełni.
/// 
/// NASZE ROZWIĄZANIE:
/// Zamiast TabControl budujemy własny "tab" z dwóch elementów:
///
///   ┌──────────────────────────────────────────┐
///   │ [Zakładka 1] [Zakładka 2] [Zakładka 3]   │  ← FlowLayoutPanel z Button[]
///   ├──────────────────────────────────────────┤
///   │                                          │
///   │         Zawartość aktywnej zakładki      │  ← Panel, pokazuje/ukrywa strony
///   │                                          │
///   └──────────────────────────────────────────┘
///
/// Każda "strona" to zwykły Panel z Visible=false/true.
/// Aktywna zakładka = przycisk z kolorem Accent, reszta = Surface2.
/// </summary>
public class DarkTabControl : UserControl
{
    // Pasek z przyciskami zakładek
    private readonly FlowLayoutPanel _tabBar;

    // Obszar zawartości — tu wyświetlana jest aktywna strona
    private readonly Panel _content;

    // Lista par: przycisk zakładki ↔ strona zawartości
    private readonly List<(Button btn, Control page)> _tabs = new();

    // Indeks aktualnie wybranej zakładki (-1 = żadna)
    private int _selectedIndex = -1;

    /// <summary>Indeks aktywnej zakładki (0-based)</summary>
    public int SelectedIndex => _selectedIndex;

    /// <summary>Wywoływany gdy użytkownik przełącza zakładkę</summary>
    public event EventHandler? SelectedIndexChanged;

    public DarkTabControl()
    {
        Dock = DockStyle.Fill;
        BackColor = DarkTheme.Bg;

        // Pasek zakładek — ciemne tło, przyciski bez odstępów
        _tabBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 38,
            BackColor = DarkTheme.NavBg,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0),
            Margin = new Padding(0)
        };

        // Panel zawartości — wypełnia resztę miejsca
        _content = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = DarkTheme.Surface,
            Padding = new Padding(0)
        };

        // Kolejność: Fill najpierw, potem Top (WinForms dock działa odwrotnie)
        Controls.Add(_content);
        Controls.Add(_tabBar);
    }

    /// <summary>
    /// Dodaje nową zakładkę.
    /// Pierwsza dodana zakładka jest automatycznie aktywowana.
    /// 
    /// Przykład użycia:
    ///   _tabs.AddTab("📋  Wszystkie", pagePanel);
    ///   _tabs.AddTab("📦  Na stanie", stockPanel);
    /// </summary>
    public void AddTab(string title, Control page)
    {
        int index = _tabs.Count;

        // Tworzenie przycisku zakładki
        var btn = new Button
        {
            Text = title,
            Height = 38,
            AutoSize = true,
            Padding = new Padding(14, 0, 14, 0),
            Margin = new Padding(0),
            FlatStyle = FlatStyle.Flat,
            BackColor = DarkTheme.Surface2,  // Domyślnie nieaktywny
            ForeColor = DarkTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.FlatAppearance.BorderColor = DarkTheme.NavBg;
        btn.Click += (s, e) => SelectTab(index);

        // Strona jest domyślnie ukryta — pokaże się po SelectTab
        page.Dock = DockStyle.Fill;
        page.Visible = false;

        _tabs.Add((btn, page));
        _tabBar.Controls.Add(btn);
        _content.Controls.Add(page);

        // Pierwsza zakładka aktywna od razu
        if (_tabs.Count == 1) SelectTab(0);
    }

    /// <summary>
    /// Aktualizuje tekst istniejącej zakładki.
    /// Używane do dynamicznych liczników: "📋 Wszystkie (885)"
    /// </summary>
    public void UpdateTabTitle(int index, string title)
    {
        if (index >= 0 && index < _tabs.Count)
            _tabs[index].btn.Text = title;
    }

    /// <summary>
    /// Przełącza na wskazaną zakładkę.
    /// Podświetla aktywny przycisk i pokazuje odpowiednią stronę.
    /// </summary>
    public void SelectTab(int index)
    {
        if (index < 0 || index >= _tabs.Count) return;

        for (int i = 0; i < _tabs.Count; i++)
        {
            bool selected = i == index;
            // Aktywna zakładka = kolor Accent (indigo), reszta = szare
            _tabs[i].btn.BackColor = selected ? DarkTheme.Accent : DarkTheme.Surface2;
            _tabs[i].btn.ForeColor = selected ? Color.White : DarkTheme.TextMuted;
            // Pokazuj/ukrywaj strony (tylko jedna widoczna naraz)
            _tabs[i].page.Visible = selected;
        }

        _selectedIndex = index;
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Usuwa wszystkie zakładki — używane przed przeładowaniem danych.
    /// Np. w LaptopModelsPanel gdy odświeżamy zakładki per producent.
    /// </summary>
    public void ClearTabs()
    {
        _tabs.Clear();
        _tabBar.Controls.Clear();
        _content.Controls.Clear();
        _selectedIndex = -1;
    }
}
