// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// AssignmentsPanel i RepairsPanel — zarządzanie przypisaniami i naprawami.
// AssignmentsPanel używa DarkTabControl (3 zakładki: Wszystkie/Na stanie/Wydane).
// ReturnAsset: nie usuwa rekordu — ustawia returned_at=NOW() (historia zachowana).
// RepairsPanel: StatusPanel pokazuje podsumowanie kosztów per asset.

using AssetTracker.Data;
using AssetTracker.Models;

namespace AssetTracker.Forms;

// ══════════════════════════════════════════════════════════════════════════════
// ASSIGNMENTS PANEL — własny layout z TabControl (nie dziedziczy CrudPanel)
// ══════════════════════════════════════════════════════════════════════════════
public class AssignmentsPanel : UserControl
{
    private List<AssetAssignment> _allAssignments = new();
    private List<Asset> _allAssets = new();

    // Trzy gridy — jeden per zakładka
    private DataGridView _gridAll = null!;
    private DataGridView _gridStock = null!;
    private DataGridView _gridGiven = null!;

    private DarkTabControl _tabs = null!;
    private TextBox _txtSearch = null!;

    public AssignmentsPanel()
    {
        Dock = DockStyle.Fill;
        BuildLayout();
    }

    private void BuildLayout()
    {
        BackColor = DarkTheme.Bg;

        // ── Nagłówek ──
        var header = new Label
        {
            Text = "🔗 Przypisania sprzętu",
            Font = new Font("Segoe UI", 13, FontStyle.Bold),
            ForeColor = DarkTheme.Text,
            BackColor = DarkTheme.Bg,
            Dock = DockStyle.Top, Height = 48,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0)
        };

