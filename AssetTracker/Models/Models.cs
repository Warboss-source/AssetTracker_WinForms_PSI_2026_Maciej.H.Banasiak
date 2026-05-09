// ============================================================================
// Models.cs — modele danych (klasy reprezentujące tabele i widoki w bazie)
//
// Autor: Maciej H. Banasiak
// Projekt: Asset Tracker — PSI 2025/2026
//
// CO TO SĄ MODELE?
// Każda klasa tutaj odpowiada jednej tabeli lub widokowi w PostgreSQL.
// Klasy te zawierają TYLKO właściwości (dane) — żadnej logiki biznesowej.
// Logika zapisu/odczytu do bazy jest w Repository.cs.
//
// To jest wzorzec projektowy POCO (Plain Old CLR Objects) lub
// DTO (Data Transfer Object) — prosta klasa do przenoszenia danych.
//
// MAPOWANIE KLAS NA TABELE:
//   Office           → tabela: offices
//   LaptopModel      → tabela: laptop_models
//   User             → tabela: users
//   Asset            → tabela: assets
//   AssetAssignment  → tabela: asset_assignments
//   RepairHistory    → tabela: repair_history
//
// MODELE WIDOKÓW (dane z kilku tabel połączonych JOIN-em):
//   ActiveAssignment → widok: active_assignments
//   RepairSummary    → widok: repair_summary
//   OfficeInventory  → widok: office_inventory
// ============================================================================

namespace AssetTracker.Models;

/// <summary>
/// Biuro — jedna z lokalizacji firmy (np. Warszawa, Kraków, Gdańsk).
///
/// RELACJE:
///   Jeden pracownik (User) należy do jednego biura → users.office_id → offices.office_id
///   Jeden asset fizycznie przebywa w jednym biurze → assets.office_id → offices.office_id
/// </summary>
public class Office
{
    public int     OfficeId      { get; set; }  // Klucz główny z bazy (SERIAL)
    public string  Code          { get; set; } = "";  // Kod 3-literowy np. WAW, KRK, GDN — unikalny
    public string  Name          { get; set; } = "";  // Pełna nazwa np. "Warszawa — Centrala"
    public string  City          { get; set; } = "";
    public string  Country       { get; set; } = "Polska";
    public string? Street        { get; set; }  // ? = może być NULL (nullable)
    public string? PostalCode    { get; set; }
    public string? ContactPerson { get; set; }  // Osoba do kontaktu w tym biurze
    public string? ContactEmail  { get; set; }
    public string? ContactPhone  { get; set; }
    public bool    Active        { get; set; } = true;  // false = biuro zamknięte

    // ToString() używany przez ComboBox — pokazuje "[WAW] Warszawa — Centrala"
    // zamiast domyślnego "AssetTracker.Models.Office"
    public override string ToString() => $"[{Code}] {Name}";
}

/// <summary>
/// Model laptopa — szablon sprzętowy dla konkretnych egzemplarzy.
///
/// ANALOGIA: Model to "wzorzec" jak "Dell Latitude 5540 i5/16GB/512SSD".
/// Każdy fizyczny laptop (Asset) to konkretny egzemplarz tego modelu
/// z własnym numerem seryjnym.
///
/// RELACJA: Jeden model może mieć wiele assetów (1 do wielu).
/// → laptop_models.id ← assets.model_id
/// </summary>
public class LaptopModel
{
    public int       Id            { get; set; }  // Klucz główny
    public string    Manufacturer  { get; set; } = "";  // np. Dell, Lenovo, Apple, HP
    public string    ModelName     { get; set; } = "";  // np. Latitude 5540, ThinkPad T14
    public string?   Cpu           { get; set; }        // np. Intel Core i5-1345U
    public int?      RamGb         { get; set; }        // np. 16 (GB), null = nie podano
    public int?      StorageGb     { get; set; }        // np. 512 (GB)
    public string?   StorageType   { get; set; }        // SSD | HDD | NVMe
    public decimal?  PurchasePrice { get; set; }        // Cena zakupu netto w PLN
    public DateTime? WarrantyStart { get; set; }        // Data początku gwarancji
    public DateTime? WarrantyEnd   { get; set; }        // Data końca gwarancji — triggery DB pilnują
    public string?   Notes         { get; set; }

    // ToString() dla ComboBox w dialogu edycji assetu
    public override string ToString() => $"{Manufacturer} {ModelName}";
}

