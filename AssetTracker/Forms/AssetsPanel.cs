// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// AssetsPanel — panel zarządzania sprzętem.
// Dziedziczy po CrudPanel (Template Method) — implementuje LoadData, ShowAdd/EditDialog, DeleteSelected.
// Kolorowanie wierszy wg statusu assetu w zdarzeniu DataBindingComplete.
// AssetEditDialog: Model/SerialNumber/MAC zablokowane w trybie edycji (integralność bazy).

using AssetTracker.Data;
using AssetTracker.Models;
using AssetTracker.Services;

namespace AssetTracker.Forms;

public class AssetsPanel : CrudPanel
{
    private List<Asset> _allData = new();

    public AssetsPanel() : base("📦 Sprzęt (Assets)") { }

    public override void LoadData()
    {
        try
        {
            _allData = Repository.GetAssets();
            BindGrid(_allData);
        }
        catch (Exception ex) { ShowError(ex); return; }
        ShowSuccess("Operacja zakończona pomyślnie.");
    }

    private void BindGrid(List<Asset> data)
    {
        Grid.DataBindingComplete -= OnDataBindingComplete;
        var rows = data.Select(a => new
        {
            ID = a.AssetId,
            Model = a.ModelDisplay,
            Nr_seryjny = a.SerialNumber,
            MAC = a.MacAddress,
            Status = a.Status,
            Uzytkownik = a.CurrentUserName,
            Biuro = a.OfficeName,
            Zakup = a.PurchasedAt?.ToString("yyyy-MM-dd"),
            Notatki = a.Notes
        }).ToList<object>();
        PaginatedGrid.SetData(rows);
        if (Grid.Columns.Contains("ID")) Grid.Columns["ID"].Visible = false;
        Grid.DataBindingComplete += OnDataBindingComplete;
    }

    private void OnDataBindingComplete(object? sender, DataGridViewBindingCompleteEventArgs e)
    {
        foreach (DataGridViewRow row in Grid.Rows)
        {
            var status = row.Cells["Status"].Value?.ToString();
            row.DefaultCellStyle.ForeColor = status switch
            {
                "given"          => DarkTheme.Info,
                "missing"        => DarkTheme.Warning,
                "lost"           => DarkTheme.Danger,
                "pending_return" => DarkTheme.Warning,
                _                => DarkTheme.Success
            };
        }
    }

