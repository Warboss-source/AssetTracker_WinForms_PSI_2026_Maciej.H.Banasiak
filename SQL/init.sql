-- ============================================================================
--  Asset Tracker — Kompletny init.sql
--  Wersja: 3.0  |  PostgreSQL 14+
--
--  Zawiera:
--    1. Typy ENUM
--    2. Tabela: offices          ← nowa
--    3. Tabela: laptop_models
--    4. Tabela: users            ← z office_id
--    5. Tabela: assets           ← z office_id
--    6. Tabela: asset_assignments← z office_id
--    7. Tabela: repair_history
--    8. Tabela: asset_documents
--    9. Tabela: asset_status_log
--   10. Tabela: assignment_audit_log
--   11. Indeksy
--   12. Funkcje i triggery (7 szt.)
--   13. Widoki: active_assignments, repair_summary, office_inventory
--   14. Przykładowe dane testowe
-- ============================================================================


-- ============================================================================
-- 1. TYPY ENUM
-- ============================================================================

CREATE TYPE asset_status AS ENUM (
    'stock',
    'given',
    'missing',
    'pending_return',
    'lost'
);

CREATE TYPE doc_type AS ENUM (
    'invoice',
    'photo',
    'manual',
    'warranty',
    'other'
);

CREATE TYPE repair_status AS ENUM (
    'in_progress',
    'completed',
    'cancelled'
);


-- ============================================================================
-- 2. TABELA: offices
-- Słownik biur — musi być PIERWSZA, bo users i assets na nią wskazują
-- ============================================================================

CREATE TABLE offices (
    office_id           SERIAL PRIMARY KEY,
    code                VARCHAR(10)  NOT NULL UNIQUE,   -- np. WAW, LDZ, GDN
    name                VARCHAR(150) NOT NULL,           -- pełna nazwa biura
    city                VARCHAR(100) NOT NULL,
    country             VARCHAR(100) NOT NULL DEFAULT 'Polska',

    -- adres
    street              VARCHAR(200),                   -- ul. Marszałkowska 10/5
    postal_code         VARCHAR(20),                    -- 00-001

    -- osoba kontaktowa w biurze
    contact_person      VARCHAR(200),                   -- np. Marta Zielińska
    contact_email       VARCHAR(200),
    contact_phone       VARCHAR(30),                    -- np. +48 22 123 45 67

    active              BOOLEAN NOT NULL DEFAULT TRUE,
    created_at          TIMESTAMP DEFAULT NOW(),
    updated_at          TIMESTAMP DEFAULT NOW()
);

CREATE TRIGGER trg_offices_updated_at
    BEFORE UPDATE ON offices
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();


-- ============================================================================
-- 3. TABELA: laptop_models
-- Modele laptopów ze specyfikacją techniczną
-- ============================================================================

CREATE TABLE laptop_models (
    id              SERIAL PRIMARY KEY,
    manufacturer    VARCHAR(100) NOT NULL,
    model_name      VARCHAR(150) NOT NULL,
    cpu             VARCHAR(150),
    ram_gb          INTEGER,
    storage_gb      INTEGER,
    storage_type    VARCHAR(20) CHECK (storage_type IN ('SSD', 'HDD', 'NVMe')),
    purchase_price  DECIMAL(10, 2),
    warranty_start  DATE,
    warranty_end    DATE,
    notes           TEXT,
    created_at      TIMESTAMP DEFAULT NOW(),
    updated_at      TIMESTAMP DEFAULT NOW(),
    CONSTRAINT chk_warranty CHECK (warranty_end >= warranty_start)
);


-- ============================================================================
-- 4. TABELA: users
-- Pracownicy / osoby, którym przypisujemy sprzęt
-- office_id → do którego biura należy pracownik
-- ============================================================================