/// <summary>
/// Pracownik — osoba której można przypisać sprzęt.
///
/// WAŻNE: User tutaj to PRACOWNIK firmy (kto dostaje laptop),
/// a nie konto systemowe (kto loguje się do aplikacji).
/// Aplikacja nie ma własnego systemu logowania — łączy się do bazy
/// przez ConnectionForm.
/// </summary>
public class User
{
    public int     UserId      { get; set; }
    public string  FullName    { get; set; } = "";       // Imię i nazwisko
    public string  Email       { get; set; } = "";       // Email firmowy — unikalny w bazie
    public string? Department  { get; set; }             // Dział np. IT, HR, Finance
    public string? ProjectCode { get; set; }             // Kod projektu np. PRJ-2024-IT
    public int?    OfficeId    { get; set; }             // FK → offices.office_id
    public string? OfficeName  { get; set; }             // Denormalizacja — pobierana przez JOIN w GetUsers()
    public bool    Active      { get; set; } = true;     // false = pracownik nieaktywny (zwolniony)

    // ToString() dla ComboBox w dialogu przypisania sprzętu
    public override string ToString() => FullName;
}

/// <summary>
/// Fizyczny egzemplarz sprzętu (konkretny laptop z numerem seryjnym).
///
/// STATUSY ASSETU (typ ENUM w PostgreSQL — tylko te wartości są dozwolone):
///   stock          — w magazynie, dostępny do przypisania
///   given          — wydany pracownikowi (current_user_id nie jest null)
///   missing        — zgłoszony jako zaginiony, w trakcie poszukiwania
///   pending_return — pracownik odchodzi i musi zwrócić sprzęt
///   lost           — oficjalnie utracony na zawsze
///
/// TRIGGERY W BAZIE DANYCH (automatyczne działania PostgreSQL):
///   T1 — normalizuje serial_number i mac_address do UPPERCASE przy INSERT/UPDATE
///   T2 — przy nowym przypisaniu (INSERT w asset_assignments): ustawia status='given',
///        current_user_id i office_id w tabeli assets
///   T3 — przy zwrocie (UPDATE returned_at): cofa status na 'stock', czyści current_user_id
/// </summary>
public class Asset
{
    public int      AssetId         { get; set; }
    public int      ModelId         { get; set; }          // FK → laptop_models.id
    public string   ModelDisplay    { get; set; } = "";    // "Dell Latitude 5540" — denormalizacja przez JOIN
    public string   SerialNumber    { get; set; } = "";    // Unikalny identyfikator fizyczny sprzętu
    public string?  MacAddress      { get; set; }          // Format: AA:BB:CC:DD:EE:FF
    public string   Status          { get; set; } = "stock";
    public int?     CurrentUserId   { get; set; }          // FK → users.user_id (null gdy status = stock)
    public string?  CurrentUserName { get; set; }          // Denormalizacja — JOIN z tabelą users
    public int?     OfficeId        { get; set; }          // FK → offices.office_id
    public string?  OfficeName      { get; set; }          // Denormalizacja — JOIN z tabelą offices
    public DateTime?PurchasedAt     { get; set; }
    public string?  Notes           { get; set; }

    /// <summary>
    /// Formatowanie dla ListBox w dialogach (AssignmentAddDialog, RepairEditDialog).
    /// PadRight wyrównuje kolumny — działa tylko z czcionką monospace (Consolas, Courier).
    /// Przykład: "SN-00042       Dell Latitude 5540            [WAW]"
    /// </summary>
    public override string ToString()
    {
        // PadRight(12) = uzupełnia do 12 znaków spacjami
        string sn    = SerialNumber.PadRight(12);
        // Skracamy jeśli za długie, potem wyrównujemy do 30 znaków
        string model = (ModelDisplay.Length > 28 ? ModelDisplay[..28] : ModelDisplay).PadRight(30);
        string biuro = OfficeName ?? "—";
        return $"{sn}  {model}  [{biuro}]";
    }
}

/// <summary>
/// Jedno przypisanie sprzętu do pracownika.
///
/// Historia przypisań jest zachowana na zawsze — nawet po zwrocie rekord
/// pozostaje w tabeli z ustawionym returned_at.
///
/// AKTYWNE przypisanie = rekord gdzie returned_at IS NULL
/// HISTORYCZNE przypisanie = rekord gdzie returned_at ma datę zwrotu
///
/// TRIGGERY BAZODANOWE:
///   T7 — blokuje przypisanie jeśli asset jest już wydany innemu pracownikowi
///   T8 — przy 3. i kolejnym przypisaniu wymaga wypełnienia pola notes
/// </summary>
public class AssetAssignment
{
    public int      Id          { get; set; }
    public int      AssetId     { get; set; }      // FK → assets.asset_id
    public string   SerialNumber{ get; set; } = ""; // Denormalizacja (JOIN z assets)
    public int      UserId      { get; set; }      // FK → users.user_id
    public string   UserName    { get; set; } = ""; // Denormalizacja (JOIN z users)
    public int?     OfficeId    { get; set; }
    public string?  OfficeName  { get; set; }       // Denormalizacja (JOIN z offices)
    public DateTime AssignedAt  { get; set; }       // Kiedy wydano sprzęt
    public DateTime?ReturnedAt  { get; set; }       // NULL = przypisanie AKTYWNE
    public string?  AssignedBy  { get; set; }       // Kto wydał (imię lub login)
    public string?  Notes       { get; set; }
}

