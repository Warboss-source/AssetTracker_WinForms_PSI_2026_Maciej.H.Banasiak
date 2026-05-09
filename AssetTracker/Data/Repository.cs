// ============================================================================
// Repository.cs — warstwa dostępu do danych (wzorzec Repository)
//
// Autor: Maciej H. Banasiak
// Projekt: Asset Tracker — PSI 2025/2026
//
// WZORZEC REPOSITORY:
// Klasa Repository enkapsuluje (ukrywa) szczegóły komunikacji z bazą danych.
// Reszta aplikacji (panele UI, dialogi) wywołuje metody Repository.GetAssets()
// zamiast pisać SQL bezpośrednio w każdym miejscu.
//
// KORZYŚCI:
//   - Zmiana bazy danych (np. z PostgreSQL na SQLite) = zmiana tylko tej klasy
//   - SQL w jednym miejscu = łatwiejsze debugowanie zapytań
//   - Panele UI nie wiedzą JAK pobierane są dane — tylko co pobierają
//
// WZORZEC UŻYCIA POŁĄCZEŃ:
// Każda metoda tworzy własne połączenie w bloku "using" — otwiera je,
// wykonuje zapytanie i zamyka. Krótko trzymamy otwarte połączenia.
// Npgsql (driver PostgreSQL) zarządza pulą połączeń wewnętrznie.
//
// PARAMETRYZOWANE ZAPYTANIA vs KONKATENACJA:
// ZAWSZE używamy parametrów (@name, @id) a NIE konkatenacji stringów.
// Konkatenacja: "WHERE id = " + id  → podatne na SQL Injection
// Parametry:    "WHERE id = @id" + AddWithValue("id", id) → bezpieczne
//
// NULL W BAZIE DANYCH:
// Kolumny NULLABLE w PostgreSQL (np. mac_address VARCHAR NULL) wymagają
// specjalnej obsługi w C#:
//   Odczyt:  r.IsDBNull(4) ? null : r.GetString(4)
//   Zapis:   cmd.Parameters.AddWithValue("mac", (object?)a.MacAddress ?? DBNull.Value)
//   Bez "?? DBNull.Value" — Npgsql rzuci wyjątek przy null.
// ============================================================================

using Npgsql;
using AssetTracker.Models;

namespace AssetTracker.Data;

public static class Repository
{
    // ── OFFICES ──────────────────────────────────────────────────────────────

    public static List<Office> GetOffices(bool onlyActive = false)
    {
        var list = new List<Office>();
        using var conn = Database.GetConnection();
        conn.Open();
        var sql = "SELECT office_id,code,name,city,country,street,postal_code,contact_person,contact_email,contact_phone,active FROM offices"
                + (onlyActive ? " WHERE active = TRUE" : "") + " ORDER BY code";
        using var cmd = new NpgsqlCommand(sql, conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Office
            {
                OfficeId = r.GetInt32(0), Code = r.GetString(1), Name = r.GetString(2),
                City = r.GetString(3), Country = r.GetString(4),
                Street = r.IsDBNull(5) ? null : r.GetString(5),
                PostalCode = r.IsDBNull(6) ? null : r.GetString(6),
                ContactPerson = r.IsDBNull(7) ? null : r.GetString(7),
                ContactEmail = r.IsDBNull(8) ? null : r.GetString(8),
                ContactPhone = r.IsDBNull(9) ? null : r.GetString(9),
                Active = r.GetBoolean(10)
            });
        return list;
    }

