// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// CrudPanel — abstrakcyjna klasa bazowa (wzorzec Template Method).
// Generuje layout: nagłówek + pasek narzędzi + PaginatedGrid.
// Dostarcza: Dodaj/Edytuj/Usuń/Odśwież, wyszukiwarkę live, potwierdzenie usunięcia.
// Klasy pochodne implementują: LoadData (abstract), ShowAddDialog (abstract),
// ShowEditDialog (abstract), DeleteSelected (abstract).
// Metody wirtualne (opcjonalne override): FilterGrid, OnImportCsv, OnSaveCsvTemplate.

namespace AssetTracker.Forms;

/// <summary>
/// Abstrakcyjna klasa bazowa dla wszystkich paneli CRUD w aplikacji.
/// 
/// WZORZEC: Template Method
/// CrudPanel definiuje SZKIELET operacji (layout + przyciski + eventy),
/// a klasy pochodne implementują SZCZEGÓŁY przez metody abstrakcyjne.
/// 
/// DZIEDZICZĄ Z TEGO:
///   AssetsPanel       → zarządzanie sprzętem
///   UsersPanel        → zarządzanie pracownikami
///   OfficesPanel      → zarządzanie biurami
///   RepairsPanel      → historia napraw
/// 
/// NIE DZIEDZICZĄ (mają własny layout z DarkTabControl):
///   AssignmentsPanel  → ma 3 zakładki (Wszystkie/Na stanie/Wydane)
///   LaptopModelsPanel → ma zakładki per producent
/// 
/// LAYOUT GENEROWANY AUTOMATYCZNIE:
///   ┌─────────────────────────────────────────┐
///   │ Tytuł sekcji (podkreślony akcentem)     │  ← row 0, h=48
///   ├─────────────────────────────────────────┤
///   │ [➕ Dodaj] [✏️ Edytuj] [🗑️ Usuń] 🔍    │  ← row 1, h=50
///   ├─────────────────────────────────────────┤
///   │                                         │
///   │    PaginatedGrid (tabela z paginacją)   │  ← row 2, fill
///   │    ⏮ ◀  Strona 1/10  ▶ ⏭  Wierszy: 50 │
///   └─────────────────────────────────────────┘
/// </summary>
public abstract class CrudPanel : UserControl
{
    // ── Kontrolki dostępne dla klas pochodnych ────────────────────────────────

    /// <summary>Grid z paginacją — SetData() ładuje dane</summary>
    protected PaginatedGrid PaginatedGrid { get; private set; }

    /// <summary>Skrót do wewnętrznego DataGridView (dla kolorowania wierszy itd.)</summary>
    protected DataGridView Grid => PaginatedGrid.Grid;

    // Przyciski paska narzędzi
    protected Button BtnAdd        { get; private set; }
    protected Button BtnEdit       { get; private set; }
    protected Button BtnDelete     { get; private set; }
    protected Button BtnRefresh    { get; private set; }
    protected Button BtnImportCsv  { get; private set; }
    protected Button BtnCsvTemplate{ get; private set; }
    protected TextBox TxtSearch    { get; private set; }