/// <summary>
/// Jeden wpis historii napraw assetu.
///
/// STATUS NAPRAWY (ENUM w PostgreSQL):
///   in_progress — naprawa w toku
///   completed   — zakończona pomyślnie
///   cancelled   — anulowana
///
/// TRIGGER T6 — ostrzega (NOTICE) gdy dodajemy naprawę dla sprzętu
/// który ma aktywną gwarancję — sugeruje zgłoszenie gwarancyjne.
/// </summary>
public class RepairHistory
{
    public int      RepairId    { get; set; }
    public int      AssetId     { get; set; }
    public string   SerialNumber{ get; set; } = ""; // Denormalizacja
    public DateTime RepairDate  { get; set; }
    public string?  Vendor      { get; set; }       // Zewnętrzny serwis np. "Dell Service PL"
    public string   Description { get; set; } = "";
    public decimal? Cost        { get; set; }       // Koszt naprawy w PLN
    public string   Status      { get; set; } = "in_progress";
    public string?  Notes       { get; set; }
}

// ============================================================================
// MODELE WIDOKÓW SQL
// Widok (VIEW) w PostgreSQL to zapisane zapytanie SELECT z JOIN-ami.
// Zamiast pisać długi JOIN za każdym razem w C# — używamy gotowego widoku.
// Poniższe klasy to modele danych zwracanych przez te widoki.
// ============================================================================

/// <summary>
/// Model danych z widoku SQL: active_assignments
///
/// Widok łączy tabele: assets + laptop_models + users + offices + asset_assignments
/// Zawiera TYLKO aktywne przypisania (returned_at IS NULL).
/// Dodaje kolumnę warranty_status obliczaną z warranty_end:
///   valid          = gwarancja ważna
///   expiring_soon  = wygasa w ciągu 90 dni
///   expired        = już wygasła
///
/// Używany przez: zakładkę "Aktywne przypisania" i wykres kołowy gwarancji.
/// </summary>
public class ActiveAssignment
{
    public int      AssetId          { get; set; }
    public string   SerialNumber     { get; set; } = "";
    public string   Manufacturer     { get; set; } = "";
    public string   ModelName        { get; set; } = "";
    public string   Status           { get; set; } = "";
    public string?  MacAddress       { get; set; }
    public string?  CurrentUserName  { get; set; }
    public string?  CurrentUserEmail { get; set; }
    public string?  Department       { get; set; }
    public string?  OfficeCode       { get; set; }
    public string?  OfficeName       { get; set; }
    public string?  OfficeCity       { get; set; }
    public DateTime?AssignedAt       { get; set; }
    public DateTime?WarrantyEnd      { get; set; }
    public string?  WarrantyStatus   { get; set; }  // valid | expiring_soon | expired
}

/// <summary>
/// Model danych z widoku SQL: repair_summary
///
/// Widok agreguje (GROUP BY) naprawy per asset — sumuje koszty i liczbę napraw.
/// Używany przez: zakładkę "Podsumowanie napraw" i wykres słupkowy kosztów.
/// </summary>
public class RepairSummary
{
    public int      AssetId         { get; set; }
    public string   SerialNumber    { get; set; } = "";
    public string   Model           { get; set; } = "";  // "Dell Latitude 5540"
    public int      TotalRepairs    { get; set; }
    public decimal  TotalRepairCost { get; set; }
    public DateTime?LastRepairDate  { get; set; }
}

/// <summary>
/// Model danych z widoku SQL: office_inventory
///
/// Widok agreguje stan sprzętu per biuro.
/// Używany przez: zakładkę "Stan biur" i wykres słupkowy.
/// </summary>
public class OfficeInventory
{
    public string  Code          { get; set; } = "";
    public string  OfficeName    { get; set; } = "";
    public string  City          { get; set; } = "";
    public string? ContactPerson { get; set; }
    public string? ContactPhone  { get; set; }
    public int     TotalAssets   { get; set; }       // Łącznie
    public int     InStock       { get; set; }       // status = 'stock'
    public int     Assigned      { get; set; }       // status = 'given'
    public int     PendingReturn { get; set; }       // status = 'pending_return'
    public int     Missing       { get; set; }       // status = 'missing'
    public int     Lost          { get; set; }       // status = 'lost'
}
