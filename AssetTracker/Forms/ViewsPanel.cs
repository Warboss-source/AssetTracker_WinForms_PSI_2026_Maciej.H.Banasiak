// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// ViewsPanel — zakładka Widoki i Grafy.
// Wyświetla dane z widoków SQL (active_assignments, repair_summary, office_inventory).
// Wykresy kołowy (gwarancje) i słupkowy (koszty napraw) przez LiveCharts.

using AssetTracker.Data;
using AssetTracker.Models;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.WinForms;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace AssetTracker.Forms;

public class ViewsPanel : UserControl
{
    private DarkTabControl _tabs = null!;

    public ViewsPanel()
    {
        Dock = DockStyle.Fill;
        BackColor = DarkTheme.Bg;
        BuildLayout();
    }

    private void BuildLayout()
    {
        var header = new Label
        {
            Text = "📊 Widoki i statystyki",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = DarkTheme.Text,
            BackColor = DarkTheme.Bg,
            Dock = DockStyle.Top, Height = 48,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0)
        };

        var btnRefresh = new Button
        {
            Text = "🔄 Odśwież wszystko",
            Dock = DockStyle.Top, Height = 36,
            BackColor = DarkTheme.Accent, ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnRefresh.FlatAppearance.BorderSize = 0;
        btnRefresh.Click += (s, e) => LoadAll();

        _tabs = new DarkTabControl { Dock = DockStyle.Fill };

        Controls.Add(_tabs);
        Controls.Add(btnRefresh);
        Controls.Add(header);
    }

    public void LoadAll()
    {
        _tabs.ClearTabs();
        try { _tabs.AddTab("Aktywne przypisania",  BuildActiveAssignmentsTab()); } catch { }
        try { _tabs.AddTab("Podsumowanie napraw",  BuildRepairSummaryTab()); } catch { }
        try { _tabs.AddTab("Stan biur",             BuildOfficeInventoryTab()); } catch { }
        try { _tabs.AddTab("📊 Graf: Stan biur",    BuildOfficeChartTab()); } catch { }
        try { _tabs.AddTab("📊 Graf: Koszty",       BuildRepairCostChartTab()); } catch { }
        try { _tabs.AddTab("📊 Graf: Gwarancje",    BuildWarrantyChartTab()); } catch { }
    }

    private Panel BuildActiveAssignmentsTab()
    {
        var page = MakeDarkPanel();
        var data = Repository.GetActiveAssignments();
        var grid = MakeGrid();
        grid.DataSource = data.Select(a => new
        {
            Nr_seryjny      = a.SerialNumber,
            Producent       = a.Manufacturer,
            Model           = a.ModelName,
            Status          = a.Status,
            Pracownik       = a.CurrentUserName,
            Email           = a.CurrentUserEmail,
            Dział           = a.Department,
            Biuro           = a.OfficeCode,
            Miasto          = a.OfficeCity,
            Przypisano      = a.AssignedAt?.ToString("yyyy-MM-dd"),
            Gwarancja_do    = a.WarrantyEnd?.ToString("yyyy-MM-dd"),
            Gwarancja_status= a.WarrantyStatus
        }).ToList();
        grid.DataBindingComplete += (s, e) => ColorWarrantyRows(grid, "Gwarancja_status");
        page.Controls.Add(grid);
        return page;
    }

    private Panel BuildRepairSummaryTab()
    {
        var page = MakeDarkPanel();
        var data = Repository.GetRepairSummary();
        var grid = MakeGrid();
        grid.DataSource = data.Select(r => new
        {
            Nr_seryjny    = r.SerialNumber,
            Model         = r.Model,
            Liczba_napraw = r.TotalRepairs,
            Koszt_łączny  = r.TotalRepairCost.ToString("F2") + " PLN",
            Ostatnia      = r.LastRepairDate?.ToString("yyyy-MM-dd") ?? "—"
        }).ToList();
        page.Controls.Add(grid);
        return page;
    }

    private Panel BuildOfficeInventoryTab()
    {
        var page = MakeDarkPanel();
        var data = Repository.GetOfficeInventory();
        var grid = MakeGrid();
        grid.DataSource = data.Select(o => new
        {
            Kod              = o.Code,
            Biuro            = o.OfficeName,
            Miasto           = o.City,
            Kontakt          = o.ContactPerson,
            Telefon          = o.ContactPhone,
            Łącznie          = o.TotalAssets,
            Na_stanie        = o.InStock,
            Przypisane       = o.Assigned,
            Oczekuje_zwrotu  = o.PendingReturn,
            Zagubione        = o.Missing,
            Utracone         = o.Lost
        }).ToList();
        page.Controls.Add(grid);
        return page;
    }