    public static void InsertOffice(Office o)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            INSERT INTO offices (code,name,city,country,street,postal_code,contact_person,contact_email,contact_phone,active)
            VALUES (@code,@name,@city,@country,@street,@postal,@cp,@ce,@cph,@active)", conn);
        cmd.Parameters.AddWithValue("code", o.Code);
        cmd.Parameters.AddWithValue("name", o.Name);
        cmd.Parameters.AddWithValue("city", o.City);
        cmd.Parameters.AddWithValue("country", o.Country);
        cmd.Parameters.AddWithValue("street", (object?)o.Street ?? DBNull.Value);
        cmd.Parameters.AddWithValue("postal", (object?)o.PostalCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("cp", (object?)o.ContactPerson ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ce", (object?)o.ContactEmail ?? DBNull.Value);
        cmd.Parameters.AddWithValue("cph", (object?)o.ContactPhone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("active", o.Active);
        cmd.ExecuteNonQuery();
    }

    public static void UpdateOffice(Office o)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            UPDATE offices SET code=@code,name=@name,city=@city,country=@country,
            street=@street,postal_code=@postal,contact_person=@cp,contact_email=@ce,
            contact_phone=@cph,active=@active WHERE office_id=@id", conn);
        cmd.Parameters.AddWithValue("id", o.OfficeId);
        cmd.Parameters.AddWithValue("code", o.Code);
        cmd.Parameters.AddWithValue("name", o.Name);
        cmd.Parameters.AddWithValue("city", o.City);
        cmd.Parameters.AddWithValue("country", o.Country);
        cmd.Parameters.AddWithValue("street", (object?)o.Street ?? DBNull.Value);
        cmd.Parameters.AddWithValue("postal", (object?)o.PostalCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("cp", (object?)o.ContactPerson ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ce", (object?)o.ContactEmail ?? DBNull.Value);
        cmd.Parameters.AddWithValue("cph", (object?)o.ContactPhone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("active", o.Active);
        cmd.ExecuteNonQuery();
    }

    public static void DeleteOffice(int id)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM offices WHERE office_id=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    // ── LAPTOP MODELS ─────────────────────────────────────────────────────────

    public static List<LaptopModel> GetLaptopModels()
    {
        var list = new List<LaptopModel>();
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT id,manufacturer,model_name,cpu,ram_gb,storage_gb,storage_type,purchase_price,warranty_start,warranty_end,notes FROM laptop_models ORDER BY manufacturer,model_name", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new LaptopModel
            {
                Id = r.GetInt32(0), Manufacturer = r.GetString(1), ModelName = r.GetString(2),
                Cpu = r.IsDBNull(3) ? null : r.GetString(3),
                RamGb = r.IsDBNull(4) ? null : r.GetInt32(4),
                StorageGb = r.IsDBNull(5) ? null : r.GetInt32(5),
                StorageType = r.IsDBNull(6) ? null : r.GetString(6),
                PurchasePrice = r.IsDBNull(7) ? null : r.GetDecimal(7),
                WarrantyStart = r.IsDBNull(8) ? null : r.GetDateTime(8),
                WarrantyEnd = r.IsDBNull(9) ? null : r.GetDateTime(9),
                Notes = r.IsDBNull(10) ? null : r.GetString(10)
            });
        return list;
    }

    public static void InsertLaptopModel(LaptopModel m)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            INSERT INTO laptop_models (manufacturer,model_name,cpu,ram_gb,storage_gb,storage_type,purchase_price,warranty_start,warranty_end,notes)
            VALUES (@mfr,@mn,@cpu,@ram,@stor,@stype,@price,@ws,@we,@notes)", conn);
        cmd.Parameters.AddWithValue("mfr", m.Manufacturer);
        cmd.Parameters.AddWithValue("mn", m.ModelName);
        cmd.Parameters.AddWithValue("cpu", (object?)m.Cpu ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ram", (object?)m.RamGb ?? DBNull.Value);
        cmd.Parameters.AddWithValue("stor", (object?)m.StorageGb ?? DBNull.Value);
        cmd.Parameters.AddWithValue("stype", (object?)m.StorageType ?? DBNull.Value);
        cmd.Parameters.AddWithValue("price", (object?)m.PurchasePrice ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ws", (object?)m.WarrantyStart ?? DBNull.Value);
        cmd.Parameters.AddWithValue("we", (object?)m.WarrantyEnd ?? DBNull.Value);
        cmd.Parameters.AddWithValue("notes", (object?)m.Notes ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public static void UpdateLaptopModel(LaptopModel m)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            UPDATE laptop_models SET manufacturer=@mfr,model_name=@mn,cpu=@cpu,
            ram_gb=@ram,storage_gb=@stor,storage_type=@stype,purchase_price=@price,
            warranty_start=@ws,warranty_end=@we,notes=@notes WHERE id=@id", conn);
        cmd.Parameters.AddWithValue("id", m.Id);
        cmd.Parameters.AddWithValue("mfr", m.Manufacturer);
        cmd.Parameters.AddWithValue("mn", m.ModelName);
        cmd.Parameters.AddWithValue("cpu", (object?)m.Cpu ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ram", (object?)m.RamGb ?? DBNull.Value);
        cmd.Parameters.AddWithValue("stor", (object?)m.StorageGb ?? DBNull.Value);
        cmd.Parameters.AddWithValue("stype", (object?)m.StorageType ?? DBNull.Value);
        cmd.Parameters.AddWithValue("price", (object?)m.PurchasePrice ?? DBNull.Value);
        cmd.Parameters.AddWithValue("ws", (object?)m.WarrantyStart ?? DBNull.Value);
        cmd.Parameters.AddWithValue("we", (object?)m.WarrantyEnd ?? DBNull.Value);
        cmd.Parameters.AddWithValue("notes", (object?)m.Notes ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public static void DeleteLaptopModel(int id)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM laptop_models WHERE id=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    // ── USERS ────────────────────────────────────────────────────────────────

    public static List<User> GetUsers(bool onlyActive = false)
    {
        var list = new List<User>();
        using var conn = Database.GetConnection(); conn.Open();
        var sql = @"SELECT u.user_id,u.full_name,u.email,u.department,u.project_code,u.office_id,o.name,u.active
                    FROM users u LEFT JOIN offices o ON o.office_id=u.office_id"
                + (onlyActive ? " WHERE u.active=TRUE" : "") + " ORDER BY u.full_name";
        using var cmd = new NpgsqlCommand(sql, conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new User
            {
                UserId = r.GetInt32(0), FullName = r.GetString(1), Email = r.GetString(2),
                Department = r.IsDBNull(3) ? null : r.GetString(3),
                ProjectCode = r.IsDBNull(4) ? null : r.GetString(4),
                OfficeId = r.IsDBNull(5) ? null : r.GetInt32(5),
                OfficeName = r.IsDBNull(6) ? null : r.GetString(6),
                Active = r.GetBoolean(7)
            });
        return list;
    }

    public static void InsertUser(User u)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(
            "INSERT INTO users (full_name,email,department,project_code,office_id,active) VALUES (@fn,@em,@dep,@proj,@oid,@act)", conn);
        cmd.Parameters.AddWithValue("fn", u.FullName);
        cmd.Parameters.AddWithValue("em", u.Email);
        cmd.Parameters.AddWithValue("dep", (object?)u.Department ?? DBNull.Value);
        cmd.Parameters.AddWithValue("proj", (object?)u.ProjectCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("oid", (object?)u.OfficeId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("act", u.Active);
        cmd.ExecuteNonQuery();
    }

    public static void UpdateUser(User u)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(
            "UPDATE users SET full_name=@fn,email=@em,department=@dep,project_code=@proj,office_id=@oid,active=@act WHERE user_id=@id", conn);
        cmd.Parameters.AddWithValue("id", u.UserId);
        cmd.Parameters.AddWithValue("fn", u.FullName);
        cmd.Parameters.AddWithValue("em", u.Email);
        cmd.Parameters.AddWithValue("dep", (object?)u.Department ?? DBNull.Value);
        cmd.Parameters.AddWithValue("proj", (object?)u.ProjectCode ?? DBNull.Value);
        cmd.Parameters.AddWithValue("oid", (object?)u.OfficeId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("act", u.Active);
        cmd.ExecuteNonQuery();
    }

    public static void DeleteUser(int id)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM users WHERE user_id=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    // ── ASSETS ───────────────────────────────────────────────────────────────

    public static List<Asset> GetAssets()
    {
        var list = new List<Asset>();
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            SELECT a.asset_id,a.model_id,lm.manufacturer||' '||lm.model_name,
                   a.serial_number,a.mac_address,a.status::text,
                   a.current_user_id,u.full_name,a.office_id,o.name,a.purchased_at,a.notes
            FROM assets a
            JOIN laptop_models lm ON lm.id=a.model_id
            LEFT JOIN users u ON u.user_id=a.current_user_id
            LEFT JOIN offices o ON o.office_id=a.office_id
            ORDER BY a.asset_id", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new Asset
            {
                AssetId = r.GetInt32(0), ModelId = r.GetInt32(1), ModelDisplay = r.GetString(2),
                SerialNumber = r.GetString(3),
                MacAddress = r.IsDBNull(4) ? null : r.GetString(4),
                Status = r.GetString(5),
                CurrentUserId = r.IsDBNull(6) ? null : r.GetInt32(6),
                CurrentUserName = r.IsDBNull(7) ? null : r.GetString(7),
                OfficeId = r.IsDBNull(8) ? null : r.GetInt32(8),
                OfficeName = r.IsDBNull(9) ? null : r.GetString(9),
                PurchasedAt = r.IsDBNull(10) ? null : r.GetDateTime(10),
                Notes = r.IsDBNull(11) ? null : r.GetString(11)
            });
        return list;
    }

    public static void InsertAsset(Asset a)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            INSERT INTO assets (model_id,serial_number,mac_address,status,current_user_id,office_id,purchased_at,notes)
            VALUES (@mid,@sn,@mac,@status::asset_status,@uid,@oid,@pa,@notes)", conn);
        cmd.Parameters.AddWithValue("mid", a.ModelId);
        cmd.Parameters.AddWithValue("sn", a.SerialNumber);
        cmd.Parameters.AddWithValue("mac", (object?)a.MacAddress ?? DBNull.Value);
        cmd.Parameters.AddWithValue("status", a.Status);
        cmd.Parameters.AddWithValue("uid", (object?)a.CurrentUserId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("oid", (object?)a.OfficeId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("pa", (object?)a.PurchasedAt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("notes", (object?)a.Notes ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public static void UpdateAsset(Asset a)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            UPDATE assets SET model_id=@mid,serial_number=@sn,mac_address=@mac,
            status=@status::asset_status,current_user_id=@uid,office_id=@oid,
            purchased_at=@pa,notes=@notes WHERE asset_id=@id", conn);
        cmd.Parameters.AddWithValue("id", a.AssetId);
        cmd.Parameters.AddWithValue("mid", a.ModelId);
        cmd.Parameters.AddWithValue("sn", a.SerialNumber);
        cmd.Parameters.AddWithValue("mac", (object?)a.MacAddress ?? DBNull.Value);
        cmd.Parameters.AddWithValue("status", a.Status);
        cmd.Parameters.AddWithValue("uid", (object?)a.CurrentUserId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("oid", (object?)a.OfficeId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("pa", (object?)a.PurchasedAt ?? DBNull.Value);
        cmd.Parameters.AddWithValue("notes", (object?)a.Notes ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public static void DeleteAsset(int id)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM assets WHERE asset_id=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    // ── ASSIGNMENTS ───────────────────────────────────────────────────────────

    public static List<AssetAssignment> GetAssignments()
    {
        var list = new List<AssetAssignment>();
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            SELECT aa.id,aa.asset_id,a.serial_number,aa.user_id,u.full_name,
                   aa.office_id,o.name,aa.assigned_at,aa.returned_at,aa.assigned_by,aa.notes
            FROM asset_assignments aa
            JOIN assets a ON a.asset_id=aa.asset_id
            JOIN users u ON u.user_id=aa.user_id
            LEFT JOIN offices o ON o.office_id=aa.office_id
            ORDER BY aa.assigned_at DESC", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new AssetAssignment
            {
                Id = r.GetInt32(0), AssetId = r.GetInt32(1), SerialNumber = r.GetString(2),
                UserId = r.GetInt32(3), UserName = r.GetString(4),
                OfficeId = r.IsDBNull(5) ? null : r.GetInt32(5),
                OfficeName = r.IsDBNull(6) ? null : r.GetString(6),
                AssignedAt = r.GetDateTime(7),
                ReturnedAt = r.IsDBNull(8) ? null : r.GetDateTime(8),
                AssignedBy = r.IsDBNull(9) ? null : r.GetString(9),
                Notes = r.IsDBNull(10) ? null : r.GetString(10)
            });
        return list;
    }

    public static void InsertAssignment(AssetAssignment aa)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            INSERT INTO asset_assignments (asset_id,user_id,office_id,assigned_at,assigned_by,notes)
            VALUES (@aid,@uid,@oid,@aat,@ab,@notes)", conn);
        cmd.Parameters.AddWithValue("aid", aa.AssetId);
        cmd.Parameters.AddWithValue("uid", aa.UserId);
        cmd.Parameters.AddWithValue("oid", (object?)aa.OfficeId ?? DBNull.Value);
        cmd.Parameters.AddWithValue("aat", aa.AssignedAt);
        cmd.Parameters.AddWithValue("ab", (object?)aa.AssignedBy ?? DBNull.Value);
        cmd.Parameters.AddWithValue("notes", (object?)aa.Notes ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public static void ReturnAsset(int assignmentId, int? returnOfficeId = null, string? notes = null)
    {
        using var conn = Database.GetConnection(); conn.Open();

        // Zaktualizuj rekord przypisania
        var notesClause = notes != null ? ", notes=@notes" : "";
        var sql = $"UPDATE asset_assignments SET returned_at=NOW(){notesClause} WHERE id=@id AND returned_at IS NULL";
        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", assignmentId);
        if (notes != null) cmd.Parameters.AddWithValue("notes", notes);
        cmd.ExecuteNonQuery();

        // Jeśli podano biuro zwrotu — przenieś asset do tego biura
        if (returnOfficeId.HasValue)
        {
            using var cmd2 = new NpgsqlCommand(
                "UPDATE assets SET office_id=@oid WHERE asset_id = (SELECT asset_id FROM asset_assignments WHERE id=@id2)",
                conn);
            cmd2.Parameters.AddWithValue("oid", returnOfficeId.Value);
            cmd2.Parameters.AddWithValue("id2", assignmentId);
            cmd2.ExecuteNonQuery();
        }
    }

    public static void DeleteAssignment(int id)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM asset_assignments WHERE id=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    // ── REPAIRS ───────────────────────────────────────────────────────────────

    public static List<RepairHistory> GetRepairs()
    {
        var list = new List<RepairHistory>();
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            SELECT r.repair_id,r.asset_id,a.serial_number,r.repair_date,
                   r.vendor,r.description,r.cost,r.status::text,r.notes
            FROM repair_history r
            JOIN assets a ON a.asset_id=r.asset_id
            ORDER BY r.repair_date DESC", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new RepairHistory
            {
                RepairId = r.GetInt32(0), AssetId = r.GetInt32(1), SerialNumber = r.GetString(2),
                RepairDate = r.GetDateTime(3),
                Vendor = r.IsDBNull(4) ? null : r.GetString(4),
                Description = r.GetString(5),
                Cost = r.IsDBNull(6) ? null : r.GetDecimal(6),
                Status = r.GetString(7),
                Notes = r.IsDBNull(8) ? null : r.GetString(8)
            });
        return list;
    }

    public static void InsertRepair(RepairHistory rep)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            INSERT INTO repair_history (asset_id,repair_date,vendor,description,cost,status,notes)
            VALUES (@aid,@rd,@ven,@desc,@cost,@status::repair_status,@notes)", conn);
        cmd.Parameters.AddWithValue("aid", rep.AssetId);
        cmd.Parameters.AddWithValue("rd", rep.RepairDate);
        cmd.Parameters.AddWithValue("ven", (object?)rep.Vendor ?? DBNull.Value);
        cmd.Parameters.AddWithValue("desc", rep.Description);
        cmd.Parameters.AddWithValue("cost", (object?)rep.Cost ?? DBNull.Value);
        cmd.Parameters.AddWithValue("status", rep.Status);
        cmd.Parameters.AddWithValue("notes", (object?)rep.Notes ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public static void UpdateRepair(RepairHistory rep)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand(@"
            UPDATE repair_history SET asset_id=@aid,repair_date=@rd,vendor=@ven,
            description=@desc,cost=@cost,status=@status::repair_status,notes=@notes
            WHERE repair_id=@id", conn);
        cmd.Parameters.AddWithValue("id", rep.RepairId);
        cmd.Parameters.AddWithValue("aid", rep.AssetId);
        cmd.Parameters.AddWithValue("rd", rep.RepairDate);
        cmd.Parameters.AddWithValue("ven", (object?)rep.Vendor ?? DBNull.Value);
        cmd.Parameters.AddWithValue("desc", rep.Description);
        cmd.Parameters.AddWithValue("cost", (object?)rep.Cost ?? DBNull.Value);
        cmd.Parameters.AddWithValue("status", rep.Status);
        cmd.Parameters.AddWithValue("notes", (object?)rep.Notes ?? DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public static void DeleteRepair(int id)
    {
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("DELETE FROM repair_history WHERE repair_id=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }

    // ── VIEWS ─────────────────────────────────────────────────────────────────

    public static List<ActiveAssignment> GetActiveAssignments()
    {
        var list = new List<ActiveAssignment>();
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("SELECT * FROM active_assignments ORDER BY office_code,serial_number", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new ActiveAssignment
            {
                AssetId = r.GetInt32(r.GetOrdinal("asset_id")),
                SerialNumber = r.GetString(r.GetOrdinal("serial_number")),
                Manufacturer = r.GetString(r.GetOrdinal("manufacturer")),
                ModelName = r.GetString(r.GetOrdinal("model_name")),
                Status = r.GetString(r.GetOrdinal("status")),
                MacAddress = r.IsDBNull(r.GetOrdinal("mac_address")) ? null : r.GetString(r.GetOrdinal("mac_address")),
                CurrentUserName = r.IsDBNull(r.GetOrdinal("current_user_name")) ? null : r.GetString(r.GetOrdinal("current_user_name")),
                CurrentUserEmail = r.IsDBNull(r.GetOrdinal("current_user_email")) ? null : r.GetString(r.GetOrdinal("current_user_email")),
                Department = r.IsDBNull(r.GetOrdinal("department")) ? null : r.GetString(r.GetOrdinal("department")),
                OfficeCode = r.IsDBNull(r.GetOrdinal("office_code")) ? null : r.GetString(r.GetOrdinal("office_code")),
                OfficeName = r.IsDBNull(r.GetOrdinal("office_name")) ? null : r.GetString(r.GetOrdinal("office_name")),
                OfficeCity = r.IsDBNull(r.GetOrdinal("office_city")) ? null : r.GetString(r.GetOrdinal("office_city")),
                AssignedAt = r.IsDBNull(r.GetOrdinal("assigned_at")) ? null : r.GetDateTime(r.GetOrdinal("assigned_at")),
                WarrantyEnd = r.IsDBNull(r.GetOrdinal("warranty_end")) ? null : r.GetDateTime(r.GetOrdinal("warranty_end")),
                WarrantyStatus = r.IsDBNull(r.GetOrdinal("warranty_status")) ? null : r.GetString(r.GetOrdinal("warranty_status"))
            });
        return list;
    }

    public static List<RepairSummary> GetRepairSummary()
    {
        var list = new List<RepairSummary>();
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("SELECT * FROM repair_summary ORDER BY total_repair_cost DESC", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new RepairSummary
            {
                AssetId = r.GetInt32(r.GetOrdinal("asset_id")),
                SerialNumber = r.GetString(r.GetOrdinal("serial_number")),
                Model = r.GetString(r.GetOrdinal("model")),
                TotalRepairs = (int)r.GetInt64(r.GetOrdinal("total_repairs")),
                TotalRepairCost = r.GetDecimal(r.GetOrdinal("total_repair_cost")),
                LastRepairDate = r.IsDBNull(r.GetOrdinal("last_repair_date")) ? null : r.GetDateTime(r.GetOrdinal("last_repair_date"))
            });
        return list;
    }

    public static List<OfficeInventory> GetOfficeInventory()
    {
        var list = new List<OfficeInventory>();
        using var conn = Database.GetConnection(); conn.Open();
        using var cmd = new NpgsqlCommand("SELECT * FROM office_inventory", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(new OfficeInventory
            {
                Code = r.GetString(r.GetOrdinal("code")),
                OfficeName = r.GetString(r.GetOrdinal("office_name")),
                City = r.GetString(r.GetOrdinal("city")),
                ContactPerson = r.IsDBNull(r.GetOrdinal("contact_person")) ? null : r.GetString(r.GetOrdinal("contact_person")),
                ContactPhone = r.IsDBNull(r.GetOrdinal("contact_phone")) ? null : r.GetString(r.GetOrdinal("contact_phone")),
                TotalAssets = (int)r.GetInt64(r.GetOrdinal("total_assets")),
                InStock = (int)r.GetInt64(r.GetOrdinal("in_stock")),
                Assigned = (int)r.GetInt64(r.GetOrdinal("assigned")),
                PendingReturn = (int)r.GetInt64(r.GetOrdinal("pending_return")),
                Missing = (int)r.GetInt64(r.GetOrdinal("missing")),
                Lost = (int)r.GetInt64(r.GetOrdinal("lost"))
            });
        return list;
    }
}
