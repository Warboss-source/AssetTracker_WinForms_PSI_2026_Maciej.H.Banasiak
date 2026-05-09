// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// UsersPanel, OfficesPanel, LaptopModelsPanel — panele dla słowników.
// LaptopModelsPanel: zakładki per producent (dynamicznie tworzone z GetLaptopModels()).
// UsersPanel i OfficesPanel: dziedziczą po CrudPanel.

using AssetTracker.Data;
using AssetTracker.Models;
using AssetTracker.Services;

namespace AssetTracker.Forms;

file static class DlgHelper
{
    public static void DarkForm(Form f)
    {
        f.BackColor = DarkTheme.Bg;
        f.ForeColor = DarkTheme.Text;
    }
    public static void DarkCtrl(Control c)
    {
        c.BackColor = Color.FromArgb(22, 32, 52);
        c.ForeColor = DarkTheme.Text;
        if (c is ComboBox cb) cb.FlatStyle = FlatStyle.Flat;
        if (c is TextBox tb) tb.BorderStyle = BorderStyle.FixedSingle;
    }
    public static Label MakeLabel(string text, int left, int top, int width = 120)
        => new Label { Text = text, Left = left, Top = top, Width = width,
            BackColor = Color.Transparent, ForeColor = DarkTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) };
    public static Button OkBtn(string text, int left, int top, int w = 90, int h = 34)
        => new Button { Text = text, Left = left, Top = top, Width = w, Height = h,
            BackColor = DarkTheme.Success, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
    public static Button CancelBtn(int left, int top, int w = 80, int h = 34)
        => new Button { Text = "Anuluj", Left = left, Top = top, Width = w, Height = h,
            BackColor = DarkTheme.Surface2, ForeColor = DarkTheme.TextMuted,
            FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel };
}

// ══════════════════════════════════════════════════════════════════════════════
// USERS PANEL
// ══════════════════════════════════════════════════════════════════════════════
public class UsersPanel : CrudPanel
{
    private List<User> _all = new();
    public UsersPanel() : base("👥 Pracownicy") { }