    protected override void FilterGrid(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) BindGrid(_allData);
        else BindGrid(_allData.Where(a =>
            a.SerialNumber.Contains(text, StringComparison.OrdinalIgnoreCase) ||
            a.ModelDisplay.Contains(text, StringComparison.OrdinalIgnoreCase) ||
            (a.CurrentUserName?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false) ||
            (a.OfficeName?.Contains(text, StringComparison.OrdinalIgnoreCase) ?? false) ||
            a.Status.Contains(text, StringComparison.OrdinalIgnoreCase)).ToList());
    }

    protected override void ShowAddDialog()
    {
        using var dlg = new AssetEditDialog(null);
        dlg.ShowDialog();
    }

    protected override void ShowEditDialog()
    {
        if (Grid.CurrentRow == null) return;
        int id = (int)Grid.CurrentRow.Cells["ID"].Value;
        var asset = _allData.First(a => a.AssetId == id);
        using var dlg = new AssetEditDialog(asset);
        dlg.ShowDialog();
    }

    protected override void DeleteSelected()
    {
        if (Grid.CurrentRow == null) return;
        try { Repository.DeleteAsset((int)Grid.CurrentRow.Cells["ID"].Value); }
        catch (Exception ex) { ShowError(ex); return; }
        ShowSuccess("Operacja zakończona pomyślnie.");
    }

    protected override void OnImportCsv()
    {
        using var dlg = new OpenFileDialog { Filter = "CSV|*.csv", Title = "Wybierz plik CSV z assetami" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        var (count, errors) = CsvImportService.ImportAssets(dlg.FileName);
        ShowImportResult(count, errors);
        LoadData();
    }

    protected override void OnSaveCsvTemplate()
    {
        using var dlg = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "assets_template.csv" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        File.WriteAllText(dlg.FileName, CsvImportService.GetAssetCsvTemplate());
        MessageBox.Show("Szablon zapisany.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

public class AssetEditDialog : Form
{
    private readonly Asset? _asset;
    private ComboBox cboModel, cboStatus, cboUser, cboOffice;
    private TextBox txtSerial, txtMac, txtNotes;
    private DateTimePicker dtpPurchased;
    private CheckBox chkPurchased;

    public AssetEditDialog(Asset? asset)
    {
        _asset = asset;
        Text = asset == null ? "Nowy Asset" : $"Edytuj Asset: {asset.SerialNumber}";
        Size = new Size(500, 500);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = DarkTheme.Bg;
        ForeColor = DarkTheme.Text;

        var models = Repository.GetLaptopModels();
        var users = Repository.GetUsers(true);
        var offices = Repository.GetOffices(true);

        int y = 20;
        bool isEdit = asset != null;
        string lockIcon = isEdit ? " 🔒" : "";

        Add("Model:" + lockIcon, cboModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, ref y);
        cboModel.Items.Add("(brak)");
        models.ForEach(m => cboModel.Items.Add(m));

        Add("Nr seryjny:" + lockIcon, txtSerial = new TextBox(), ref y);
        Add("MAC Address:" + lockIcon, txtMac = new TextBox { PlaceholderText = "AA:BB:CC:DD:EE:FF" }, ref y);
        // Info o zablokowanych polach (tylko w trybie edycji)
        if (isEdit)
        {
            var lblLocked = new Label
            {
                Text = "  🔒 Pola zablokowane — identyfikatory sprzętu nie mogą być zmienione.",
                Left = 20, Top = y, Width = 450, Height = 22,
                Font = new Font("Segoe UI", 8f, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 120, 150),
                BackColor = Color.Transparent
            };
            Controls.Add(lblLocked);
            y += 26;
        }

        Add("Status:", cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, ref y);
        new[] { "stock", "given", "missing", "pending_return", "lost" }.ToList().ForEach(s => cboStatus.Items.Add(s));
        Add("Użytkownik:", cboUser = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, ref y);
        cboUser.Items.Add("(brak)");
        users.ForEach(u => cboUser.Items.Add(u));
        Add("Biuro:", cboOffice = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, ref y);
        cboOffice.Items.Add("(brak)");
        offices.ForEach(o => cboOffice.Items.Add(o));

        chkPurchased = new CheckBox { Text = "Data zakupu:", Left = 20, Top = y, Width = 120, BackColor = Color.Transparent, ForeColor = DarkTheme.Text };
        dtpPurchased = new DateTimePicker { Left = 150, Top = y, Width = 200, Format = DateTimePickerFormat.Short };
        Controls.Add(chkPurchased); Controls.Add(dtpPurchased);
        chkPurchased.CheckedChanged += (s, e) => dtpPurchased.Enabled = chkPurchased.Checked;
        y += 35;

        Add("Notatki:", txtNotes = new TextBox { Multiline = true, Height = 60 }, ref y);

        var btnOk = new Button { Text = "Zapisz", Left = 260, Top = y + 10, Width = 110, Height = 34,
            BackColor = DarkTheme.Success, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
        var btnCancel = new Button { Text = "Anuluj", Left = 380, Top = y + 10, Width = 90, Height = 34,
            BackColor = DarkTheme.Surface2, ForeColor = DarkTheme.TextMuted, FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.Cancel };
        btnOk.FlatAppearance.BorderSize = 0; btnCancel.FlatAppearance.BorderSize = 0;
        btnOk.Click += BtnOk_Click;
        Controls.Add(btnOk); Controls.Add(btnCancel);

        if (asset != null) Fill(asset, models, users, offices);
        else { cboModel.SelectedIndex = 0; cboStatus.SelectedIndex = 0; cboUser.SelectedIndex = 0; cboOffice.SelectedIndex = 0; dtpPurchased.Enabled = false; }
    }

    private void Add(string label, Control ctrl, ref int y)
    {
        Controls.Add(new Label { Text = label, Left = 20, Top = y + 3, Width = 120,
            BackColor = Color.Transparent, ForeColor = DarkTheme.TextMuted,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold) });
        ctrl.Left = 150; ctrl.Top = y; ctrl.Width = 310;
        ctrl.BackColor = Color.FromArgb(22, 32, 52);
        ctrl.ForeColor = DarkTheme.Text;
        if (ctrl is ComboBox cb) cb.FlatStyle = FlatStyle.Flat;
        Controls.Add(ctrl);
        y += ctrl.Height + 10;
    }

    private void Fill(Asset a, List<LaptopModel> models, List<User> users, List<Office> offices)
    {
        txtSerial.Text = a.SerialNumber;
        txtMac.Text = a.MacAddress ?? "";
        txtNotes.Text = a.Notes ?? "";

        var m = models.FirstOrDefault(x => x.Id == a.ModelId);
        cboModel.SelectedItem = m as object ?? cboModel.Items[0];
        cboStatus.SelectedItem = a.Status;
        var u = users.FirstOrDefault(x => x.UserId == a.CurrentUserId);
        cboUser.SelectedItem = u as object ?? cboUser.Items[0];
        var o = offices.FirstOrDefault(x => x.OfficeId == a.OfficeId);
        cboOffice.SelectedItem = o as object ?? cboOffice.Items[0];

        if (a.PurchasedAt.HasValue) { chkPurchased.Checked = true; dtpPurchased.Value = a.PurchasedAt.Value; }
        else { dtpPurchased.Enabled = false; }

        // ── Tryb edycji: zablokuj pola identyfikacyjne ──
        // Model, nr seryjny i MAC to dane fizyczne sprzętu — nie można ich zmieniać
        // żeby nie doprowadzić do niespójności bazy (unikalne constrainty, historia przypisań)
        LockIdentityFields();
    }

    private void LockIdentityFields()
    {
        // Nr seryjny — tylko do odczytu, szare tło
        txtSerial.ReadOnly = true;
        txtSerial.BackColor = Color.FromArgb(15, 23, 42);
        txtSerial.ForeColor = Color.FromArgb(100, 120, 150);
        txtSerial.Cursor = Cursors.Default;

        // MAC Address — tylko do odczytu
        txtMac.ReadOnly = true;
        txtMac.BackColor = Color.FromArgb(15, 23, 42);
        txtMac.ForeColor = Color.FromArgb(100, 120, 150);
        txtMac.Cursor = Cursors.Default;

        // Model — zablokowany ComboBox (nie można zmienić modelu istniejącego sprzętu)
        cboModel.Enabled = false;
        cboModel.BackColor = Color.FromArgb(15, 23, 42);
        cboModel.ForeColor = Color.FromArgb(100, 120, 150);

        // Tooltip wyjaśniający dlaczego pola są zablokowane
        var tip = new ToolTip();
        tip.SetToolTip(txtSerial, "Nr seryjny nie może być zmieniony po dodaniu sprzętu.");
        tip.SetToolTip(txtMac,    "MAC address nie może być zmieniony po dodaniu sprzętu.");
        tip.SetToolTip(cboModel,  "Model nie może być zmieniony — jest częścią historii przypisań.");
    }

    private void BtnOk_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(txtSerial.Text)) { MessageBox.Show("Nr seryjny jest wymagany."); return; }
        if (cboModel.SelectedIndex == 0 || cboModel.SelectedItem is not LaptopModel) { MessageBox.Show("Wybierz model."); return; }

        var model = (LaptopModel)cboModel.SelectedItem;
        var user = cboUser.SelectedItem as User;
        var office = cboOffice.SelectedItem as Office;

        var asset = new Asset
        {
            AssetId = _asset?.AssetId ?? 0,
            ModelId = model.Id,
            SerialNumber = txtSerial.Text.Trim(),
            MacAddress = string.IsNullOrWhiteSpace(txtMac.Text) ? null : txtMac.Text.Trim(),
            Status = cboStatus.SelectedItem?.ToString() ?? "stock",
            CurrentUserId = user?.UserId,
            OfficeId = office?.OfficeId,
            PurchasedAt = chkPurchased.Checked ? dtpPurchased.Value : null,
            Notes = string.IsNullOrWhiteSpace(txtNotes.Text) ? null : txtNotes.Text
        };

        try
        {
            if (_asset == null) Repository.InsertAsset(asset);
            else Repository.UpdateAsset(asset);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
