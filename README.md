# Asset Tracker — Windows Forms
### Desktopowa aplikacja do zarządzania sprzętem IT

**Autor: Maciej H. Banasiak**
**Przedmiot: PSI 2025/2026**
**Technologia: C# .NET 8 + Windows Forms + PostgreSQL 16**

---

## 1. Opis projektu

Asset Tracker to desktopowa aplikacja Windows Forms służąca do zarządzania sprzętem IT w organizacji. Zastępuje arkusze Excel jako narzędzie do śledzenia laptopów, ich przypisań do pracowników, historii napraw i terminów gwarancji.

Aplikacja jest **pierwowzorem i prototypem** systemu Vaultis — pełnoprawnej aplikacji webowej SaaS zbudowanej w Blazor Server. Asset Tracker demonstruje te same koncepty (wzorzec Repository, model danych, triggery PostgreSQL) w środowisku desktopowym WinForms.

---

## 2. Stack technologiczny

| Technologia | Wersja | Zastosowanie |
|-------------|--------|-------------|
| C# / .NET | 8.0 | Język i framework |
| Windows Forms | 8.0 | Interfejs graficzny (GUI) |
| PostgreSQL | 16 | Relacyjna baza danych |
| Npgsql | 8.x | Driver ADO.NET — połączenie z PostgreSQL |
| CsvHelper | 33.x | Import i eksport plików CSV |
| LiveCharts2 | 2.x | Wykresy kołowy i słupkowy |

---

## 3. Wymagania

- Windows 10/11 (WinForms działa tylko na Windows)
- .NET 8 SDK
- Docker Desktop (do uruchomienia PostgreSQL)

---

## 4. Uruchomienie

```powershell
# 1. Uruchom bazę danych
docker compose up -d

# 2. Załaduj schemat i dane demo
docker exec asset_tracker_db psql -U asset_user -d asset_tracker -f /SQL/init.sql
docker exec asset_tracker_db psql -U asset_user -d asset_tracker -f /SQL/seed.sql

# 3. Uruchom w Visual Studio lub przez terminal:
cd AssetTracker
dotnet run
```

### Dane logowania — okno ConnectionForm

| Pole | Wartość |
|------|---------|
| Host | localhost |
| Port | 5432 |
| Baza danych | asset_tracker |
| Użytkownik | asset_user |
| Hasło | PSI_Zaliczenie_2026_Maciej_Banasiak |

---

## 5. Funkcjonalności

### Dashboard
Karty statystyk (łącznie, na stanie, wydane, naprawy w toku, gwarancje wygasające), panel ostatniej aktywności (10 ostatnich przypisań/zwrotów), szybkie akcje — skróty do najważniejszych operacji.

### Sprzęt (Assets)
Lista urządzeń z kolorowaniem wierszy wg statusu, formularz dodawania/edycji, import masowy z CSV, wyszukiwarka live, paginacja 50 wierszy/stronę.

**Statusy:** `stock` (na stanie) → `given` (wydany) → `pending_return` (oczekuje zwrotu) → `stock` (po zwrocie) | `missing` (zaginiony) | `lost` (utracony)

### Przypisania
Historia przypisań z zakładkami Wszystkie/Na stanie/Wydane. Nowe przypisanie przez wybór z list rozwijanych. Rejestracja zwrotu zachowuje historię (ustawia `returned_at`, nie usuwa rekordu).

### Naprawy
Lista napraw z kolorowaniem statusu. Formularz: asset, data, serwisant, opis, koszt, status. Podsumowanie kosztów per asset z widoku SQL.

### Widoki i Wykresy
Trzy tabele z widoków SQL (`active_assignments`, `repair_summary`, `office_inventory`) + wykres kołowy gwarancji + wykres słupkowy kosztów napraw (LiveCharts2).

### Dziennik zdarzeń
Historia zmian statusów, przypisań i zwrotów — zapisywana automatycznie przez triggery PostgreSQL. Filtrowanie po kategorii.

---

## 6. Architektura

### Warstwy

```
Forms (UI)  →  Repository (SQL)  →  Database (połączenie)  →  PostgreSQL
                    ↑
               Models (POCO)
```

### Wzorce projektowe

| Wzorzec | Gdzie | Opis |
|---------|-------|------|
| Repository | `Repository.cs` | Ukrywa SQL przed UI. Jeden punkt dostępu do bazy. |
| Template Method | `CrudPanel.cs` | Szkielet CRUD — klasy pochodne implementują szczegóły. |
| Lazy Init | `MainForm.cs` | Panele tworzone przy pierwszym wejściu (`??=`). |
| Static Factory | `Database.cs`, `Toast.cs` | Jednolite tworzenie połączeń i powiadomień. |

### Hierarchia klas