    private Panel BuildOfficeChartTab()
    {
        var page = MakeDarkPanel();
        var data = Repository.GetOfficeInventory();
        var chart = new CartesianChart { Dock = DockStyle.Fill };
        chart.Series = new ISeries[]
        {
            new StackedColumnSeries<int> { Values = data.Select(o => o.InStock).ToArray(),      Name = "Na stanie",        Fill = new SolidColorPaint(SKColor.Parse("#22c55e")) },
            new StackedColumnSeries<int> { Values = data.Select(o => o.Assigned).ToArray(),     Name = "Przypisane",       Fill = new SolidColorPaint(SKColor.Parse("#6366f1")) },
            new StackedColumnSeries<int> { Values = data.Select(o => o.PendingReturn).ToArray(),Name = "Oczekuje zwrotu",  Fill = new SolidColorPaint(SKColor.Parse("#eab308")) },
            new StackedColumnSeries<int> { Values = data.Select(o => o.Missing + o.Lost).ToArray(), Name = "Zagub./Utr.", Fill = new SolidColorPaint(SKColor.Parse("#ef4444")) }
        };
        chart.XAxes = new[] { new Axis { Labels = data.Select(o => o.Code).ToArray(), LabelsPaint = new SolidColorPaint(SKColors.LightGray) } };
        chart.YAxes = new[] { new Axis { Name = "Liczba assetów", NamePaint = new SolidColorPaint(SKColors.LightGray), LabelsPaint = new SolidColorPaint(SKColors.LightGray) } };
        chart.BackColor = ColorTranslator.FromHtml("#1e2940");
        page.Controls.Add(chart);
        return page;
    }

    private Panel BuildRepairCostChartTab()
    {
        var page = MakeDarkPanel();
        var data = Repository.GetRepairSummary().Where(r => r.TotalRepairs > 0).Take(15).ToList();
        var chart = new CartesianChart { Dock = DockStyle.Fill };
        chart.Series = new ISeries[]
        {
            new ColumnSeries<decimal> { Values = data.Select(r => r.TotalRepairCost).ToArray(), Name = "Koszt napraw (PLN)", Fill = new SolidColorPaint(SKColor.Parse("#a855f7")) }
        };
        chart.XAxes = new[] { new Axis { Labels = data.Select(r => r.SerialNumber).ToArray(), LabelsRotation = 30, LabelsPaint = new SolidColorPaint(SKColors.LightGray) } };
        chart.YAxes = new[] { new Axis { Name = "PLN", NamePaint = new SolidColorPaint(SKColors.LightGray), LabelsPaint = new SolidColorPaint(SKColors.LightGray) } };
        chart.BackColor = ColorTranslator.FromHtml("#1e2940");
        page.Controls.Add(chart);
        return page;
    }

    private Panel BuildWarrantyChartTab()
    {
        var page = MakeDarkPanel();
        var data = Repository.GetActiveAssignments();
        int valid   = data.Count(a => a.WarrantyStatus == "valid");
        int soon    = data.Count(a => a.WarrantyStatus == "expiring_soon");
        int expired = data.Count(a => a.WarrantyStatus == "expired");
        var chart = new PieChart { Dock = DockStyle.Fill };
        chart.Series = new ISeries[]
        {
            new PieSeries<int> { Values = new[] { valid },   Name = "Ważna",                   Fill = new SolidColorPaint(SKColor.Parse("#22c55e")) },
            new PieSeries<int> { Values = new[] { soon },    Name = "Wygasa wkrótce (<90 dni)", Fill = new SolidColorPaint(SKColor.Parse("#eab308")) },
            new PieSeries<int> { Values = new[] { expired }, Name = "Wygasła",                  Fill = new SolidColorPaint(SKColor.Parse("#ef4444")) }
        };
        chart.BackColor = ColorTranslator.FromHtml("#1e2940");
        page.Controls.Add(chart);
        return page;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static Panel MakeDarkPanel()
    {
        return new Panel
        {
            BackColor = DarkTheme.Surface,
            ForeColor = DarkTheme.Text,
            Dock = DockStyle.Fill
        };
    }

    private static DataGridView MakeGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            Font = new Font("Segoe UI", 9.5f)
        };
        DarkTheme.ApplyToGrid(grid);
        return grid;
    }

    private static void ColorWarrantyRows(DataGridView grid, string colName)
    {
        foreach (DataGridViewRow row in grid.Rows)
        {
            var val = row.Cells[colName].Value?.ToString();
            row.DefaultCellStyle.ForeColor = val switch
            {
                "expired"       => DarkTheme.Danger,
                "expiring_soon" => DarkTheme.Warning,
                _               => DarkTheme.Success
            };
        }
    }
}
