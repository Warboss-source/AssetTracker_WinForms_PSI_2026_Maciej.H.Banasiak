// Autor: Maciej H. Banasiak | Asset Tracker PSI 2025/2026
// CsvImportService — import assetów, użytkowników i modeli z pliku CSV.
// Używa biblioteki CsvHelper (obsługuje RFC 4180 — pola z przecinkami, cudzysłowy).
// Import row-by-row: błąd jednego wiersza nie przerywa całości.
// Zwraca krotkę (int imported, List<string> errors) z wynikami.

using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using AssetTracker.Models;

namespace AssetTracker.Services;

public static class CsvImportService
{
    // ── ASSET CSV: serial_number,manufacturer,model_name,mac_address,status,purchased_at,notes
    public static (int imported, List<string> errors) ImportAssets(string filePath)
    {
        var errors = new List<string>();
        int imported = 0;
        var models = Data.Repository.GetLaptopModels();
        var offices = Data.Repository.GetOffices();

        var config = new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true, MissingFieldFound = null };
        using var reader = new StreamReader(filePath);
        using var csv = new CsvReader(reader, config);
        csv.Read(); csv.ReadHeader();
        int row = 1;
        while (csv.Read())
        {
            row++;
            try
            {
                string sn = csv.GetField("serial_number") ?? throw new Exception("Brak serial_number");
                string mfr = csv.GetField("manufacturer") ?? "";
                string mn = csv.GetField("model_name") ?? "";
                var model = models.FirstOrDefault(m =>
                    m.Manufacturer.Equals(mfr, StringComparison.OrdinalIgnoreCase) &&
                    m.ModelName.Equals(mn, StringComparison.OrdinalIgnoreCase));
                if (model == null)
                {
                    errors.Add($"Wiersz {row}: Nie znaleziono modelu '{mfr} {mn}'");
                    continue;
                }

                string officeCode = csv.GetField("office_code") ?? "";
                var office = offices.FirstOrDefault(o => o.Code.Equals(officeCode, StringComparison.OrdinalIgnoreCase));

                string statusRaw = csv.GetField("status") ?? "stock";
                string[] validStatuses = { "stock", "given", "missing", "pending_return", "lost" };
                if (!validStatuses.Contains(statusRaw)) statusRaw = "stock";

                DateTime? purchasedAt = null;
                string paStr = csv.GetField("purchased_at") ?? "";
                if (!string.IsNullOrWhiteSpace(paStr) && DateTime.TryParse(paStr, out var pa)) purchasedAt = pa;

                var asset = new Asset
                {
                    ModelId = model.Id,
                    SerialNumber = sn,
                    MacAddress = csv.GetField("mac_address"),
                    Status = statusRaw,
                    OfficeId = office?.OfficeId,
                    PurchasedAt = purchasedAt,
                    Notes = csv.GetField("notes")
                };
                Data.Repository.InsertAsset(asset);
                imported++;
            }
            catch (Exception ex)
            {
                errors.Add($"Wiersz {row}: {ex.Message}");
            }
        }
        return (imported, errors);
    }

    // ── USER CSV: full_name,email,department,office_code
    public static (int imported, List<string> errors) ImportUsers(string filePath)
    {
        var errors = new List<string>();
        int imported = 0;
        var offices = Data.Repository.GetOffices();

        var config = new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true, MissingFieldFound = null };
        using var reader = new StreamReader(filePath);
        using var csv = new CsvReader(reader, config);
        csv.Read(); csv.ReadHeader();
        int row = 1;
        while (csv.Read())
        {
            row++;
            try
            {
                string fn = csv.GetField("full_name") ?? throw new Exception("Brak full_name");
                string em = csv.GetField("email") ?? throw new Exception("Brak email");
                string officeCode = csv.GetField("office_code") ?? "";
                var office = offices.FirstOrDefault(o => o.Code.Equals(officeCode, StringComparison.OrdinalIgnoreCase));

                var user = new User
                {
                    FullName = fn, Email = em,
                    Department = csv.GetField("department"),
                    OfficeId = office?.OfficeId,
                    Active = true
                };
                Data.Repository.InsertUser(user);
                imported++;
            }
            catch (Exception ex)
            {
                errors.Add($"Wiersz {row}: {ex.Message}");
            }
        }
        return (imported, errors);
    }

    // ── LAPTOP MODEL CSV: manufacturer,model_name,cpu,ram_gb,storage_gb,storage_type,purchase_price,warranty_start,warranty_end
    public static (int imported, List<string> errors) ImportLaptopModels(string filePath)
    {
        var errors = new List<string>();
        int imported = 0;

        var config = new CsvConfiguration(CultureInfo.InvariantCulture) { HasHeaderRecord = true, MissingFieldFound = null };
        using var reader = new StreamReader(filePath);
        using var csv = new CsvReader(reader, config);
        csv.Read(); csv.ReadHeader();
        int row = 1;
        while (csv.Read())
        {
            row++;
            try
            {
                string mfr = csv.GetField("manufacturer") ?? throw new Exception("Brak manufacturer");
                string mn = csv.GetField("model_name") ?? throw new Exception("Brak model_name");

                int? ram = null;
                if (int.TryParse(csv.GetField("ram_gb"), out var r)) ram = r;
                int? stor = null;
                if (int.TryParse(csv.GetField("storage_gb"), out var s)) stor = s;
                decimal? price = null;
                if (decimal.TryParse(csv.GetField("purchase_price"), NumberStyles.Any, CultureInfo.InvariantCulture, out var pr)) price = pr;
                DateTime? ws = null;
                if (DateTime.TryParse(csv.GetField("warranty_start"), out var wss)) ws = wss;
                DateTime? we = null;
                if (DateTime.TryParse(csv.GetField("warranty_end"), out var wee)) we = wee;

                string? stype = csv.GetField("storage_type");
                if (stype != null && !new[] { "SSD", "HDD", "NVMe" }.Contains(stype)) stype = null;

                Data.Repository.InsertLaptopModel(new LaptopModel
                {
                    Manufacturer = mfr, ModelName = mn,
                    Cpu = csv.GetField("cpu"),
                    RamGb = ram, StorageGb = stor, StorageType = stype,
                    PurchasePrice = price, WarrantyStart = ws, WarrantyEnd = we
                });
                imported++;
            }
            catch (Exception ex)
            {
                errors.Add($"Wiersz {row}: {ex.Message}");
            }
        }
        return (imported, errors);
    }

    public static string GetAssetCsvTemplate() =>
        "serial_number,manufacturer,model_name,mac_address,status,office_code,purchased_at,notes\n" +
        "SN-EXAMPLE-001,Dell,Latitude 5540,AA:BB:CC:DD:EE:FF,stock,WAW,2024-01-15,Przykładowa notatka";

    public static string GetUserCsvTemplate() =>
        "full_name,email,department,office_code\n" +
        "Jan Kowalski,j.kowalski@firma.pl,IT,WAW";

    public static string GetModelCsvTemplate() =>
        "manufacturer,model_name,cpu,ram_gb,storage_gb,storage_type,purchase_price,warranty_start,warranty_end\n" +
        "Dell,Latitude 5540,Intel Core i5-1345U,16,512,SSD,3499.00,2024-01-01,2027-01-01";
}