```
CrudPanel (abstract)
├── AssetsPanel       — sprzęt
├── UsersPanel        — pracownicy
├── OfficesPanel      — biura
└── RepairsPanel      — naprawy

MainForm
├── DashboardPanel
├── AssignmentsPanel  — zakładki (DarkTabControl)
├── LaptopModelsPanel — zakładki per producent
├── ViewsPanel        — widoki SQL + wykresy
└── AuditLogPanel     — dziennik zdarzeń
```

---

## 7. Baza danych

### Tabele

| Tabela | Opis |
|--------|------|
| `offices` | Biura i lokalizacje |
| `laptop_models` | Katalog modeli sprzętu |
| `users` | Pracownicy |
| `assets` | Fizyczne egzemplarze (nr seryjny, MAC, status) |
| `asset_assignments` | Historia przypisań |
| `repair_history` | Historia napraw z kosztami |
| `audit_log` | Automatyczny dziennik zmian (triggery) |

### Widoki SQL

| Widok | Opis |
|-------|------|
| `active_assignments` | JOIN 5 tabel — aktywne przypisania z danymi o gwarancji |
| `repair_summary` | Agregat — suma kosztów i liczba napraw per asset |
| `office_inventory` | Agregat — stany sprzętu per biuro |

### Triggery PostgreSQL

| Trigger | Co robi |
|---------|---------|
| normalize_serial | UPPER + TRIM na serial_number i MAC przy INSERT/UPDATE |
| sync_on_assign | Przy nowym przypisaniu: `status='given'`, ustawia `current_user_id` |
| sync_on_return | Przy zwrocie: `status='stock'`, czyści `current_user_id` |
| prevent_delete | Blokuje usunięcie assetu ze statusem `given` lub `pending_return` |
| updated_at ×3 | Automatyczna aktualizacja `updated_at` na assets/offices/laptop_models |
| warranty_check | NOTICE gdy naprawa dotyczy sprzętu na aktywnej gwarancji |
| single_assign | Blokuje drugie aktywne przypisanie tego samego assetu |
| assign_limit | Przy 3.+ przypisaniu wymaga wypełnienia pola notes |
| audit_status | Każda zmiana statusu → INSERT do audit_log |

---

## 8. Struktura plików

```
AssetTracker/
├── Data/
│   ├── Database.cs      — połączenie z bazą (static, connection pool)
│   └── Repository.cs    — wszystkie zapytania SQL (CRUD per tabela + widoki)
├── Models/
│   └── Models.cs        — klasy POCO: Office, LaptopModel, User, Asset itd.
├── Forms/
│   ├── DarkTheme.cs     — AppInfo (autor/wersja) + paleta kolorów dark mode
│   ├── ConnectionForm.cs— okno logowania (custom drawing, zaokrąglone rogi)
│   ├── MainForm.cs      — główne okno (sidebar, lazy init paneli, Ctrl+1-9)
│   ├── DashboardPanel.cs— ekran główny z kartami i aktywnością
│   ├── CrudPanel.cs     — klasa bazowa CRUD (wzorzec Template Method)
│   ├── AssetsPanel.cs   — zarządzanie sprzętem + AssetEditDialog
│   ├── AssignmentsRepairsPanels.cs — przypisania i naprawy
│   ├── OtherPanels.cs   — pracownicy, biura, modele laptopów
│   ├── ViewsPanel.cs    — widoki SQL + wykresy LiveCharts2
│   ├── AuditLogPanel.cs — dziennik zdarzeń
│   ├── PaginatedGrid.cs — DataGridView z paginacją (50 wierszy/str.)
│   ├── CustomTabControl.cs — własne zakładki (bez białych pasków systemowych)
│   └── ToastNotification.cs — powiadomienia pop-up (fade in/out)
├── Services/
│   └── CsvImportService.cs — import CSV row-by-row z obsługą błędów
└── AssetTracker.csproj
SQL/
├── init.sql     — schemat bazy (tabele, ENUM, triggery, widoki)
└── seed.sql     — dane demonstracyjne
docker-compose.yml
```

---

## 9. Kluczowe decyzje techniczne

**Raw SQL zamiast Entity Framework** — pełna kontrola nad zapytaniami, zgodna z wymaganiem wykazania znajomości PostgreSQL i widoków SQL.

**DarkTabControl zamiast systemowego TabControl** — systemowy TabControl rysuje biały pasek nad zakładkami przez Windows GDI którego nie da się usunąć żadną właściwością. Własna implementacja daje pełną kontrolę.

**ToastNotification jako Form** — Label nie może być wyświetlony "ponad" innymi kontrolkami. `Form` z `TopMost=true` jest zawsze na wierzchu i obsługuje animację przez właściwość `Opacity`.

**Connection pool Npgsql** — każda metoda Repository otwiera i zamyka własne połączenie w bloku `using`. Npgsql zarządza pulą — "nowe" połączenie pochodzi z gotowej puli, nie tworzy nowego TCP za każdym razem.

---

*Asset Tracker v1.0 — Maciej H. Banasiak — PSI 2025/2026*
