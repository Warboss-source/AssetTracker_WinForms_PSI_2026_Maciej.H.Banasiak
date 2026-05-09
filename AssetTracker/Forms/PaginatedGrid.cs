// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// PaginatedGrid — DataGridView z paginacją (stronicowaniem).
// Dlaczego paginacja? DataGridView z 1000+ wierszami wolno się renderuje.
// PaginatedGrid dzieli dane na strony (domyślnie 50 wierszy) i pokazuje kontrolki nawigacji.
// SetData(lista) ładuje wszystkie dane, wyświetla tylko aktualną stronę.

namespace AssetTracker.Forms;

/// <summary>
/// DataGridView z paskiem paginacji — wyświetla dane stronami.
/// 
/// DLACZEGO PAGINACJA?
/// Przy 500+ assetach lub 885+ przypisaniach ładowanie wszystkiego naraz:
///  - spowalnia renderowanie (DataGridView musi rysować setki wierszy)
///  - zużywa dużo pamięci
///  - UX jest gorszy (użytkownik scrolluje kilometr)
/// Paginacja ładuje np. 50 wierszy i pozwala nawigować między stronami.
/// 
/// UŻYCIE:
///   var grid = new PaginatedGrid();
///   grid.SetData(listaObiektow);  // Przekaż dowolną listę
///   panel.Controls.Add(grid);
/// 
/// Wewnętrzny DataGridView dostępny przez właściwość Grid:
///   grid.Grid.DataBindingComplete += OnBound;  // zdarzenia
///   grid.Grid.Columns["ID"].Visible = false;   // konfiguracja kolumn
/// 
/// LAYOUT:
///   ┌─────────────────────────────────────────────┐
///   │                                             │
///   │         DataGridView (wiersze strony)       │
///   │                                             │
///   ├─────────────────────────────────────────────┤
///   │ ⏮ ◀  Strona 2 / 10  (51–100 z 500)  ▶ ⏭  Wierszy: [50▼] │
///   └─────────────────────────────────────────────┘
/// </summary>
public class PaginatedGrid : UserControl
{
    private readonly DataGridView _grid;
    private readonly Panel _pagingBar;
    private readonly Label _lblInfo;
    private readonly Button _btnFirst, _btnPrev, _btnNext, _btnLast;
    private readonly ComboBox _cboPageSize;

    // Wszystkie dane (pełna lista) — paginacja wycina z niej "okno"
    private System.Collections.IList? _allData;

    private int _currentPage = 1;
    private int _pageSize    = 50; // Domyślnie 50 wierszy na stronę

    /// <summary>Dostęp do wewnętrznego DataGridView (dla kolorowania, konfiguracji kolumn)</summary>
    public DataGridView Grid => _grid;

    public PaginatedGrid()
    {
        Dock = DockStyle.Fill;
        BackColor = DarkTheme.Bg;

        // ── Grid ──
        _grid = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true,
            AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        DarkTheme.ApplyToGrid(_grid);

        // ── Pasek paginacji ──
        _pagingBar = new Panel
        {
            Dock = DockStyle.Bottom, Height = 38,
            BackColor = DarkTheme.NavBg,
            Padding = new Padding(8, 4, 8, 4)
        };

        // Przyciski nawigacji stron
        _btnFirst = NavBtn("⏮"); // Pierwsza strona
        _btnPrev  = NavBtn("◀"); // Poprzednia strona
        _btnNext  = NavBtn("▶"); // Następna strona
        _btnLast  = NavBtn("⏭"); // Ostatnia strona

        _lblInfo = new Label
        {
            AutoSize = true,
            ForeColor = DarkTheme.TextMuted,
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(8, 6, 8, 0)
        };

        var lblSize = new Label
        {
            Text = "Wierszy:", AutoSize = true,
            ForeColor = DarkTheme.TextMuted, BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 9f), Margin = new Padding(16, 6, 4, 0)
        };

        // Selector rozmiaru strony
        _cboPageSize = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, Width = 70,
            BackColor = Color.FromArgb(22, 32, 52), ForeColor = DarkTheme.Text,
            FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f),
            Margin = new Padding(0, 4, 0, 0)
        };
        new[] { "25", "50", "100", "200", "Wszystkie" }.ToList()
            .ForEach(s => _cboPageSize.Items.Add(s));
        _cboPageSize.SelectedIndex = 1; // Domyślnie 50

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent, WrapContents = false
        };
        flow.Controls.AddRange(new Control[] { _btnFirst, _btnPrev, _lblInfo, _btnNext, _btnLast, lblSize, _cboPageSize });
        _pagingBar.Controls.Add(flow);

        // ── Eventy nawigacji ──
        _btnFirst.Click += (s, e) => GoTo(1);
        _btnPrev.Click  += (s, e) => GoTo(_currentPage - 1);
        _btnNext.Click  += (s, e) => GoTo(_currentPage + 1);
        _btnLast.Click  += (s, e) => GoTo(TotalPages());

        // Zmiana rozmiaru strony — wróć do strony 1
        _cboPageSize.SelectedIndexChanged += (s, e) =>
        {
            _pageSize = _cboPageSize.SelectedItem?.ToString() == "Wszystkie"
                ? int.MaxValue
                : int.Parse(_cboPageSize.SelectedItem!.ToString()!);
            _currentPage = 1;
            Render();
        };

        Controls.Add(_grid);
        Controls.Add(_pagingBar);
    }

    /// <summary>
    /// Ładuje dane do gridu i resetuje do strony 1.
    /// Przyjmuje dowolną listę (IList) — działa z List&lt;Asset&gt;, List&lt;object&gt; itd.
    /// </summary>
    public void SetData(System.Collections.IList data)
    {
        _allData = data;
        _currentPage = 1;
        Render();
    }

    private void GoTo(int page)
    {
        int total = TotalPages();
        _currentPage = Math.Max(1, Math.Min(page, total)); // Ogranicz do [1, total]
        Render();
    }

    private int TotalPages()
    {
        if (_allData == null || _allData.Count == 0 || _pageSize == int.MaxValue) return 1;
        return (int)Math.Ceiling((double)_allData.Count / _pageSize);
    }

    /// <summary>
    /// Renderuje bieżącą stronę — wycina fragment z _allData i przekazuje do gridu.
    /// Aktualizuje też etykietę informacyjną i stan przycisków nawigacji.
    /// </summary>
    private void Render()
    {
        if (_allData == null) return;

        int total = TotalPages();
        int count = _allData.Count;
        int start = (_currentPage - 1) * _pageSize;
        int end   = Math.Min(start + _pageSize, count);

        // Wytnij stronę z pełnej listy
        var page = new System.Collections.ArrayList();
        for (int i = start; i < end; i++)
            page.Add(_allData[i]);

        _grid.DataSource = page;

        // Aktualizuj etykietę np. "Strona 2 / 10  (51–100 z 500)"
        _lblInfo.Text = count == 0
            ? "Brak danych"
            : $"Strona {_currentPage} / {total}  ({start + 1}–{end} z {count})";

        // Dezaktywuj przyciski na granicy
        _btnFirst.Enabled = _btnPrev.Enabled = _currentPage > 1;
        _btnNext.Enabled  = _btnLast.Enabled = _currentPage < total;
    }

    private static Button NavBtn(string text) => new Button
    {
        Text = text, Width = 32, Height = 28,
        Margin = new Padding(2, 3, 2, 3),
        BackColor = DarkTheme.Surface2, ForeColor = DarkTheme.Text,
        FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f),
        Cursor = Cursors.Hand
    };
}