    public override void LoadData()
    {
        try { _all = Repository.GetUsers(); BindGrid(_all); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void BindGrid(List<User> data)
    {
        var rows = data.Select(u => new
        {
            ID = u.UserId, Imie_Nazwisko = u.FullName, Email = u.Email,
            Dzial = u.Department, Projekt = u.ProjectCode, Biuro = u.OfficeName,
            Aktywny = u.Active ? "✔ Tak" : "✘ Nie"
        }).ToList<object>();
        PaginatedGrid.SetData(rows);
        if (Grid.Columns.Contains("ID")) Grid.Columns["ID"].Visible = false;
    }

    protected override void FilterGrid(string t) =>
        BindGrid(string.IsNullOrWhiteSpace(t) ? _all :
            _all.Where(u => u.FullName.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                u.Email.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                (u.Department?.Contains(t, StringComparison.OrdinalIgnoreCase) ?? false)).ToList());

    protected override void ShowAddDialog() { using var d = new UserEditDialog(null); d.ShowDialog(); }
    protected override void ShowEditDialog()
    {
        if (Grid.CurrentRow == null) return;
        int id = (int)Grid.CurrentRow.Cells["ID"].Value;
        using var d = new UserEditDialog(_all.First(u => u.UserId == id)); d.ShowDialog();
    }
    protected override void DeleteSelected()
    {
        if (Grid.CurrentRow == null) return;
        try { Repository.DeleteUser((int)Grid.CurrentRow.Cells["ID"].Value); }
        catch (Exception ex) { ShowError(ex); }
    }
    protected override void OnImportCsv()
    {
        using var dlg = new OpenFileDialog { Filter = "CSV|*.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var (c, e) = CsvImportService.ImportUsers(dlg.FileName);
        ShowImportResult(c, e); LoadData();
    }
    protected override void OnSaveCsvTemplate()
    {
        using var dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "users_template.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, CsvImportService.GetUserCsvTemplate());
        MessageBox.Show("Szablon zapisany.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

public class UserEditDialog : Form
{
    private readonly User? _user;
    private TextBox txtName, txtEmail, txtDept, txtProject;
    private ComboBox cboOffice;
    private CheckBox chkActive;

    public UserEditDialog(User? user)
    {
        _user = user;
        Text = user == null ? "Nowy pracownik" : $"Edytuj: {user.FullName}";
        Size = new Size(440, 360); StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        DlgHelper.DarkForm(this);

        var offices = Repository.GetOffices(true);
        int y = 20;
        void Add(string lbl, Control ctrl) {
            Controls.Add(DlgHelper.MakeLabel(lbl, 20, y + 3, 110));
            ctrl.Left = 140; ctrl.Top = y; ctrl.Width = 270; DlgHelper.DarkCtrl(ctrl); Controls.Add(ctrl); y += ctrl.Height + 10;
        }
        Add("Imię i nazwisko:", txtName = new TextBox());
        Add("E-mail:", txtEmail = new TextBox());
        Add("Dział:", txtDept = new TextBox());
        Add("Kod projektu:", txtProject = new TextBox { PlaceholderText = "np. PRJ-IT-2024" });
        Add("Biuro:", cboOffice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        cboOffice.Items.Add("(brak)"); offices.ForEach(o => cboOffice.Items.Add(o));
        chkActive = new CheckBox { Text = "Aktywny", Left = 140, Top = y, Checked = true, BackColor = Color.Transparent, ForeColor = DarkTheme.Text }; Controls.Add(chkActive); y += 34;

        var btnOk = DlgHelper.OkBtn("Zapisz", 220, y + 5, 90, 34);
        var btnCancel = DlgHelper.CancelBtn(320, y + 5, 90, 34);
        btnOk.Click += Save; Controls.Add(btnOk); Controls.Add(btnCancel);

        if (user != null)
        {
            txtName.Text = user.FullName; txtEmail.Text = user.Email; txtDept.Text = user.Department ?? "";
            txtProject.Text = user.ProjectCode ?? "";
            chkActive.Checked = user.Active;
            var o = offices.FirstOrDefault(x => x.OfficeId == user.OfficeId);
            cboOffice.SelectedItem = o as object ?? cboOffice.Items[0];
        }
        else cboOffice.SelectedIndex = 0;
    }

    private void Save(object? s, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtEmail.Text))
        { MessageBox.Show("Imię/nazwisko i email są wymagane."); return; }
        var office = cboOffice.SelectedItem as Office;
        var u = new User { UserId = _user?.UserId ?? 0, FullName = txtName.Text.Trim(), Email = txtEmail.Text.Trim(), Department = txtDept.Text.Trim(), ProjectCode = string.IsNullOrWhiteSpace(txtProject.Text) ? null : txtProject.Text.Trim(), OfficeId = office?.OfficeId, Active = chkActive.Checked };
        try { if (_user == null) Repository.InsertUser(u); else Repository.UpdateUser(u); DialogResult = DialogResult.OK; Close(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// OFFICES PANEL
// ══════════════════════════════════════════════════════════════════════════════
public class OfficesPanel : CrudPanel
{
    private List<Office> _all = new();
    public OfficesPanel() : base("🏢 Biura") { }

    public override void LoadData()
    {
        try { _all = Repository.GetOffices(); BindGrid(_all); }
        catch (Exception ex) { ShowError(ex); }
    }

    private void BindGrid(List<Office> data)
    {
        var rows = data.Select(o => new
        {
            ID = o.OfficeId, Kod = o.Code, Nazwa = o.Name, Miasto = o.City,
            Kraj = o.Country, Ulica = o.Street, Kod_pocztowy = o.PostalCode,
            Kontakt = o.ContactPerson, Email = o.ContactEmail, Telefon = o.ContactPhone,
            Aktywne = o.Active ? "✔ Tak" : "✘ Nie"
        }).ToList<object>();
        PaginatedGrid.SetData(rows);
        if (Grid.Columns.Contains("ID")) Grid.Columns["ID"].Visible = false;
    }

    protected override void FilterGrid(string t) =>
        BindGrid(string.IsNullOrWhiteSpace(t) ? _all :
            _all.Where(o => o.Code.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                o.Name.Contains(t, StringComparison.OrdinalIgnoreCase) ||
                o.City.Contains(t, StringComparison.OrdinalIgnoreCase)).ToList());

    protected override void ShowAddDialog() { using var d = new OfficeEditDialog(null); d.ShowDialog(); }
    protected override void ShowEditDialog()
    {
        if (Grid.CurrentRow == null) return;
        int id = (int)Grid.CurrentRow.Cells["ID"].Value;
        using var d = new OfficeEditDialog(_all.First(o => o.OfficeId == id)); d.ShowDialog();
    }
    protected override void DeleteSelected()
    {
        if (Grid.CurrentRow == null) return;
        try { Repository.DeleteOffice((int)Grid.CurrentRow.Cells["ID"].Value); }
        catch (Exception ex) { ShowError(ex); }
    }
}

public class OfficeEditDialog : Form
{
    private readonly Office? _office;
    private TextBox txtCode, txtName, txtCity, txtCountry, txtStreet, txtPostal, txtContact, txtEmail, txtPhone;
    private CheckBox chkActive;

    public OfficeEditDialog(Office? office)
    {
        _office = office;
        Text = office == null ? "Nowe biuro" : $"Edytuj biuro: {office.Code}";
        Size = new Size(460, 520); StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        DlgHelper.DarkForm(this);
        int y = 20;
        void Add(string lbl, TextBox tb) {
            Controls.Add(DlgHelper.MakeLabel(lbl, 20, y + 3, 130));
            tb.Left = 160; tb.Top = y; tb.Width = 270; DlgHelper.DarkCtrl(tb); Controls.Add(tb); y += 36;
        }
        Add("Kod biura:", txtCode = new TextBox());
        Add("Nazwa:", txtName = new TextBox());
        Add("Miasto:", txtCity = new TextBox());
        Add("Kraj:", txtCountry = new TextBox { Text = "Polska" });
        Add("Ulica:", txtStreet = new TextBox());
        Add("Kod pocztowy:", txtPostal = new TextBox());
        Add("Osoba kontaktowa:", txtContact = new TextBox());
        Add("E-mail kontaktowy:", txtEmail = new TextBox());
        Add("Telefon:", txtPhone = new TextBox());
        chkActive = new CheckBox { Text = "Aktywne", Left = 160, Top = y, Checked = true, BackColor = Color.Transparent, ForeColor = DarkTheme.Text }; Controls.Add(chkActive); y += 36;

        var btnOk = DlgHelper.OkBtn("Zapisz", 240, y + 4, 90, 34);
        var btnCancel = DlgHelper.CancelBtn(340, y + 4, 90, 34);
        btnOk.Click += Save; Controls.Add(btnOk); Controls.Add(btnCancel);

        if (office != null)
        {
            txtCode.Text = office.Code; txtName.Text = office.Name; txtCity.Text = office.City;
            txtCountry.Text = office.Country; txtStreet.Text = office.Street ?? "";
            txtPostal.Text = office.PostalCode ?? ""; txtContact.Text = office.ContactPerson ?? "";
            txtEmail.Text = office.ContactEmail ?? ""; txtPhone.Text = office.ContactPhone ?? "";
            chkActive.Checked = office.Active;
        }
    }

    private void Save(object? s, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtCode.Text) || string.IsNullOrWhiteSpace(txtName.Text))
        { MessageBox.Show("Kod i nazwa są wymagane."); return; }
        var o = new Office { OfficeId = _office?.OfficeId ?? 0, Code = txtCode.Text.Trim().ToUpper(), Name = txtName.Text.Trim(), City = txtCity.Text.Trim(), Country = txtCountry.Text.Trim(), Street = txtStreet.Text.Trim(), PostalCode = txtPostal.Text.Trim(), ContactPerson = txtContact.Text.Trim(), ContactEmail = txtEmail.Text.Trim(), ContactPhone = txtPhone.Text.Trim(), Active = chkActive.Checked };
        try { if (_office == null) Repository.InsertOffice(o); else Repository.UpdateOffice(o); DialogResult = DialogResult.OK; Close(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}

// ══════════════════════════════════════════════════════════════════════════════
// LAPTOP MODELS PANEL — z podziałem na zakładki per producent
// ══════════════════════════════════════════════════════════════════════════════
public class LaptopModelsPanel : UserControl
{
    private List<LaptopModel> _all = new();
    private DarkTabControl _tabs = null!;
    private TextBox _txtSearch = null!;
    // Grid "wszystkie" + słownik per producent
    private DataGridView _gridAll = null!;
    private readonly Dictionary<string, DataGridView> _mfrGrids = new();

    public LaptopModelsPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = DarkTheme.Bg;
        BuildLayout();
    }

    private void BuildLayout()
    {
        var header = new Label
        {
            Text = "💻 Modele laptopów",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = DarkTheme.Text, BackColor = DarkTheme.Bg,
            Dock = DockStyle.Top, Height = 48,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0)
        };

        var toolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top, Height = 50,
            BackColor = Color.FromArgb(20, 30, 50),
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(8, 8, 0, 0)
        };

        var btnAdd     = MakeBtn("➕ Dodaj",       DarkTheme.Success);
        var btnEdit    = MakeBtn("✏️ Edytuj",       DarkTheme.Accent);
        var btnDelete  = MakeBtn("🗑️ Usuń",         DarkTheme.Danger);
        var btnRefresh = MakeBtn("🔄 Odśwież",      DarkTheme.Surface2);
        var btnImport  = MakeBtn("📥 Import CSV",   Color.FromArgb(109, 40, 217));
        var btnTemplate= MakeBtn("📄 Szablon CSV",  DarkTheme.Surface2);

        _txtSearch = new TextBox
        {
            Width = 200, Height = 28, Margin = new Padding(20, 4, 0, 0),
            PlaceholderText = "🔍 Szukaj...",
            BackColor = Color.FromArgb(22, 32, 52), ForeColor = DarkTheme.Text,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5f)
        };
        _txtSearch.TextChanged += (s, e) => FilterAll(_txtSearch.Text);

        toolbar.Controls.AddRange(new Control[] { btnAdd, btnEdit, btnDelete, btnRefresh, btnImport, btnTemplate, _txtSearch });

        btnAdd.Click     += (s, e) => { using var d = new LaptopModelEditDialog(null); if (d.ShowDialog() == DialogResult.OK) LoadData(); };
        btnEdit.Click    += (s, e) => EditSelected();
        btnDelete.Click  += (s, e) => DeleteSelected();
        btnRefresh.Click += (s, e) => LoadData();
        btnImport.Click  += (s, e) => ImportCsv();
        btnTemplate.Click+= (s, e) => SaveTemplate();

        _tabs = new DarkTabControl { Dock = DockStyle.Fill };

        Controls.Add(_tabs);
        Controls.Add(toolbar);
        Controls.Add(header);
    }

    public void LoadData()
    {
        try
        {
            _all = Repository.GetLaptopModels();
            RebuildTabs(_all);
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void RebuildTabs(List<LaptopModel> data)
    {
        _tabs.ClearTabs();
        _mfrGrids.Clear();

        // Zakładka "Wszystkie"
        _gridAll = MakeGrid();
        var pageAll = new Panel { BackColor = DarkTheme.Surface };
        pageAll.Controls.Add(_gridAll);
        _tabs.AddTab($"🖥️  Wszystkie ({data.Count})", pageAll);
        BindGrid(_gridAll, data);

        // Zakładki per producent
        var byMfr = data.GroupBy(m => m.Manufacturer).OrderBy(g => g.Key);
        foreach (var group in byMfr)
        {
            var grid = MakeGrid();
            _mfrGrids[group.Key] = grid;
            var page = new Panel { BackColor = DarkTheme.Surface };
            page.Controls.Add(grid);
            _tabs.AddTab($"{MfrIcon(group.Key)}  {group.Key} ({group.Count()})", page);
            BindGrid(grid, group.ToList());
        }
    }

    private static string MfrIcon(string mfr) => mfr.ToLower() switch
    {
        "apple"     => "🍎",
        "dell"      => "🖥️",
        "lenovo"    => "💼",
        "hp"        => "🖨️",
        "asus"      => "⚡",
        "acer"      => "🔷",
        "microsoft" => "🪟",
        _           => "💻"
    };

    private static void BindGrid(DataGridView grid, List<LaptopModel> data)
    {
        grid.DataSource = data.Select(m => new
        {
            ID_hidden = m.Id,   // używane do edycji, ukryte
            Producent    = m.Manufacturer,
            Model        = m.ModelName,
            CPU          = m.Cpu,
            RAM_GB       = m.RamGb,
            Dysk_GB      = m.StorageGb,
            Typ_dysku    = m.StorageType,
            Cena         = m.PurchasePrice != null ? m.PurchasePrice.Value.ToString("F0") + " PLN" : "—",
            Gwarancja_do = m.WarrantyEnd?.ToString("yyyy-MM-dd") ?? "—"
        }).ToList();

        if (grid.Columns.Contains("ID_hidden"))
            grid.Columns["ID_hidden"].Visible = false;

        // Koloruj wygasłe gwarancje
        grid.DataBindingComplete += (s, e) =>
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                var g = row.Cells["Gwarancja_do"].Value?.ToString() ?? "";
                if (g != "—" && DateTime.TryParse(g, out var dt))
                    row.DefaultCellStyle.ForeColor = dt < DateTime.Today ? DarkTheme.Danger :
                        dt < DateTime.Today.AddDays(90) ? DarkTheme.Warning : DarkTheme.Text;
            }
        };
    }

    private void FilterAll(string text)
    {
        var filtered = string.IsNullOrWhiteSpace(text) ? _all :
            _all.Where(m => m.Manufacturer.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                m.ModelName.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                (m.Cpu?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
        RebuildTabs(filtered);
    }

    private DataGridView? ActiveGrid()
    {
        int idx = _tabs.SelectedIndex;
        if (idx == 0) return _gridAll;
        var mfrs = _mfrGrids.Keys.OrderBy(k => k).ToList();
        if (idx - 1 < mfrs.Count) return _mfrGrids[mfrs[idx - 1]];
        return null;
    }

    private int? GetSelectedId()
    {
        var grid = ActiveGrid();
        if (grid?.CurrentRow == null) return null;
        return (int)grid.CurrentRow.Cells["ID_hidden"].Value;
    }

    private void EditSelected()
    {
        var id = GetSelectedId();
        if (id == null) return;
        var model = _all.FirstOrDefault(m => m.Id == id.Value);
        if (model == null) return;
        using var d = new LaptopModelEditDialog(model);
        if (d.ShowDialog() == DialogResult.OK) LoadData();
    }

    private void DeleteSelected()
    {
        var id = GetSelectedId();
        if (id == null) return;
        if (MessageBox.Show("Na pewno usunąć model?", "Usuń", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try { Repository.DeleteLaptopModel(id.Value); LoadData(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void ImportCsv()
    {
        using var dlg = new OpenFileDialog { Filter = "CSV|*.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var (cnt, errs) = CsvImportService.ImportLaptopModels(dlg.FileName);
        var sb = new System.Text.StringBuilder();
        sb.Append("Zaimportowano ").Append(cnt).Append(" rekordow.");
        if (errs.Count > 0) { sb.AppendLine().AppendLine().Append("Bledy:").AppendLine(); foreach (var err in errs.Take(10)) sb.AppendLine(err); }
        MessageBox.Show(sb.ToString(), "Import", MessageBoxButtons.OK, errs.Count == 0 ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        LoadData();
    }

    private void SaveTemplate()
    {
        using var dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "models_template.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, CsvImportService.GetModelCsvTemplate());
        MessageBox.Show("Szablon zapisany.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private static Button MakeBtn(string text, Color back) => new Button
    {
        Text = text, Height = 32, AutoSize = true, Margin = new Padding(3, 0, 3, 0),
        BackColor = back, ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
        Font = new Font("Segoe UI", 9f, FontStyle.Bold), Cursor = Cursors.Hand
    };

    private static DataGridView MakeGrid()
    {
        var g = new DataGridView { Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
            AllowUserToDeleteRows = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
        DarkTheme.ApplyToGrid(g);
        return g;
    }
}

public class LaptopModelEditDialog : Form
{
    private readonly LaptopModel? _model;
    private TextBox txtMfr, txtModel, txtCpu, txtNotes;
    private NumericUpDown numRam, numStorage;
    private ComboBox cboStorageType;
    private NumericUpDown numPrice;
    private DateTimePicker dtpWarrStart, dtpWarrEnd;
    private CheckBox chkWs, chkWe;

    public LaptopModelEditDialog(LaptopModel? model)
    {
        _model = model;
        Text = model == null ? "Nowy model" : $"Edytuj: {model.Manufacturer} {model.ModelName}";
        Size = new Size(460, 540); StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
        DlgHelper.DarkForm(this);
        int y = 20;
        void AddC(string lbl, Control ctrl) {
            Controls.Add(DlgHelper.MakeLabel(lbl, 20, y + 3, 130));
            ctrl.Left = 160; ctrl.Top = y; ctrl.Width = 260; DlgHelper.DarkCtrl(ctrl); Controls.Add(ctrl); y += 38;
        }
        AddC("Producent:", txtMfr = new TextBox());
        AddC("Nazwa modelu:", txtModel = new TextBox());
        AddC("Procesor (CPU):", txtCpu = new TextBox());
        AddC("RAM (GB):", numRam = new NumericUpDown { Minimum = 0, Maximum = 2048, Value = 16 });
        AddC("Dysk (GB):", numStorage = new NumericUpDown { Minimum = 0, Maximum = 100000, Value = 512 });
        AddC("Typ dysku:", cboStorageType = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
        new[] { "(brak)", "SSD", "HDD", "NVMe" }.ToList().ForEach(s => cboStorageType.Items.Add(s));
        cboStorageType.SelectedIndex = 0;
        AddC("Cena zakupu (PLN):", numPrice = new NumericUpDown { Minimum = 0, Maximum = 999999, DecimalPlaces = 2, Value = 0 });

        chkWs = new CheckBox { Text = "Gwarancja od:", Left = 20, Top = y, Width = 130, BackColor = Color.Transparent, ForeColor = DarkTheme.Text };
        dtpWarrStart = new DateTimePicker { Left = 160, Top = y, Width = 200, Format = DateTimePickerFormat.Short, Enabled = false };
        chkWs.CheckedChanged += (s, e) => dtpWarrStart.Enabled = chkWs.Checked;
        Controls.Add(chkWs); Controls.Add(dtpWarrStart); y += 38;

        chkWe = new CheckBox { Text = "Gwarancja do:", Left = 20, Top = y, Width = 130, BackColor = Color.Transparent, ForeColor = DarkTheme.Text };
        dtpWarrEnd = new DateTimePicker { Left = 160, Top = y, Width = 200, Format = DateTimePickerFormat.Short, Enabled = false };
        chkWe.CheckedChanged += (s, e) => dtpWarrEnd.Enabled = chkWe.Checked;
        Controls.Add(chkWe); Controls.Add(dtpWarrEnd); y += 38;

        AddC("Notatki:", txtNotes = new TextBox { Multiline = true, Height = 50 });

        var btnOk = DlgHelper.OkBtn("Zapisz", 250, y + 5, 90, 34);
        var btnCancel = DlgHelper.CancelBtn(350, y + 5, 90, 34);
        btnOk.Click += Save; Controls.Add(btnOk); Controls.Add(btnCancel);

        if (model != null)
        {
            txtMfr.Text = model.Manufacturer; txtModel.Text = model.ModelName; txtCpu.Text = model.Cpu ?? "";
            numRam.Value = model.RamGb ?? 0; numStorage.Value = model.StorageGb ?? 0;
            cboStorageType.SelectedItem = model.StorageType ?? "(brak)";
            numPrice.Value = model.PurchasePrice ?? 0;
            txtNotes.Text = model.Notes ?? "";
            if (model.WarrantyStart.HasValue) { chkWs.Checked = true; dtpWarrStart.Value = model.WarrantyStart.Value; }
            if (model.WarrantyEnd.HasValue) { chkWe.Checked = true; dtpWarrEnd.Value = model.WarrantyEnd.Value; }
        }
    }

    private void Save(object? s, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtMfr.Text) || string.IsNullOrWhiteSpace(txtModel.Text))
        { MessageBox.Show("Producent i model są wymagane."); return; }
        string? stype = cboStorageType.SelectedItem?.ToString();
        if (stype == "(brak)") stype = null;
        var m = new LaptopModel
        {
            Id = _model?.Id ?? 0, Manufacturer = txtMfr.Text.Trim(), ModelName = txtModel.Text.Trim(),
            Cpu = txtCpu.Text.Trim(), RamGb = (int)numRam.Value, StorageGb = (int)numStorage.Value,
            StorageType = stype, PurchasePrice = numPrice.Value,
            WarrantyStart = chkWs.Checked ? dtpWarrStart.Value : null,
            WarrantyEnd = chkWe.Checked ? dtpWarrEnd.Value : null,
            Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text
        };
        try { if (_model == null) Repository.InsertLaptopModel(m); else Repository.UpdateLaptopModel(m); DialogResult = DialogResult.OK; Close(); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