CREATE TABLE users (
    user_id      SERIAL PRIMARY KEY,
    full_name    VARCHAR(200) NOT NULL,
    email        VARCHAR(200) UNIQUE NOT NULL,
    department   VARCHAR(100),
    project_code VARCHAR(50),            -- kod projektu np. PRJ-2024-001
    office_id    INTEGER REFERENCES offices(office_id),
    active       BOOLEAN DEFAULT TRUE,
    created_at   TIMESTAMP DEFAULT NOW()
);


-- ============================================================================
-- 5. TABELA: assets
-- Główna tabela — każdy fizyczny egzemplarz sprzętu
-- office_id → w którym biurze asset aktualnie przebywa (stock lub przypisany)
-- ============================================================================

CREATE TABLE assets (
    asset_id        SERIAL PRIMARY KEY,
    model_id        INTEGER NOT NULL REFERENCES laptop_models(id),
    serial_number   VARCHAR(100) UNIQUE NOT NULL,
    mac_address     VARCHAR(17) UNIQUE CHECK (mac_address ~ '^([0-9A-Fa-f]{2}:){5}[0-9A-Fa-f]{2}$'),
    status          asset_status NOT NULL DEFAULT 'stock',
    current_user_id INTEGER REFERENCES users(user_id),
    office_id       INTEGER REFERENCES offices(office_id),
    purchased_at    DATE,
    notes           TEXT,
    created_at      TIMESTAMP DEFAULT NOW(),
    updated_at      TIMESTAMP DEFAULT NOW()
);


-- ============================================================================
-- 6. TABELA: asset_assignments
-- Historia przypisań — kto miał sprzęt, kiedy i w którym biurze
-- office_id → niezmienialny zapis historyczny (nawet po zmianie biura przez usera)
-- ============================================================================

CREATE TABLE asset_assignments (
    id              SERIAL PRIMARY KEY,
    asset_id        INTEGER NOT NULL REFERENCES assets(asset_id),
    user_id         INTEGER NOT NULL REFERENCES users(user_id),
    office_id       INTEGER REFERENCES offices(office_id),
    assigned_at     TIMESTAMP NOT NULL DEFAULT NOW(),
    returned_at     TIMESTAMP,
    assigned_by     VARCHAR(200),
    notes           TEXT,
    CONSTRAINT chk_dates CHECK (returned_at IS NULL OR returned_at >= assigned_at)
);


-- ============================================================================
-- 7. TABELA: repair_history
-- Historia napraw każdego assetu
-- ============================================================================

CREATE TABLE repair_history (
    repair_id       SERIAL PRIMARY KEY,
    asset_id        INTEGER NOT NULL REFERENCES assets(asset_id),
    repair_date     DATE NOT NULL DEFAULT CURRENT_DATE,
    vendor          VARCHAR(200),
    description     TEXT NOT NULL,
    cost            DECIMAL(10, 2),
    status          repair_status NOT NULL DEFAULT 'in_progress',
    notes           TEXT,
    created_at      TIMESTAMP DEFAULT NOW(),
    updated_at      TIMESTAMP DEFAULT NOW()
);


-- ============================================================================
-- 8. TABELA: asset_documents
-- Zdjęcia, faktury, dokumentacja (linki do plików)
-- ============================================================================

CREATE TABLE asset_documents (
    doc_id          SERIAL PRIMARY KEY,
    asset_id        INTEGER REFERENCES assets(asset_id),
    model_id        INTEGER REFERENCES laptop_models(id),
    doc_type        doc_type NOT NULL DEFAULT 'other',
    file_name       VARCHAR(300) NOT NULL,
    file_url        TEXT,
    uploaded_at     TIMESTAMP DEFAULT NOW(),
    CONSTRAINT chk_doc_target CHECK (
        (asset_id IS NOT NULL AND model_id IS NULL) OR
        (asset_id IS NULL AND model_id IS NOT NULL)
    )
);


