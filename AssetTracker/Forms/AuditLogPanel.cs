// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// AuditLogPanel — dziennik zdarzeń.
// Wyświetla wpisy z tabeli audit_log (zmiany statusów, przypisania, naprawy).
// Filtrowanie po kategorii przez ComboBox + wyszukiwarka live.

using AssetTracker.Data;
using Npgsql;

namespace AssetTracker.Forms;

/// <summary>
/// Panel historii zmian — odczytuje asset_status_log i assignment_audit_log.
/// </summary>
public class AuditLogPanel : UserControl
{
    private DarkTabControl _tabs = null!;
    private DataGridView _gridStatus = null!;
    private DataGridView _gridAssign = null!;
    private TextBox _txtSearch = null!;

    public AuditLogPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = DarkTheme.Bg;
        BuildLayout();
    }

    private void BuildLayout()
    {
        var header = new Label
        {
            Text = "📋 Historia zmian (Audit Log)",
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

        var btnRefresh = new Button
        {
            Text = "🔄 Odśwież", Height = 32, AutoSize = true,
            BackColor = DarkTheme.Surface2, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Margin = new Padding(3, 0, 3, 0), Cursor = Cursors.Hand
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += (s, e) => LoadData();

        _txtSearch = new TextBox
        {
            Width = 220, Height = 28, Margin = new Padding(20, 4, 0, 0),
            PlaceholderText = "🔍 Szukaj po nr seryjnym...",
            BackColor = Color.FromArgb(22, 32, 52), ForeColor = DarkTheme.Text,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5f)
        };
        _txtSearch.TextChanged += (s, e) => LoadData(_txtSearch.Text);

        toolbar.Controls.Add(btnRefresh);
        toolbar.Controls.Add(_txtSearch);

        _tabs = new DarkTabControl { Dock = DockStyle.Fill };

        _gridStatus = MakeGrid();
        _gridAssign = MakeGrid();

        var pageStatus = new Panel { BackColor = DarkTheme.Surface };
        pageStatus.Controls.Add(_gridStatus);
        var pageAssign = new Panel { BackColor = DarkTheme.Surface };
        pageAssign.Controls.Add(_gridAssign);

        _tabs.AddTab("🔄  Zmiany statusów assetów", pageStatus);
        _tabs.AddTab("🔗  Historia przypisań",       pageAssign);

        Controls.Add(_tabs);
        Controls.Add(toolbar);
        Controls.Add(header);
    }

    public void LoadData(string filter = "")
    {
        try
        {
            LoadStatusLog(filter);
            LoadAssignmentLog(filter);
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Błąd", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void LoadStatusLog(string filter)
    {
        var rows = new List<dynamic>();
        using var conn = Database.GetConnection(); conn.Open();
        var sql = @"
            SELECT asl.changed_at, a.serial_number, asl.old_status, asl.new_status,
                   asl.changed_by, o.name as office_name
            FROM asset_status_log asl
            JOIN assets a ON a.asset_id = asl.asset_id
            LEFT JOIN offices o ON o.office_id = a.office_id
            WHERE (@f = '' OR a.serial_number ILIKE @f)
            ORDER BY asl.changed_at DESC
            LIMIT 500";
        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("f", string.IsNullOrWhiteSpace(filter) ? "" : $"%{filter}%");
        using var r = cmd.ExecuteReader();
        var list = new List<object>();
        while (r.Read())
            list.Add(new
            {
                Kiedy       = r.GetDateTime(0).ToString("yyyy-MM-dd HH:mm"),
                Nr_seryjny  = r.GetString(1),
                Poprzedni   = r.IsDBNull(2) ? "—" : r.GetString(2),
                Nowy        = r.GetString(3),
                Przez       = r.IsDBNull(4) ? "—" : r.GetString(4),
                Biuro       = r.IsDBNull(5) ? "—" : r.GetString(5)
            });

        _gridStatus.DataBindingComplete -= OnStatusGridBound;
        _gridStatus.DataSource = list;
        _gridStatus.DataBindingComplete += OnStatusGridBound;
    }

    private void OnStatusGridBound(object? sender, DataGridViewBindingCompleteEventArgs e)
    {
        if (sender is not DataGridView g) return;
        if (!g.Columns.Contains("Nowy")) return;
        foreach (DataGridViewRow row in g.Rows)
        {
            var status = row.Cells["Nowy"].Value?.ToString() ?? "";
            row.DefaultCellStyle.ForeColor = status switch
            {
                "given"          => DarkTheme.Info,
                "stock"          => DarkTheme.Success,
                "missing"        => DarkTheme.Warning,
                "lost"           => DarkTheme.Danger,
                "pending_return" => DarkTheme.Warning,
                _                => DarkTheme.Text
            };
        }
    }

    private void LoadAssignmentLog(string filter)
    {
        using var conn = Database.GetConnection(); conn.Open();
        // Sprawdź czy tabela istnieje
        using var check = new NpgsqlCommand(
            "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_name='assignment_audit_log')", conn);
        bool exists = (bool)(check.ExecuteScalar() ?? false);
        if (!exists) { _gridAssign.DataSource = null; return; }

        var sql = @"
            SELECT al.performed_at, a.serial_number, u.full_name as pracownik,
                   al.action, al.performed_by, al.notes
            FROM assignment_audit_log al
            JOIN assets a ON a.asset_id = al.asset_id
            LEFT JOIN users u ON u.user_id = al.user_id
            WHERE (@f = '' OR a.serial_number ILIKE @f)
            ORDER BY al.performed_at DESC
            LIMIT 500";
        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("f", string.IsNullOrWhiteSpace(filter) ? "" : $"%{filter}%");
        using var r = cmd.ExecuteReader();
        var list = new List<object>();
        while (r.Read())
            list.Add(new
            {
                Kiedy      = r.GetDateTime(0).ToString("yyyy-MM-dd HH:mm"),
                Nr_seryjny = r.GetString(1),
                Pracownik  = r.IsDBNull(2) ? "—" : r.GetString(2),
                Akcja      = r.IsDBNull(3) ? "—" : r.GetString(3),
                Wykonal    = r.IsDBNull(4) ? "—" : r.GetString(4),
                Notatki    = r.IsDBNull(5) ? "—" : r.GetString(5)
            });
        _gridAssign.DataSource = list;
    }

    private static DataGridView MakeGrid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        };
        DarkTheme.ApplyToGrid(g);
        return g;
    }
}