        // ── Toolbar ──
        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, Height = 50,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.FromArgb(20, 30, 50),
            Padding = new Padding(8, 8, 0, 0)
        };

        var btnAdd    = MakeBtn("➕ Dodaj przypisanie", DarkTheme.Success);
        var btnReturn = MakeBtn("↩ Zwróć sprzęt",      DarkTheme.Accent);
        var btnDelete = MakeBtn("🗑️ Usuń",              DarkTheme.Danger);
        var btnRefresh= MakeBtn("🔄 Odśwież",           DarkTheme.Surface2);

        _txtSearch = new TextBox
        {
            Width = 200, Height = 28,
            Margin = new Padding(20, 4, 0, 0),
            PlaceholderText = "🔍 Szukaj...",
            BackColor = Color.FromArgb(22, 32, 52),
            ForeColor = DarkTheme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9.5f)
        };
        _txtSearch.TextChanged += (s, e) => ApplySearch(_txtSearch.Text);

        toolbar.Controls.AddRange(new Control[] { btnAdd, btnReturn, btnDelete, btnRefresh, _txtSearch });

        btnAdd.Click    += (s, e) => { using var d = new AssignmentAddDialog(); if (d.ShowDialog() == DialogResult.OK) LoadData(); };
        btnReturn.Click += (s, e) => ReturnSelected();
        btnDelete.Click += (s, e) => DeleteSelected();
        btnRefresh.Click+= (s, e) => LoadData();

        // ── Własny DarkTabControl — bez systemowych białych pasków ──
        _tabs = new DarkTabControl { Dock = DockStyle.Fill };

        _gridAll   = MakeGrid();
        _gridStock = MakeGrid();
        _gridGiven = MakeGrid();

        var pageAll   = new Panel { BackColor = DarkTheme.Surface }; pageAll.Controls.Add(_gridAll);
        var pageStock = new Panel { BackColor = DarkTheme.Surface }; pageStock.Controls.Add(_gridStock);
        var pageGiven = new Panel { BackColor = DarkTheme.Surface }; pageGiven.Controls.Add(_gridGiven);

        _tabs.AddTab("📋  Wszystkie przypisania", pageAll);
        _tabs.AddTab("📦  Sprzęt na stanie",       pageStock);
        _tabs.AddTab("👤  Sprzęt wydany",           pageGiven);

        Controls.Add(_tabs);
        Controls.Add(toolbar);
        Controls.Add(header);
    }

    // ── Ładowanie danych ──────────────────────────────────────────────────────
    public void LoadData()
    {
        try
        {
            _allAssignments = Repository.GetAssignments();
            _allAssets      = Repository.GetAssets();
            ApplySearch(_txtSearch.Text);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ApplySearch(string text)
    {
        // Filtruj przypisania
        var assignments = string.IsNullOrWhiteSpace(text) ? _allAssignments :
            _allAssignments.Where(a =>
                a.SerialNumber.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                a.UserName.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                (a.OfficeName?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

        // Filtruj assety
        var assets = string.IsNullOrWhiteSpace(text) ? _allAssets :
            _allAssets.Where(a =>
                a.SerialNumber.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                a.ModelDisplay.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                (a.OfficeName?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

        BindAssignmentsGrid(_gridAll,   assignments);
        BindStockGrid(_gridStock,       assets.Where(a => a.Status == "stock").ToList());
        BindGivenGrid(_gridGiven,       assets.Where(a => a.Status == "given" || a.Status == "pending_return").ToList());

        UpdateTabTitles(assignments, assets);
    }

    private void UpdateTabTitles(List<AssetAssignment> assignments, List<Asset> assets)
    {
        int stock = assets.Count(a => a.Status == "stock");
        int given = assets.Count(a => a.Status == "given" || a.Status == "pending_return");

        _tabs.UpdateTabTitle(0, $"📋  Wszystkie ({assignments.Count})");
        _tabs.UpdateTabTitle(1, $"📦  Na stanie ({stock})");
        _tabs.UpdateTabTitle(2, $"👤  Wydane ({given})");
    }

    // ── Bind: zakładka Wszystkie ──────────────────────────────────────────────
    private void BindAssignmentsGrid(DataGridView grid, List<AssetAssignment> data)
    {
        grid.DataBindingComplete -= OnAssignmentGridBound;
        grid.DataSource = data.Select(a => new
        {
            ID        = a.Id,
            Nr_seryjny= a.SerialNumber,
            Pracownik = a.UserName,
            Biuro     = a.OfficeName,
            Przypisano= a.AssignedAt.ToString("yyyy-MM-dd HH:mm"),
            Zwrócono  = a.ReturnedAt?.ToString("yyyy-MM-dd HH:mm") ?? "—",
            Przez     = a.AssignedBy,
            Notatki   = a.Notes,
            Stan      = a.ReturnedAt == null ? "✅ Aktywne" : "↩ Zwrócone"
        }).ToList();
        if (grid.Columns.Contains("ID")) grid.Columns["ID"].Visible = false;
        grid.DataBindingComplete += OnAssignmentGridBound;
    }

    private void OnAssignmentGridBound(object? sender, DataGridViewBindingCompleteEventArgs e)
    {
        if (sender is not DataGridView grid) return;
        foreach (DataGridViewRow row in grid.Rows)
        {
            var stan = row.Cells["Stan"].Value?.ToString() ?? "";
            if (stan.Contains("Aktywne"))
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(220, 255, 220);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(0, 100, 0);
            }
            else
            {
                row.DefaultCellStyle.BackColor = Color.White;
                row.DefaultCellStyle.ForeColor = Color.FromArgb(130, 130, 130);
            }
        }
    }

    // ── Bind: zakładka Na stanie ──────────────────────────────────────────────
    private void BindStockGrid(DataGridView grid, List<Asset> data)
    {
        grid.DataBindingComplete -= OnStockGridBound;
        grid.DataSource = data.Select(a => new
        {
            ID         = a.AssetId,
            Nr_seryjny = a.SerialNumber,
            Model      = a.ModelDisplay,
            MAC        = a.MacAddress,
            Biuro      = a.OfficeName,
            Zakupiono  = a.PurchasedAt?.ToString("yyyy-MM-dd") ?? "—",
            Notatki    = a.Notes
        }).ToList();
        if (grid.Columns.Contains("ID")) grid.Columns["ID"].Visible = false;
        grid.DataBindingComplete += OnStockGridBound;
    }

    private void OnStockGridBound(object? sender, DataGridViewBindingCompleteEventArgs e)
    {
        if (sender is not DataGridView grid) return;
        foreach (DataGridViewRow row in grid.Rows)
        {
            row.DefaultCellStyle.BackColor = Color.FromArgb(240, 255, 240);
            row.DefaultCellStyle.ForeColor = Color.FromArgb(0, 80, 0);
        }
    }

    // ── Bind: zakładka Wydane ─────────────────────────────────────────────────
    private void BindGivenGrid(DataGridView grid, List<Asset> data)
    {
        grid.DataBindingComplete -= OnGivenGridBound;
        grid.DataSource = data.Select(a => new
        {
            ID            = a.AssetId,
            Nr_seryjny    = a.SerialNumber,
            Model         = a.ModelDisplay,
            MAC           = a.MacAddress,
            Status        = a.Status == "pending_return" ? "⏳ Oczekuje zwrotu" : "👤 Wydany",
            Użytkownik    = a.CurrentUserName,
            Biuro         = a.OfficeName,
            Zakupiono     = a.PurchasedAt?.ToString("yyyy-MM-dd") ?? "—",
            Notatki       = a.Notes
        }).ToList();
        if (grid.Columns.Contains("ID")) grid.Columns["ID"].Visible = false;
        grid.DataBindingComplete += OnGivenGridBound;
    }

    private void OnGivenGridBound(object? sender, DataGridViewBindingCompleteEventArgs e)
    {
        if (sender is not DataGridView grid) return;
        foreach (DataGridViewRow row in grid.Rows)
        {
            var status = row.Cells["Status"].Value?.ToString() ?? "";
            if (status.Contains("Oczekuje"))
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(255, 245, 220);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(160, 80, 0);
            }
            else
            {
                row.DefaultCellStyle.BackColor = Color.FromArgb(230, 240, 255);
                row.DefaultCellStyle.ForeColor = Color.FromArgb(0, 40, 120);
            }
        }
    }

    // ── Akcje przycisków ──────────────────────────────────────────────────────
    private void ReturnSelected()
    {
        // Działa na zakładce "Wszystkie" — szuka aktywnego przypisania
        var grid = ActiveGrid();
        if (grid == null || grid.CurrentRow == null) return;

        // Na zakładce "Wszystkie" — zwrot przez przypisanie
        if (grid == _gridAll)
        {
            var idCell = grid.CurrentRow.Cells["ID"];
            if (idCell?.Value == null) return;
            int id = (int)idCell.Value;
            var aa = _allAssignments.FirstOrDefault(a => a.Id == id);
            if (aa == null) return;
            if (aa.ReturnedAt != null)
            {
                MessageBox.Show("To przypisanie jest już zakończone.", "Informacja", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using var dlg = new ReturnAssetDialog(aa);
            if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            return;
        }

        // Na zakładce "Wydane" — znajdź aktywne przypisanie dla wybranego assetu
        if (grid == _gridGiven)
        {
            var idCell = grid.CurrentRow.Cells["ID"];
            if (idCell?.Value == null) return;
            int assetId = (int)idCell.Value;
            var aa = _allAssignments.FirstOrDefault(a => a.AssetId == assetId && a.ReturnedAt == null);
            if (aa == null) { MessageBox.Show("Nie znaleziono aktywnego przypisania dla tego assetu."); return; }
            using var dlg = new ReturnAssetDialog(aa);
            if (dlg.ShowDialog() == DialogResult.OK) LoadData();
            return;
        }

        MessageBox.Show("Wybierz przypisanie z zakładki 'Wszystkie' lub asset z zakładki 'Wydane'.",
            "Informacja", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void DeleteSelected()
    {
        var grid = ActiveGrid();
        if (grid?.CurrentRow == null) return;
        if (MessageBox.Show("Na pewno usunąć wybrany rekord?", "Usuń",
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try
        {
            int id = (int)grid.CurrentRow.Cells["ID"].Value;
            if (grid == _gridAll)
                Repository.DeleteAssignment(id);
            else
                Repository.DeleteAsset(id); // stock / given — usuwa asset (rzadkie)
            LoadData();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private DataGridView? ActiveGrid() => _tabs.SelectedIndex switch
    {
        0 => _gridAll,
        1 => _gridStock,
        2 => _gridGiven,
        _ => null
    };

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static Button MakeBtn(string text, Color back) => new Button
    {
        Text = text, Height = 32, AutoSize = true, Margin = new Padding(3, 0, 3, 0),
        BackColor = back, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand
    };

    private static DataGridView MakeGrid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        };
        DarkTheme.ApplyToGrid(g);
        return g;
    }
}

// ── Dialog: Nowe przypisanie ──────────────────────────────────────────────────
public class AssignmentAddDialog : Form
{
    private static void ApplyDark(Control c) => DialogDark.ApplyDark(c);
    private ComboBox cboUser, cboOffice;
    private TextBox txtSearch = null!, txtAssignedBy, txtNotes;
    private ListBox lstAssets = null!;
    private Label lblAssetInfo = null!, lblWarning = null!;
    private List<Asset> _stockAssets = new();
    private int _selectedAssetId = 0;

    public AssignmentAddDialog()
    {
        Text = "Nowe przypisanie sprzętu";
        Size = new Size(540, 540); StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        BackColor = DarkTheme.Bg; ForeColor = DarkTheme.Text;

        _stockAssets = Repository.GetAssets().Where(a => a.Status == "stock").ToList();
        var users = Repository.GetUsers(true);
        var offices = Repository.GetOffices(true);

        int y = 16;
        void AddLbl(string lbl, Control ctrl, int h = 32) {
            Controls.Add(new Label { Text = lbl, Left = 20, Top = y + 3, Width = 140,
                BackColor = Color.Transparent, ForeColor = DarkTheme.TextMuted,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
            ctrl.Left = 170; ctrl.Top = y; ctrl.Width = 320;
            ApplyDark(ctrl); Controls.Add(ctrl); y += h + 6;
        }

        // ── Szukaj sprzętu ──
        Controls.Add(new Label { Text = "SPRZĘT (NA STANIE)", Left = 20, Top = y,
            Width = 420, BackColor = Color.Transparent,
            ForeColor = DarkTheme.TextMuted, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
        y += 20;

        // Pole wyszukiwania
        txtSearch = new TextBox
        {
            Left = 20, Top = y, Width = 420, Height = 30,
            PlaceholderText = "🔍  Wpisz nr seryjny lub nazwę modelu...",
            BackColor = Color.FromArgb(22, 32, 52), ForeColor = DarkTheme.Text,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10f)
        };
        Controls.Add(txtSearch);
        y += 36;

        // Lista wyników
        lstAssets = new ListBox
        {
            Left = 20, Top = y, Width = 420, Height = 110,
            BackColor = Color.FromArgb(22, 32, 52), ForeColor = DarkTheme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI Mono", 9.5f),
            IntegralHeight = false
        };
        Controls.Add(lstAssets);
        y += 116;

        // Info o wybranym assecie
        lblAssetInfo = new Label
        {
            Left = 20, Top = y, Width = 420, Height = 22,
            BackColor = Color.Transparent, ForeColor = DarkTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
            Text = "Wybierz sprzęt z listy powyżej"
        };
        Controls.Add(lblAssetInfo);
        y += 28;

        // Separator
        var sep = new Panel { Left = 20, Top = y, Width = 420, Height = 1, BackColor = DarkTheme.Border };
        Controls.Add(sep);
        y += 12;

        // ── Pozostałe pola ──
        AddLbl("Pracownik:", cboUser = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        users.ForEach(u => cboUser.Items.Add(new ComboItem(u.UserId, u.FullName)));

        lblWarning = new Label
        {
            Left = 20, Top = y, Width = 460, Height = 0,
            BackColor = Color.FromArgb(40, 234, 179, 8),
            ForeColor = DarkTheme.Warning,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Padding = new Padding(8, 4, 0, 0), Visible = false
        };
        Controls.Add(lblWarning);

        // Wypełnij listę
        RefreshAssetList("");

        // Wyszukiwanie live
        txtSearch.TextChanged += (s, e) => RefreshAssetList(txtSearch.Text);

        // Wybór z listy
        lstAssets.SelectedIndexChanged += (s, e) =>
        {
            if (lstAssets.SelectedItem is Asset a)
            {
                _selectedAssetId = a.AssetId;
                lblAssetInfo.Text = $"✔  {a.SerialNumber}  ·  {a.ModelDisplay}  ·  Biuro: {a.OfficeName ?? "—"}";
                lblAssetInfo.ForeColor = DarkTheme.Success;
            }
        };

        // Zaznacz pierwszy jeśli jest
        if (lstAssets.Items.Count > 0) lstAssets.SelectedIndex = 0;

        AddLbl("Pracownik:", cboUser = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        users.ForEach(u => cboUser.Items.Add(new ComboItem(u.UserId, u.FullName)));

        lblWarning = new Label
        {
            Left = 20, Top = y, Width = 420, Height = 0,
            BackColor = Color.FromArgb(40, 234, 179, 8),
            ForeColor = DarkTheme.Warning,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Padding = new Padding(8, 4, 0, 0),
            Visible = false
        };
        Controls.Add(lblWarning);

        cboUser.SelectedIndexChanged += (s, e) =>
        {
            if (cboUser.SelectedItem is not ComboItem ci) return;
            var usr = users.FirstOrDefault(u => u.UserId == ci.Id);
            // Auto-ustaw biuro
            if (usr?.OfficeId != null)
                for (int i = 0; i < cboOffice.Items.Count; i++)
                    if (cboOffice.Items[i] is ComboItem oi && oi.Id == usr.OfficeId!.Value)
                    { cboOffice.SelectedIndex = i; break; }
            // Ostrzeżenie o limicie assetów
            int activeCount = Repository.GetAssignments()
                .Count(a => a.UserId == ci.Id && a.ReturnedAt == null);
            if (activeCount >= 2)
            {
                lblWarning.Text    = $"  ⚠  Pracownik ma już {activeCount} przypisania — wpisz powód w Notatkach!";
                lblWarning.Height  = 26;
                lblWarning.Visible = true;
            }
            else
            {
                lblWarning.Height  = 0;
                lblWarning.Visible = false;
            }
        };

        AddLbl("Biuro docelowe:", cboOffice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        cboOffice.Items.Add(new ComboItem(0, "(wg biura pracownika)"));
        offices.ForEach(o => cboOffice.Items.Add(new ComboItem(o.OfficeId, $"[{o.Code}] {o.Name}")));
        cboOffice.SelectedIndex = 0;

        string currentUser = GetCurrentWindowsUser();
        AddLbl("Przypisane przez:", txtAssignedBy = new TextBox { Text = currentUser });
        AddLbl("Notatki:", txtNotes = new TextBox());

        // Panel dolny — warning + przyciski razem, warning przesuwa przyciski w dół
        var bottomPanel = new FlowLayoutPanel
        {
            Left = 0, Top = y + 4, Width = 520,
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0)
        };

        lblWarning = new Label
        {
            Width = 476, Height = 0,
            Margin = new Padding(20, 0, 0, 6),
            BackColor = Color.FromArgb(40, 234, 179, 8),
            ForeColor = DarkTheme.Warning,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Padding = new Padding(8, 5, 0, 0),
            Visible = false
        };

        var btnRow = new FlowLayoutPanel
        {
            Width = 520, Height = 44, AutoSize = false,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.Transparent,
            Padding = new Padding(20, 4, 0, 0),
            Margin = new Padding(0)
        };

        var btnOk = new Button { Text = "Przypisz", Width = 110, Height = 34, BackColor = DarkTheme.Success, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand, Margin = new Padding(0, 0, 8, 0) };
        var btnCancel = new Button { Text = "Anuluj", Width = 90, Height = 34, BackColor = DarkTheme.Surface2, ForeColor = DarkTheme.TextMuted, FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel, Margin = new Padding(0) };
        btnOk.FlatAppearance.BorderSize = 0; btnCancel.FlatAppearance.BorderSize = 0;
        btnOk.Click += Save;
        btnRow.Controls.Add(btnOk); btnRow.Controls.Add(btnCancel);

        bottomPanel.Controls.Add(lblWarning);
        bottomPanel.Controls.Add(btnRow);
        Controls.Add(bottomPanel);

        if (cboUser.Items.Count > 0) cboUser.SelectedIndex = 0;
    }

    private void RefreshAssetList(string filter)
    {
        lstAssets.BeginUpdate();
        lstAssets.Items.Clear();
        var filtered = string.IsNullOrWhiteSpace(filter)
            ? _stockAssets
            : _stockAssets.Where(a =>
                a.SerialNumber.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                a.ModelDisplay.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                (a.OfficeName?.Contains(filter, StringComparison.OrdinalIgnoreCase) ?? false))
              .ToList();

        foreach (var a in filtered)
            lstAssets.Items.Add(a);

        lstAssets.EndUpdate();

        // Przywróć zaznaczenie jeśli możliwe
        if (_selectedAssetId > 0)
        {
            for (int i = 0; i < lstAssets.Items.Count; i++)
                if (lstAssets.Items[i] is Asset a && a.AssetId == _selectedAssetId)
                { lstAssets.SelectedIndex = i; return; }
        }
        if (lstAssets.Items.Count > 0) lstAssets.SelectedIndex = 0;
        else { _selectedAssetId = 0; lblAssetInfo.Text = "Brak sprzętu spełniającego kryteria"; lblAssetInfo.ForeColor = DarkTheme.Danger; }
    }

    private static string GetCurrentWindowsUser() => AppInfo.Author;

    private void Save(object? s, EventArgs e)
    {
        if (_selectedAssetId == 0) { MessageBox.Show("Wybierz sprzęt z listy."); txtSearch.Focus(); return; }
        if (cboUser.SelectedItem is not ComboItem user) { MessageBox.Show("Wybierz pracownika."); return; }
        if (string.IsNullOrWhiteSpace(txtAssignedBy.Text)) { MessageBox.Show("Pole 'Przypisane przez' nie może być puste."); return; }
        // Walidacja limitu assetów
        if (cboUser.SelectedItem is ComboItem userCheck2)
        {
            int activeCount = Repository.GetAssignments()
                .Count(a => a.UserId == userCheck2.Id && a.ReturnedAt == null);
            if (activeCount >= 2 && string.IsNullOrWhiteSpace(txtNotes.Text))
            {
                var _msg = "Ten pracownik ma juz " + activeCount + " aktywne przypisania. Trzeci asset wymaga podania powodu w polu Notatki.";
                MessageBox.Show(_msg, "Wymagany powod", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtNotes.Focus();
                return;
            }
        }
        int? officeId = cboOffice.SelectedItem is ComboItem oi && oi.Id > 0 ? oi.Id : null;
        try
        {
            Repository.InsertAssignment(new AssetAssignment
            {
                AssetId = _selectedAssetId, UserId = user.Id, OfficeId = officeId,
                AssignedAt = DateTime.Now,
                AssignedBy = txtAssignedBy.Text.Trim(),
                Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim()
            });
            DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}

// ── Dialog: Zwrot sprzętu ─────────────────────────────────────────────────────
public class ReturnAssetDialog : Form
{
    private static void ApplyDark(Control c) => DialogDark.ApplyDark(c);
    private readonly AssetAssignment _assignment;
    private ComboBox cboOffice;
    private TextBox txtNotes;

    public ReturnAssetDialog(AssetAssignment assignment)
    {
        _assignment = assignment;
        Text = "Rejestracja zwrotu sprzętu";
        Size = new Size(480, 310); StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        BackColor = DarkTheme.Bg; ForeColor = DarkTheme.Text;

        var offices = Repository.GetOffices(true);
        int y = 18;

        var infoPanel = new Panel { Left = 15, Top = y, Width = 445, Height = 75,
            BackColor = DarkTheme.Surface, BorderStyle = BorderStyle.None };
        infoPanel.Paint += (s, e) => {
            using var pen = new Pen(DarkTheme.Accent, 1);
            e.Graphics.DrawRectangle(pen, 0, 0, infoPanel.Width-1, infoPanel.Height-1);
        };
        infoPanel.Controls.Add(new Label
        {
            Text = $"Sprzęt:       {assignment.SerialNumber}\n" +
                   $"Pracownik:  {assignment.UserName}\n" +
                   $"Przypisano: {assignment.AssignedAt:yyyy-MM-dd HH:mm}",
            Left = 10, Top = 8, Width = 420, Font = new Font("Segoe UI", 9.5f),
            AutoSize = false, Height = 58,
            BackColor = Color.Transparent, ForeColor = DarkTheme.Text
        });
        Controls.Add(infoPanel);
        y += 85;

        void Add(string lbl, Control ctrl) {
            var l = new Label { Text = lbl, Left = 20, Top = y + 3, Width = 140,
                BackColor = Color.Transparent, ForeColor = DarkTheme.TextMuted,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
            ctrl.Left = 170; ctrl.Top = y; ctrl.Width = 260;
            ApplyDark(ctrl);
            Controls.Add(l); Controls.Add(ctrl); y += 38;
        }

        Add("Biuro zwrotu:", cboOffice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        cboOffice.Items.Add(new ComboItem(0, "(pozostaw aktualne)"));
        offices.ForEach(o => cboOffice.Items.Add(new ComboItem(o.OfficeId, $"[{o.Code}] {o.Name}")));
        cboOffice.SelectedIndex = 0;
        if (assignment.OfficeId.HasValue)
            for (int i = 0; i < cboOffice.Items.Count; i++)
                if (cboOffice.Items[i] is ComboItem ci && ci.Id == assignment.OfficeId.Value)
                { cboOffice.SelectedIndex = i; break; }

        Add("Notatki zwrotu:", txtNotes = new TextBox());

        var btnOk = new Button { Text = "✔ Zatwierdź zwrot", Left = 170, Top = y + 8, Width = 155, Height = 34, BackColor = DarkTheme.Accent, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
        var btnCancel = new Button { Text = "Anuluj", Left = 335, Top = y + 8, Width = 90, Height = 34, BackColor = DarkTheme.Surface2, ForeColor = DarkTheme.TextMuted, FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel };
        btnOk.FlatAppearance.BorderSize = 0; btnCancel.FlatAppearance.BorderSize = 0;
        btnOk.Click += Save; Controls.Add(btnOk); Controls.Add(btnCancel);
    }

    private void Save(object? s, EventArgs e)
    {
        int? returnOfficeId = cboOffice.SelectedItem is ComboItem oi && oi.Id > 0 ? oi.Id : null;
        string? notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim();
        try
        {
            Repository.ReturnAsset(_assignment.Id, returnOfficeId, notes);
            DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// REPAIRS PANEL
// ══════════════════════════════════════════════════════════════════════════════
public class RepairsPanel : CrudPanel
{
    private List<RepairHistory> _all = new();
    public RepairsPanel() : base("🔧 Historia napraw", showCsvImport: false) { }

    public override void LoadData()
    {
        try { _all = Repository.GetRepairs(); BindGrid(_all); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void BindGrid(List<RepairHistory> data)
    {
        Grid.DataSource = data.Select(r => new
        {
            ID         = r.RepairId,
            Nr_seryjny = r.SerialNumber,
            Data       = r.RepairDate.ToString("yyyy-MM-dd"),
            Serwis     = r.Vendor,
            Opis       = r.Description,
            Koszt      = r.Cost.HasValue ? r.Cost.Value.ToString("F2") + " PLN" : "—",
            Status     = r.Status,
            Notatki    = r.Notes
        }).ToList();
        if (Grid.Columns.Contains("ID")) Grid.Columns["ID"].Visible = false;
    }

    protected override void FilterGrid(string t) =>
        BindGrid(string.IsNullOrWhiteSpace(t) ? _all :
            _all.Where(r => r.SerialNumber.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                r.Description.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                (r.Vendor?.Contains(t, StringComparison.OrdinalIgnoreCase) ?? false)).ToList());

    protected override void ShowAddDialog() { using var d = new RepairEditDialog(null); if (d.ShowDialog() == DialogResult.OK) LoadData(); }
    protected override void ShowEditDialog()
    {
        if (Grid.CurrentRow == null) return;
        int id = (int)Grid.CurrentRow.Cells["ID"].Value;
        using var d = new RepairEditDialog(_all.First(r => r.RepairId == id));
        if (d.ShowDialog() == DialogResult.OK) LoadData();
    }
    protected override void DeleteSelected()
    {
        if (Grid.CurrentRow == null) return;
        try { Repository.DeleteRepair((int)Grid.CurrentRow.Cells["ID"].Value); }
        catch (Exception ex) { ShowError(ex); }
    }
}

public class RepairEditDialog : Form
{
    private readonly RepairHistory? _repair;
    private ComboBox cboStatus;
    private TextBox txtSearch = null!, txtVendor, txtDesc, txtNotes;
    private ListBox lstAssets = null!;
    private Label lblAssetInfo = null!;
    private NumericUpDown numCost;
    private DateTimePicker dtpDate;
    private List<Asset> _allAssets = new();
    private int _selectedAssetId = 0;

    public RepairEditDialog(RepairHistory? repair)
    {
        _repair = repair;
        Text = repair == null ? "Nowa naprawa" : $"Edytuj naprawę #{repair.RepairId}";
        Size = new Size(520, 560); StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        BackColor = DarkTheme.Bg; ForeColor = DarkTheme.Text;

        _allAssets = Repository.GetAssets();
        int y = 16;

        void AddCtrl(string lbl, Control ctrl, int h = 32) {
            Controls.Add(new Label { Text = lbl, Left = 20, Top = y + 3, Width = 130,
                BackColor = Color.Transparent, ForeColor = DarkTheme.TextMuted,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
            ctrl.Left = 160; ctrl.Top = y; ctrl.Width = 330;
            ctrl.BackColor = Color.FromArgb(22, 32, 52); ctrl.ForeColor = DarkTheme.Text;
            if (ctrl is ComboBox cb) cb.FlatStyle = FlatStyle.Flat;
            Controls.Add(ctrl); y += h + 6;
        }

        // ── Sekcja wyboru sprzętu ──
        Controls.Add(new Label { Text = "SPRZĘT", Left = 20, Top = y, Width = 420,
            BackColor = Color.Transparent, ForeColor = DarkTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
        y += 20;

        txtSearch = new TextBox
        {
            Left = 20, Top = y, Width = 460, Height = 30,
            PlaceholderText = "🔍  Wpisz nr seryjny lub model...",
            BackColor = Color.FromArgb(22, 32, 52), ForeColor = DarkTheme.Text,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 10f)
        };
        Controls.Add(txtSearch);
        y += 36;

        lstAssets = new ListBox
        {
            Left = 20, Top = y, Width = 460, Height = 100,
            BackColor = Color.FromArgb(22, 32, 52), ForeColor = DarkTheme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI Mono", 9f),
            IntegralHeight = false
        };
        Controls.Add(lstAssets);
        y += 106;

        lblAssetInfo = new Label
        {
            Left = 20, Top = y, Width = 460, Height = 20,
            BackColor = Color.Transparent, ForeColor = DarkTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
            Text = "Wybierz sprzęt z listy"
        };
        Controls.Add(lblAssetInfo);
        y += 26;

        var sep = new Panel { Left = 20, Top = y, Width = 460, Height = 1, BackColor = DarkTheme.Border };
        Controls.Add(sep);
        y += 10;

        // ── Pozostałe pola ──
        AddCtrl("Data naprawy:", dtpDate = new DateTimePicker { Format = DateTimePickerFormat.Short, Value = DateTime.Today });
        AddCtrl("Serwis/Vendor:", txtVendor = new TextBox());
        AddCtrl("Status:", cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        new[] { "in_progress", "completed", "cancelled" }.ToList().ForEach(s => cboStatus.Items.Add(s));
        cboStatus.SelectedIndex = 0;
        AddCtrl("Koszt (PLN):", numCost = new NumericUpDown { Minimum = 0, Maximum = 999999, DecimalPlaces = 2 });
        AddCtrl("Opis:", txtDesc = new TextBox { Multiline = true, Height = 55 }, 55);
        AddCtrl("Notatki:", txtNotes = new TextBox());

        var btnOk = new Button { Text = "Zapisz", Left = 270, Top = y + 5, Width = 100, Height = 34,
            BackColor = DarkTheme.Success, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
        var btnCancel = new Button { Text = "Anuluj", Left = 380, Top = y + 5, Width = 100, Height = 34,
            BackColor = DarkTheme.Surface2, ForeColor = DarkTheme.TextMuted, FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel };
        btnOk.FlatAppearance.BorderSize = 0; btnCancel.FlatAppearance.BorderSize = 0;
        btnOk.Click += Save; Controls.Add(btnOk); Controls.Add(btnCancel);

        // Wyszukiwanie live
        RefreshList("");
        txtSearch.TextChanged += (s, e) => RefreshList(txtSearch.Text);
        lstAssets.SelectedIndexChanged += (s, e) =>
        {
            if (lstAssets.SelectedItem is Asset a)
            {
                _selectedAssetId = a.AssetId;
                lblAssetInfo.Text = $"✔  {a.SerialNumber}  ·  {a.ModelDisplay}";
                lblAssetInfo.ForeColor = DarkTheme.Success;
            }
        };

        // Tryb edycji — zaznacz właściwy asset i zablokuj wybór
        if (repair != null)
        {
            _selectedAssetId = repair.AssetId;
            var found = _allAssets.FirstOrDefault(a => a.AssetId == repair.AssetId);
            if (found != null)
            {
                txtSearch.Text = found.SerialNumber;
                RefreshList(found.SerialNumber);
                lblAssetInfo.Text = $"✔  {found.SerialNumber}  ·  {found.ModelDisplay}";
                lblAssetInfo.ForeColor = DarkTheme.Success;
            }
            // Zablokuj zmianę sprzętu w trybie edycji
            txtSearch.ReadOnly = true;
            txtSearch.BackColor = Color.FromArgb(15, 23, 42);
            txtSearch.ForeColor = Color.FromArgb(100, 120, 150);
            lstAssets.Enabled = false;
            lstAssets.BackColor = Color.FromArgb(15, 23, 42);

            dtpDate.Value = repair.RepairDate;
            txtVendor.Text = repair.Vendor ?? "";
            cboStatus.SelectedItem = repair.Status;
            numCost.Value = repair.Cost ?? 0;
            txtDesc.Text = repair.Description;
            txtNotes.Text = repair.Notes ?? "";
        }
        else if (lstAssets.Items.Count > 0)
            lstAssets.SelectedIndex = 0;
    }

    private void RefreshList(string filter)
    {
        lstAssets.BeginUpdate();
        lstAssets.Items.Clear();
        var filtered = string.IsNullOrWhiteSpace(filter)
            ? _allAssets
            : _allAssets.Where(a =>
                a.SerialNumber.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                a.ModelDisplay.Contains(filter, StringComparison.OrdinalIgnoreCase)).ToList();
        foreach (var a in filtered) lstAssets.Items.Add(a);
        lstAssets.EndUpdate();
        if (_selectedAssetId > 0)
            for (int i = 0; i < lstAssets.Items.Count; i++)
                if (lstAssets.Items[i] is Asset a && a.AssetId == _selectedAssetId)
                { lstAssets.SelectedIndex = i; return; }
        if (lstAssets.Items.Count > 0) lstAssets.SelectedIndex = 0;
    }

    private void Save(object? s, EventArgs e)
    {
        if (_selectedAssetId == 0) { MessageBox.Show("Wybierz sprzęt."); return; }
        if (string.IsNullOrWhiteSpace(txtDesc.Text)) { MessageBox.Show("Opis jest wymagany."); return; }
        var rep = new RepairHistory
        {
            RepairId = _repair?.RepairId ?? 0, AssetId = _selectedAssetId,
            RepairDate = dtpDate.Value.Date, Vendor = txtVendor.Text.Trim(),
            Status = cboStatus.SelectedItem?.ToString() ?? "in_progress",
            Cost = numCost.Value > 0 ? numCost.Value : null,
            Description = txtDesc.Text.Trim(),
            Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text.Trim()
        };
        try
        {
            if (_repair == null) Repository.InsertRepair(rep); else Repository.UpdateRepair(rep);
            DialogResult = DialogResult.OK; Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}

// Helper: dark style na kontrolkę dialogu
file static class DialogDark
{
    public static void ApplyDark(Control ctrl)
    {
        ctrl.BackColor = Color.FromArgb(22, 32, 52);
        ctrl.ForeColor = DarkTheme.Text;
        if (ctrl is ComboBox cb) cb.FlatStyle = FlatStyle.Flat;
    }
}

// Helper: ComboBox item z ID
public class ComboItem
{
    public int Id { get; }
    private readonly string _label;
    public ComboItem(int id, string label) { Id = id; _label = label; }
    public override string ToString() => _label;
}