-- ============================================================================
-- 9. TABELA: asset_status_log
-- Pełna historia zmian statusu każdego assetu (audit)
-- ============================================================================

CREATE TABLE asset_status_log (
    log_id      SERIAL PRIMARY KEY,
    asset_id    INTEGER NOT NULL REFERENCES assets(asset_id),
    old_status  asset_status,
    new_status  asset_status NOT NULL,
    changed_at  TIMESTAMP DEFAULT NOW(),
    changed_by  TEXT DEFAULT current_user
);


-- ============================================================================
-- 10. TABELA: assignment_audit_log
-- Pełna historia przypisań i zwrotów (audit)
-- ============================================================================

CREATE TABLE assignment_audit_log (
    log_id          SERIAL PRIMARY KEY,
    asset_id        INTEGER NOT NULL,
    user_id         INTEGER,
    office_id       INTEGER,
    action          TEXT NOT NULL,   -- 'assigned' | 'returned' | 'updated'
    performed_at    TIMESTAMP DEFAULT NOW(),
    performed_by    TEXT DEFAULT current_user,
    notes           TEXT
);


-- ============================================================================
-- 11. INDEKSY
-- ============================================================================

CREATE INDEX idx_assets_status        ON assets(status);
CREATE INDEX idx_assets_model         ON assets(model_id);
CREATE INDEX idx_assets_current_user  ON assets(current_user_id);
CREATE INDEX idx_assets_office        ON assets(office_id);
CREATE INDEX idx_assignments_asset    ON asset_assignments(asset_id);
CREATE INDEX idx_assignments_user     ON asset_assignments(user_id);
CREATE INDEX idx_assignments_office   ON asset_assignments(office_id);
CREATE INDEX idx_repairs_asset        ON repair_history(asset_id);
CREATE INDEX idx_docs_asset           ON asset_documents(asset_id);
CREATE INDEX idx_docs_model           ON asset_documents(model_id);
CREATE INDEX idx_users_office         ON users(office_id);


-- ============================================================================
-- 12. FUNKCJE I TRIGGERY
-- ============================================================================

-- ----------------------------------------------------------------------------
-- F0: Uniwersalny updated_at — używany przez wiele tabel
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION update_updated_at()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_assets_updated_at
    BEFORE UPDATE ON assets
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER trg_models_updated_at
    BEFORE UPDATE ON laptop_models
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

CREATE TRIGGER trg_repairs_updated_at
    BEFORE UPDATE ON repair_history
    FOR EACH ROW EXECUTE FUNCTION update_updated_at();

-- UWAGA: trg_offices_updated_at zdefiniowany zaraz po CREATE TABLE offices (wyżej),
-- bo trigger musi istnieć przed pierwszymi INSERT-ami na tę tabelę.


-- ----------------------------------------------------------------------------
-- T1: Normalizacja serial_number i mac_address
-- Zawsze UPPERCASE + trim → brak duplikatów przez literówki ('sn-001' vs 'SN-001')
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION normalize_serial_number()
RETURNS TRIGGER AS $$
BEGIN
    NEW.serial_number := UPPER(TRIM(NEW.serial_number));
    IF NEW.mac_address IS NOT NULL THEN
        NEW.mac_address := UPPER(TRIM(NEW.mac_address));
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_normalize_serial
    BEFORE INSERT OR UPDATE ON assets
    FOR EACH ROW EXECUTE FUNCTION normalize_serial_number();


-- ----------------------------------------------------------------------------
-- T2: Auto-sync assets przy zmianach w asset_assignments
-- Przy INSERT: ustawia current_user_id, office_id, status = 'given'
-- Przy zwrocie (returned_at ustawiony): czyści user, status = 'stock'
--             office_id w assets ZOSTAJE — sprzęt fizycznie wrócił do biura
-- office_id w przypisaniu kopiuje się z users.office_id (można nadpisać ręcznie)
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION sync_asset_current_user()
RETURNS TRIGGER AS $$
DECLARE
    v_office_id INTEGER;