    /// <param name="title">Tytuł wyświetlany w nagłówku panelu</param>
    /// <param name="showCsvImport">Czy pokazywać przyciski Import CSV / Szablon CSV</param>
    protected CrudPanel(string title, bool showCsvImport = true)
    {
        Dock = DockStyle.Fill;
        BackColor = DarkTheme.Bg;

        // TableLayoutPanel dzieli okno na 3 wiersze o stałych wysokościach
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1,
            BackColor = DarkTheme.Bg
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));   // Nagłówek
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));   // Toolbar
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // Grid (reszta)

        // ── Nagłówek z tytułem ──
        var header = new Panel { Dock = DockStyle.Fill, BackColor = DarkTheme.Bg };
        header.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Tytuł
            using var font = new Font("Segoe UI", 14, FontStyle.Bold);
            using var brush = new SolidBrush(DarkTheme.Text);
            g.DrawString(title, font, brush, 16, 8);

            // Podkreślenie kolorem akcentu — wizualny element brandingu
            using var pen = new Pen(DarkTheme.Accent, 2);
            float w = g.MeasureString(title, font).Width;
            g.DrawLine(pen, 16, 44, 16 + w, 44);
        };
        layout.Controls.Add(header, 0, 0);

        // ── Pasek narzędzi ──
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.FromArgb(20, 30, 50),
            Padding = new Padding(8, 8, 0, 0)
        };

        // Przyciski akcji — kolory zgodne z konwencją UX (zielony=dodaj, niebieski=edytuj, czerwony=usuń)
        BtnAdd         = MakeBtn("➕ Dodaj",      DarkTheme.Success);
        BtnEdit        = MakeBtn("✏️ Edytuj",      DarkTheme.Accent);
        BtnDelete      = MakeBtn("🗑️ Usuń",        DarkTheme.Danger);
        BtnRefresh     = MakeBtn("🔄 Odśwież",     DarkTheme.Surface2);
        BtnImportCsv   = MakeBtn("📥 Import CSV",  Color.FromArgb(109, 40, 217));
        BtnCsvTemplate = MakeBtn("📄 Szablon CSV", DarkTheme.Surface2);

        // Pole wyszukiwania live — filtruje widoczne wiersze bez zapytania do bazy
        TxtSearch = new TextBox
        {
            Width = 200, Height = 30, Margin = new Padding(20, 4, 0, 0),
            PlaceholderText = "🔍 Szukaj...",
            BackColor = Color.FromArgb(22, 32, 52), ForeColor = DarkTheme.Text,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5f)
        };
        // TextChanged wywołuje FilterGrid() przy każdym wpisaniu znaku
        TxtSearch.TextChanged += (s, e) => FilterGrid(TxtSearch.Text);

        toolbar.Controls.AddRange(new Control[] { BtnAdd, BtnEdit, BtnDelete, BtnRefresh });
        if (showCsvImport)
            toolbar.Controls.AddRange(new Control[] { BtnImportCsv, BtnCsvTemplate });
        toolbar.Controls.Add(TxtSearch);
        layout.Controls.Add(toolbar, 0, 1);

        // ── Grid z paginacją ──
        // PaginatedGrid opakowuje DataGridView + pasek nawigacji po stronach
        PaginatedGrid = new PaginatedGrid { Dock = DockStyle.Fill };
        layout.Controls.Add(PaginatedGrid, 0, 2);
        Controls.Add(layout);

        // ── Podpięcie eventów przycisków ──
        // LoadData() wywołujemy PO ShowAddDialog/ShowEditDialog żeby odświeżyć dane
        BtnAdd.Click        += (s, e) => { ShowAddDialog();  LoadData(); };
        BtnEdit.Click       += (s, e) => { ShowEditDialog(); LoadData(); };
        BtnDelete.Click     += (s, e) => { if (ConfirmDelete()) { DeleteSelected(); LoadData(); } };
        BtnRefresh.Click    += (s, e) => LoadData();
        BtnImportCsv.Click  += (s, e) => OnImportCsv();
        BtnCsvTemplate.Click+= (s, e) => OnSaveCsvTemplate();

        // Skrót klawiszowy: Delete na gridzie = usuń zaznaczony wiersz
        Grid.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Delete && Grid.CurrentRow != null)
                if (ConfirmDelete()) { DeleteSelected(); LoadData(); }
        };

        // Podwójny klik na wierszu = otwórz dialog edycji
        Grid.CellDoubleClick += (s, e) =>
        {
            if (e.RowIndex >= 0) { ShowEditDialog(); LoadData(); }
        };
    }

    private static Button MakeBtn(string text, Color back) => new Button
    {
        Text = text, Height = 32, AutoSize = true, Margin = new Padding(3, 0, 3, 0),
        BackColor = back, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand
    };

    /// <summary>
    /// Pokazuje okno potwierdzenia usunięcia.
    /// Domyślny przycisk to "Nie" — zapobiega przypadkowemu usunięciu.
    /// </summary>
    private bool ConfirmDelete()
    {
        if (Grid.CurrentRow == null) return false;
        return MessageBox.Show(
            "Na pewno usunąć wybrany rekord?\nTej operacji nie można cofnąć.",
            "Potwierdź usunięcie",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    // ── Metody abstrakcyjne — klasy pochodne MUSZĄ je zaimplementować ─────────

    /// <summary>Pobiera dane z bazy i wyświetla w gridzie. Wywoływana przy starcie i po każdej operacji.</summary>
    public abstract void LoadData();

    /// <summary>Otwiera dialog dodawania nowego rekordu</summary>
    protected abstract void ShowAddDialog();

    /// <summary>Otwiera dialog edycji zaznaczonego rekordu</summary>
    protected abstract void ShowEditDialog();

    /// <summary>Usuwa zaznaczony rekord z bazy</summary>
    protected abstract void DeleteSelected();

    // ── Metody wirtualne — klasy pochodne MOGĄ je nadpisać ───────────────────

    /// <summary>Filtruje wiersze gridu na podstawie tekstu wyszukiwania</summary>
    protected virtual void FilterGrid(string text) { }

    /// <summary>Obsługuje import z pliku CSV</summary>
    protected virtual void OnImportCsv() { }

    /// <summary>Zapisuje szablon CSV z przykładowymi danymi</summary>
    protected virtual void OnSaveCsvTemplate() { }

    // ── Metody pomocnicze dla klas pochodnych ────────────────────────────────

    /// <summary>Pokazuje MessageBox z błędem</summary>
    protected void ShowError(Exception ex) =>
        MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);

    /// <summary>Pokazuje Toast notification o sukcesie (zamiast MessageBox)</summary>
    protected void ShowSuccess(string msg) =>
        Toast.Show(this, msg, ToastType.Success);

    /// <summary>
    /// Pokazuje wynik importu CSV.
    /// Jeśli wszystko OK → Toast.
    /// Jeśli były błędy → MessageBox z listą błędów per wiersz.
    /// </summary>
    protected void ShowImportResult(int count, List<string> errors)
    {
        if (errors.Count == 0)
            Toast.Show(this, $"Zaimportowano {count} rekordów.", ToastType.Success);
        else
        {
            string msg = $"Zaimportowano {count} rekordów.\n\nBłędy ({errors.Count}):\n"
                + string.Join("\n", errors.Take(10));
            MessageBox.Show(msg, "Wynik importu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