BEGIN
    IF TG_OP = 'INSERT' THEN
        SELECT office_id INTO v_office_id
        FROM users WHERE user_id = NEW.user_id;

        IF NEW.office_id IS NULL THEN
            NEW.office_id := v_office_id;
        END IF;

        UPDATE assets
        SET current_user_id = NEW.user_id,
            office_id       = COALESCE(NEW.office_id, v_office_id),
            status          = 'given',
            updated_at      = NOW()
        WHERE asset_id = NEW.asset_id;

    ELSIF TG_OP = 'UPDATE' AND NEW.returned_at IS NOT NULL AND OLD.returned_at IS NULL THEN
        UPDATE assets
        SET current_user_id = NULL,
            status          = 'stock',
            updated_at      = NOW()
        WHERE asset_id = NEW.asset_id;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_sync_current_user
    AFTER INSERT OR UPDATE ON asset_assignments
    FOR EACH ROW EXECUTE FUNCTION sync_asset_current_user();


-- ----------------------------------------------------------------------------
-- T3: Log zmian statusu assetu
-- Każda zmiana statusu zapisywana w asset_status_log (przydatne do audytów)
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION log_asset_status_change()
RETURNS TRIGGER AS $$
BEGIN
    IF OLD.status IS DISTINCT FROM NEW.status THEN
        INSERT INTO asset_status_log (asset_id, old_status, new_status)
        VALUES (NEW.asset_id, OLD.status, NEW.status);
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_log_status_change
    AFTER UPDATE ON assets
    FOR EACH ROW EXECUTE FUNCTION log_asset_status_change();


-- ----------------------------------------------------------------------------
-- T4: Audit log przypisań i zwrotów
-- Każde przypisanie i zwrot zapisane z timestampem, biurem i użytkownikiem DB
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION log_assignment_change()
RETURNS TRIGGER AS $$
BEGIN
    IF TG_OP = 'INSERT' THEN
        INSERT INTO assignment_audit_log (asset_id, user_id, office_id, action, notes)
        VALUES (NEW.asset_id, NEW.user_id, NEW.office_id, 'assigned', NEW.notes);

    ELSIF TG_OP = 'UPDATE' AND NEW.returned_at IS NOT NULL AND OLD.returned_at IS NULL THEN
        INSERT INTO assignment_audit_log (asset_id, user_id, office_id, action, notes)
        VALUES (NEW.asset_id, NEW.user_id, NEW.office_id, 'returned', NEW.notes);
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_log_assignment
    AFTER INSERT OR UPDATE ON asset_assignments
    FOR EACH ROW EXECUTE FUNCTION log_assignment_change();


-- ----------------------------------------------------------------------------
-- T5: Blokada usunięcia aktywnego assetu
-- Nie można przypadkowo usunąć sprzętu przypisanego do użytkownika
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION prevent_delete_active_asset()
RETURNS TRIGGER AS $$
BEGIN
    IF OLD.status = 'given' THEN
        RAISE EXCEPTION
            'Nie można usunąć assetu (ID: %) — jest aktualnie przypisany do użytkownika. Najpierw zwróć sprzęt.',
            OLD.asset_id;
    END IF;
    RETURN OLD;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_prevent_delete_active
    BEFORE DELETE ON assets
    FOR EACH ROW EXECUTE FUNCTION prevent_delete_active_asset();


-- ----------------------------------------------------------------------------
-- T6: Ostrzeżenie o wygasłej gwarancji przy dodawaniu naprawy
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION check_warranty_on_repair()
RETURNS TRIGGER AS $$
DECLARE
    v_warranty_end DATE;
    v_model        TEXT;
BEGIN
    SELECT lm.warranty_end, lm.manufacturer || ' ' || lm.model_name
    INTO v_warranty_end, v_model
    FROM assets a
    JOIN laptop_models lm ON a.model_id = lm.id
    WHERE a.asset_id = NEW.asset_id;

    IF v_warranty_end IS NOT NULL AND v_warranty_end < CURRENT_DATE THEN
        RAISE NOTICE
            'UWAGA: Gwarancja modelu "%" wygasła %. Naprawa może być płatna.',
            v_model, v_warranty_end;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_check_warranty
    BEFORE INSERT ON repair_history
    FOR EACH ROW EXECUTE FUNCTION check_warranty_on_repair();


-- ----------------------------------------------------------------------------

-- ----------------------------------------------------------------------------
-- T8: Limit 2 assetów per użytkownik — trzeci wymaga powodu w notes
-- Jeśli user ma już 2 aktywne przypisania, notes musi zawierać powód (niepuste)
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION validate_asset_limit_per_user()
RETURNS TRIGGER AS $$
DECLARE
    v_count INTEGER;
BEGIN
    -- Licz aktywne przypisania tego usera (bez bieżącego rekordu)
    SELECT COUNT(*) INTO v_count
    FROM asset_assignments
    WHERE user_id = NEW.user_id
      AND returned_at IS NULL
      AND id != COALESCE(NEW.id, -1);

    IF v_count >= 2 THEN
        IF NEW.notes IS NULL OR TRIM(NEW.notes) = '' THEN
            RAISE EXCEPTION
                'Użytkownik (ID: %) ma już % aktywne przypisania. Trzeci asset wymaga podania powodu w polu "notes".',
                NEW.user_id, v_count;
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_validate_asset_limit
    BEFORE INSERT OR UPDATE ON asset_assignments
    FOR EACH ROW EXECUTE FUNCTION validate_asset_limit_per_user();

-- T7: Walidacja — jeden asset nie może być przypisany do dwóch osób naraz
-- ----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION validate_single_assignment()
RETURNS TRIGGER AS $$
DECLARE
    v_count INTEGER;
BEGIN
    SELECT COUNT(*) INTO v_count
    FROM asset_assignments
    WHERE asset_id = NEW.asset_id
      AND returned_at IS NULL
      AND id != COALESCE(NEW.id, -1);

    IF v_count > 0 THEN
        RAISE EXCEPTION
            'Asset (ID: %) jest już przypisany do kogoś. Najpierw zarejestruj zwrot.',
            NEW.asset_id;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trg_validate_single_assignment
    BEFORE INSERT OR UPDATE ON asset_assignments
    FOR EACH ROW EXECUTE FUNCTION validate_single_assignment();


-- ============================================================================
-- 13. WIDOKI
-- ============================================================================

-- ----------------------------------------------------------------------------
-- Widok: active_assignments
-- Aktywne przypisania z pełnymi danymi użytkownika, biura i gwarancji
-- ----------------------------------------------------------------------------
CREATE VIEW active_assignments AS
SELECT
    a.asset_id,
    a.serial_number,
    lm.manufacturer,
    lm.model_name,
    a.status,
    a.mac_address,
    u.full_name         AS current_user_name,
    u.email             AS current_user_email,
    u.department,
    o.code              AS office_code,
    o.name              AS office_name,
    o.city              AS office_city,
    o.contact_person    AS office_contact_person,
    o.contact_phone     AS office_contact_phone,
    aa.assigned_at,
    lm.warranty_end,
    CASE
        WHEN lm.warranty_end < CURRENT_DATE THEN 'expired'
        WHEN lm.warranty_end < CURRENT_DATE + INTERVAL '90 days' THEN 'expiring_soon'
        ELSE 'valid'
    END AS warranty_status
FROM assets a
JOIN laptop_models lm ON a.model_id = lm.id
LEFT JOIN users u     ON a.current_user_id = u.user_id
LEFT JOIN offices o   ON a.office_id = o.office_id
LEFT JOIN asset_assignments aa
    ON aa.asset_id = a.asset_id AND aa.returned_at IS NULL;


-- ----------------------------------------------------------------------------
-- Widok: repair_summary
-- Podsumowanie napraw z kosztem per asset
-- ----------------------------------------------------------------------------
CREATE VIEW repair_summary AS
SELECT
    a.asset_id,
    a.serial_number,
    lm.manufacturer || ' ' || lm.model_name AS model,
    COUNT(r.repair_id)                        AS total_repairs,
    COALESCE(SUM(r.cost), 0)                  AS total_repair_cost,
    MAX(r.repair_date)                        AS last_repair_date
FROM assets a
JOIN laptop_models lm ON a.model_id = lm.id
LEFT JOIN repair_history r ON r.asset_id = a.asset_id
GROUP BY a.asset_id, a.serial_number, lm.manufacturer, lm.model_name;


-- ----------------------------------------------------------------------------
-- Widok: office_inventory
-- Stan magazynowy per biuro — ile na stock, przypisanych, zgubionych
-- ----------------------------------------------------------------------------
CREATE VIEW office_inventory AS
SELECT
    o.code,
    o.name                  AS office_name,
    o.city,
    o.contact_person,
    o.contact_phone,
    COUNT(a.asset_id)       AS total_assets,
    COUNT(a.asset_id) FILTER (WHERE a.status = 'stock')          AS in_stock,
    COUNT(a.asset_id) FILTER (WHERE a.status = 'given')          AS assigned,
    COUNT(a.asset_id) FILTER (WHERE a.status = 'pending_return') AS pending_return,
    COUNT(a.asset_id) FILTER (WHERE a.status = 'missing')        AS missing,
    COUNT(a.asset_id) FILTER (WHERE a.status = 'lost')           AS lost
FROM offices o
LEFT JOIN assets a ON a.office_id = o.office_id
GROUP BY o.office_id, o.code, o.name, o.city, o.contact_person, o.contact_phone
ORDER BY o.code;


-- ============================================================================
-- 14. PRZYKŁADOWE DANE TESTOWE
-- Kolejność: offices → laptop_models → users → assets → asset_assignments
-- ============================================================================

-- Biura
INSERT INTO offices (code, name, city, street, postal_code, contact_person, contact_email, contact_phone)
VALUES
    ('WAW', 'Warszawa – Centrala',       'Warszawa', 'ul. Marszałkowska 10/5',    '00-001', 'Marta Zielińska',  'm.zielinska@firma.pl',  '+48 22 100 20 30'),
    ('LDZ', 'Łódź – ul. Piotrkowska',   'Łódź',     'ul. Piotrkowska 200',       '90-368', 'Tomasz Dąbrowski', 't.dabrowski@firma.pl',  '+48 42 100 20 30'),
    ('GDN', 'Gdańsk – Olivia Business', 'Gdańsk',   'al. Grunwaldzka 472A',      '80-309', 'Karolina Szymańska','k.szymanska@firma.pl', '+48 58 100 20 30'),
    ('KRK', 'Kraków – ul. Floriańska',  'Kraków',   'ul. Floriańska 15',         '31-019', 'Andrzej Wójcik',   'a.wojcik@firma.pl',     '+48 12 100 20 30'),
    ('WRO', 'Wrocław – Stare Miasto',   'Wrocław',  'ul. Świdnicka 40',          '50-027', 'Beata Kamińska',   'b.kaminska@firma.pl',   '+48 71 100 20 30'),
    ('POZ', 'Poznań – Malta Office',    'Poznań',   'ul. Maltańska 2',           '61-131', 'Robert Lewicki',   'r.lewicki@firma.pl',    '+48 61 100 20 30');

-- Modele laptopów
INSERT INTO laptop_models (manufacturer, model_name, cpu, ram_gb, storage_gb, storage_type, purchase_price, warranty_start, warranty_end)
VALUES
    ('Dell',   'Latitude 5540',       'Intel Core i5-1345U',    16, 512,  'SSD',  3499.00, '2024-01-01', '2027-01-01'),
    ('Lenovo', 'ThinkPad T14s Gen 4', 'AMD Ryzen 7 PRO 7840U',  32, 1024, 'NVMe', 4899.00, '2024-03-01', '2027-03-01'),
    ('Apple',  'MacBook Pro 14',      'Apple M3 Pro',           18, 512,  'NVMe', 9999.00, '2024-02-01', '2026-02-01');

-- Pracownicy (z przypisaniem do biur)
INSERT INTO users (full_name, email, department, office_id)
VALUES
    ('Jan Kowalski',      'j.kowalski@firma.pl',   'IT',       (SELECT office_id FROM offices WHERE code = 'WAW')),
    ('Anna Nowak',        'a.nowak@firma.pl',       'Marketing',(SELECT office_id FROM offices WHERE code = 'LDZ')),
    ('Piotr Wiśniewski',  'p.wisniewski@firma.pl',  'Sprzedaż', (SELECT office_id FROM offices WHERE code = 'GDN'));

-- Assety (office_id odzwierciedla gdzie fizycznie jest sprzęt)
INSERT INTO assets (model_id, serial_number, mac_address, status, current_user_id, office_id, purchased_at)
VALUES
    (1, 'SN-DELL-001', 'AA:BB:CC:DD:EE:01', 'given', 1, (SELECT office_id FROM offices WHERE code = 'WAW'), '2024-01-15'),
    (2, 'SN-LNVO-001', 'AA:BB:CC:DD:EE:02', 'given', 2, (SELECT office_id FROM offices WHERE code = 'LDZ'), '2024-03-10'),
    (3, 'SN-APPL-001', 'AA:BB:CC:DD:EE:03', 'stock', NULL, (SELECT office_id FROM offices WHERE code = 'WAW'), '2024-02-20');


-- ============================================================================
-- PRZYKŁADOWE ZAPYTANIA
-- ============================================================================

-- Przypisz asset do użytkownika (triggery 2 i 4 uruchamiają się automatycznie)
-- INSERT INTO asset_assignments (asset_id, user_id, assigned_by)
-- VALUES (3, 3, 'admin');
-- Efekt: assets.office_id = biuro Piotra (GDN), status = 'given', audit log uzupełniony

-- Przypisanie z ręcznym nadpisaniem biura (np. delegacja)
-- INSERT INTO asset_assignments (asset_id, user_id, assigned_by, office_id)
-- VALUES (3, 3, 'admin', (SELECT office_id FROM offices WHERE code = 'WAW'));

-- Zarejestruj zwrot (triggery 2, 3, 4 uruchamiają się automatycznie)
-- UPDATE asset_assignments
-- SET returned_at = NOW(), notes = 'Zwrot po projekcie'
-- WHERE asset_id = 3 AND returned_at IS NULL;

-- Stan magazynowy per biuro
-- SELECT * FROM office_inventory;

-- Aktywne przypisania z danymi biura
-- SELECT office_code, office_city, office_contact_person,
--        current_user_name, serial_number, model_name, warranty_status
-- FROM active_assignments
-- ORDER BY office_code;

-- Wszystkie assety na stock w konkretnym biurze
-- SELECT a.serial_number, lm.manufacturer, lm.model_name
-- FROM assets a
-- JOIN laptop_models lm ON a.model_id = lm.id
-- WHERE a.office_id = (SELECT office_id FROM offices WHERE code = 'WAW')
--   AND a.status = 'stock';

-- Historia statusów
-- SELECT asl.*, o.code AS office_code
-- FROM asset_status_log asl
-- JOIN assets a ON a.asset_id = asl.asset_id
-- LEFT JOIN offices o ON a.office_id = o.office_id
-- ORDER BY changed_at DESC;
