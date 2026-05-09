-- ============================================================================
--  Asset Tracker — Seed data v2 (dane testowe)
--  Uruchom PO asset_tracker_init.sql
--  Fix: TRUNCATE zgrupowane na górze + reset sekwencji + office_id przez subquery
-- ============================================================================

BEGIN;

-- ============================================================================
-- KROK 0: Wyczyść wszystkie tabele w bezpiecznej kolejności + resetuj sekwencje
-- ============================================================================
TRUNCATE asset_documents     RESTART IDENTITY CASCADE;
TRUNCATE repair_history      RESTART IDENTITY CASCADE;
TRUNCATE asset_assignments   RESTART IDENTITY CASCADE;
TRUNCATE asset_status_log    RESTART IDENTITY CASCADE;
TRUNCATE assignment_audit_log RESTART IDENTITY CASCADE;
TRUNCATE assets              RESTART IDENTITY CASCADE;
TRUNCATE users               RESTART IDENTITY CASCADE;
TRUNCATE laptop_models       RESTART IDENTITY CASCADE;
TRUNCATE offices             RESTART IDENTITY CASCADE;


-- ============================================================================
-- KROK 1: BIURA — 8 biur (sekwencja zaczyna od 1 po RESTART IDENTITY)
-- ============================================================================
INSERT INTO offices (code, name, city, country, street, postal_code, contact_person, contact_email, contact_phone) VALUES
('WAW', 'Warszawa – Centrala',          'Warszawa',  'Polska', 'ul. Marszałkowska 10/5',   '00-001', 'Marta Zielińska',    'm.zielinska@firma.pl',   '+48 22 100 20 30'),
('LDZ', 'Łódź – ul. Piotrkowska',       'Łódź',      'Polska', 'ul. Piotrkowska 200',      '90-368', 'Tomasz Dąbrowski',   't.dabrowski@firma.pl',   '+48 42 100 20 30'),
('GDN', 'Gdańsk – Olivia Business',     'Gdańsk',    'Polska', 'al. Grunwaldzka 472A',     '80-309', 'Karolina Szymańska', 'k.szymanska@firma.pl',   '+48 58 100 20 30'),
('KRK', 'Kraków – ul. Floriańska',      'Kraków',    'Polska', 'ul. Floriańska 15',        '31-019', 'Andrzej Wójcik',     'a.wojcik@firma.pl',      '+48 12 100 20 30'),
('WRO', 'Wrocław – Stare Miasto',       'Wrocław',   'Polska', 'ul. Świdnicka 40',         '50-027', 'Beata Kamińska',     'b.kaminska@firma.pl',    '+48 71 100 20 30'),
('POZ', 'Poznań – Malta Office Park',   'Poznań',    'Polska', 'ul. Maltańska 2',          '61-131', 'Robert Lewicki',     'r.lewicki@firma.pl',     '+48 61 100 20 30'),
('KAT', 'Katowice – Silesia City',      'Katowice',  'Polska', 'ul. Chorzowska 107',       '40-101', 'Sylwia Kowalczyk',   's.kowalczyk@firma.pl',   '+48 32 100 20 30'),
('BYD', 'Bydgoszcz – Fordon',           'Bydgoszcz', 'Polska', 'ul. Fordońska 246',        '85-766', 'Marek Jankowski',    'm.jankowski@firma.pl',   '+48 52 100 20 30');


-- ============================================================================
-- KROK 2: MODELE LAPTOPÓW — 20 modeli
-- ============================================================================
INSERT INTO laptop_models (manufacturer, model_name, cpu, ram_gb, storage_gb, storage_type, purchase_price, warranty_start, warranty_end, notes) VALUES
('Dell',       'Latitude 5540',          'Intel Core i5-1345U',      16,  512,  'SSD',   3499.00, '2024-01-01', '2027-01-01', 'Standardowy model biurowy'),
('Dell',       'Latitude 7440',          'Intel Core i7-1365U',      32,  512,  'NVMe',  5299.00, '2024-01-01', '2027-01-01', 'Model premium dla managerów'),
('Dell',       'Precision 5680',         'Intel Core i9-13900H',     64,  2048, 'NVMe', 12999.00, '2023-06-01', '2026-06-01', 'Stacja robocza mobilna'),
('Lenovo',     'ThinkPad T14s Gen 4',    'AMD Ryzen 7 PRO 7840U',    32,  1024, 'NVMe',  4899.00, '2024-03-01', '2027-03-01', 'Seria biznesowa ThinkPad'),
('Lenovo',     'ThinkPad X1 Carbon G11', 'Intel Core i7-1365U',      32,  1024, 'NVMe',  7499.00, '2024-02-01', '2027-02-01', 'Ultrabook dla kadry zarządzającej'),
('Lenovo',     'ThinkPad E14 Gen 5',     'AMD Ryzen 5 7530U',        16,  512,  'SSD',   2999.00, '2024-04-01', '2027-04-01', 'Ekonomiczny model biurowy'),
('Lenovo',     'IdeaPad 5 Pro',          'AMD Ryzen 7 7735H',        16,  512,  'NVMe',  3299.00, '2023-09-01', '2025-09-01', NULL),
('HP',         'EliteBook 840 G10',      'Intel Core i5-1345U',      16,  512,  'SSD',   4199.00, '2024-01-15', '2027-01-15', 'Seria EliteBook – klasa biznesowa'),
('HP',         'EliteBook 865 G10',      'AMD Ryzen 7 PRO 7840U',    32,  1024, 'NVMe',  5799.00, '2024-01-15', '2027-01-15', NULL),
('HP',         'ZBook Studio G10',       'Intel Core i9-13900H',     64,  2048, 'NVMe', 14499.00, '2023-11-01', '2026-11-01', 'Mobilna stacja robocza HP'),
('HP',         'ProBook 455 G10',        'AMD Ryzen 5 7530U',        16,  512,  'SSD',   2799.00, '2023-08-01', '2025-08-01', NULL),
('Apple',      'MacBook Pro 14 M3',      'Apple M3 Pro',             18,  512,  'NVMe',  9999.00, '2024-02-01', '2026-02-01', 'Dla dev/design teamów'),
('Apple',      'MacBook Pro 16 M3 Max',  'Apple M3 Max',             48,  1024, 'NVMe', 18999.00, '2024-02-01', '2026-02-01', 'Topowa konfiguracja Apple'),
('Apple',      'MacBook Air 15 M3',      'Apple M3',                 16,  512,  'NVMe',  7499.00, '2024-03-01', '2026-03-01', NULL),
('Asus',       'ExpertBook B9 OLED',     'Intel Core i7-1365U',      32,  1024, 'NVMe',  6499.00, '2023-10-01', '2026-10-01', NULL),
('Asus',       'ProArt Studiobook 16',   'Intel Core i9-13980HX',    64,  2048, 'NVMe', 13999.00, '2023-07-01', '2026-07-01', 'Stacja robocza dla grafików'),
('Microsoft',  'Surface Laptop 5',       'Intel Core i7-1265U',      32,  512,  'NVMe',  6999.00, '2023-12-01', '2025-12-01', NULL),
('Microsoft',  'Surface Pro 9',          'Intel Core i5-1245U',      16,  256,  'SSD',   5999.00, '2023-10-01', '2025-10-01', 'Tablet/laptop 2w1'),
('Acer',       'TravelMate P6 14',       'Intel Core i7-1355U',      16,  512,  'SSD',   3799.00, '2024-05-01', '2027-05-01', NULL),
('Acer',       'ConceptD 7 Pro',         'Intel Core i9-13900H',     64,  2048, 'NVMe', 15999.00, '2023-05-01', '2025-05-01', 'Stacja robocza – projekt specjalny');


-- ============================================================================
-- KROK 3: UŻYTKOWNICY — 150 osób
-- office_id pobierane przez subquery po code — odporne na reset sekwencji
-- ============================================================================
INSERT INTO users (full_name, email, department, project_code, office_id, active) VALUES
-- WAW — 30 osób
('Adam Kowalski',        'a.kowalski@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Marta Nowak',          'm.nowak@firma.pl',            'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Piotr Wiśniewski',     'p.wisniewski@firma.pl',       'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WAW'), true),
('Katarzyna Wójcik',     'k.wojcik@firma.pl',           'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='WAW'), true),
('Tomasz Kowalczyk',     't.kowalczyk@firma.pl',        'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='WAW'), true),
('Agnieszka Kamińska',   'a.kaminska@firma.pl',         'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Marcin Lewandowski',   'm.lewandowski@firma.pl',      'Prawny', 'PRJ-LEG-2024',        (SELECT office_id FROM offices WHERE code='WAW'), true),
('Joanna Zielińska',     'j.zielinska@firma.pl',        'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WAW'), true),
('Łukasz Szymański',     'l.szymanski@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Natalia Woźniak',      'n.wozniak@firma.pl',          'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='WAW'), true),
('Krzysztof Dąbrowski',  'k.dabrowski@firma.pl',        'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='WAW'), true),
('Ewelina Kozłowska',    'e.kozlowska@firma.pl',        'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Rafał Jankowski',      'r.jankowski@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Monika Mazur',         'mo.mazur@firma.pl',           'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='WAW'), true),
('Bartosz Krawczyk',     'b.krawczyk@firma.pl',         'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WAW'), true),
('Sylwia Piotrowska',    's.piotrowska@firma.pl',       'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='WAW'), true),
('Damian Grabowski',     'd.grabowski@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Izabela Nowakowska',   'i.nowakowska@firma.pl',       'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Sebastian Pawlak',     'se.pawlak@firma.pl',          'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WAW'), true),
('Paulina Michalska',    'pa.michalska@firma.pl',       'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='WAW'), true),
('Grzegorz Adamczyk',    'g.adamczyk@firma.pl',         'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Dominika Dudek',       'do.dudek@firma.pl',           'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='WAW'), true),
('Paweł Zając',          'pa.zajac@firma.pl',           'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WAW'), true),
('Aleksandra Wieczorek', 'al.wieczorek@firma.pl',       'Prawny', 'PRJ-LEG-2024',        (SELECT office_id FROM offices WHERE code='WAW'), true),
('Mateusz Jabłoński',    'ma.jablonski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Karolina Wróbel',      'ka.wrobel@firma.pl',          'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='WAW'), true),
('Artur Stępień',        'ar.stepien@firma.pl',         'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WAW'), false),
('Justyna Górska',       'ju.gorska@firma.pl',          'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='WAW'), false),
('Michał Szewczyk',      'mi.szewczyk@firma.pl',        'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WAW'), false),
('Beata Krupa',          'be.krupa@firma.pl',           'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='WAW'), true),
-- LDZ — 20 osób
('Jakub Baran',          'ja.baran@firma.pl',           'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Aleksandra Sikora',    'al.sikora@firma.pl',          'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Robert Kubiak',        'ro.kubiak@firma.pl',          'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Magdalena Walczak',    'ma.walczak@firma.pl',         'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Kamil Rutkowski',      'ka.rutkowski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Patrycja Olejnik',     'pa.olejnik@firma.pl',         'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Wojciech Jaworski',    'wo.jaworski@firma.pl',        'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Edyta Mazurek',        'ed.mazurek@firma.pl',         'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Dariusz Kwiatkowski',  'da.kwiatkowski@firma.pl',     'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Natalia Zakrzewska',   'na.zakrzewska@firma.pl',      'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Przemysław Kuc',       'pr.kuc@firma.pl',             'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Weronika Tomaszewska', 'we.tomaszewska@firma.pl',     'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Łukasz Pietrzak',      'lu.pietrzak@firma.pl',        'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Anna Borkowska',       'an.borkowska@firma.pl',       'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Tomasz Wysocki',       'to.wysocki@firma.pl',         'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Klaudia Maciejewska',  'kl.maciejewska@firma.pl',     'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Szymon Kowalski',      'sz.kowalski@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='LDZ'), false),
('Dominika Lis',         'dom.lis@firma.pl',            'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='LDZ'), false),
('Norbert Woźniak',      'no.wozniak@firma.pl',         'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='LDZ'), true),
('Ewa Nowacka',          'ew.nowacka@firma.pl',         'Prawny', 'PRJ-LEG-2024',        (SELECT office_id FROM offices WHERE code='LDZ'), true),
-- GDN — 20 osób
('Maciej Filipiak',      'mac.filipiak@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
('Justyna Kowalska',     'ju.kowalska@firma.pl',        'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
('Krzysztof Mróz',       'kr.mroz@firma.pl',            'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='GDN'), true),
('Agnieszka Pawlik',     'ag.pawlik@firma.pl',          'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='GDN'), true),
('Bartłomiej Czajka',    'ba.czajka@firma.pl',          'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
('Monika Bąk',           'mo.bak@firma.pl',             'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='GDN'), true),
('Radosław Konieczny',   'ra.konieczny@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
('Sylwia Laskowska',     'sy.laskowska@firma.pl',       'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='GDN'), true),
('Marcin Sobczak',       'mar.sobczak@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
('Katarzyna Czerwińska', 'kat.czerwinska@firma.pl',     'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='GDN'), true),
('Patryk Woźniakowski',  'pat.wozniakowski@firma.pl',   'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='GDN'), true),
('Ewelina Szczepańska',  'ew.szczepanska@firma.pl',     'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
('Mateusz Zaborski',     'mat.zaborski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
('Jolanta Michalak',     'jo.michalak@firma.pl',        'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='GDN'), true),
('Hubert Urbaniak',      'hu.urbaniak@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
('Renata Bogdanowska',   're.bogdanowska@firma.pl',     'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='GDN'), false),
('Grzegorz Szymczak',    'gr.szymczak@firma.pl',        'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='GDN'), true),
('Dorota Marciniak',     'do.marciniak@firma.pl',       'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='GDN'), true),
('Tomasz Kłos',          'to.klos@firma.pl',            'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='GDN'), false),
('Iwona Pietrzykowska',  'iw.pietrzykowska@firma.pl',   'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='GDN'), true),
-- KRK — 20 osób
('Jakub Gajewski',       'jak.gajewski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KRK'), true),
('Anita Kaczmarek',      'an.kaczmarek@firma.pl',       'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='KRK'), true),
('Dawid Leszczyński',    'da.leszczynski@firma.pl',     'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='KRK'), true),
('Monika Zawadzka',      'mo.zawadzka@firma.pl',        'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='KRK'), true),
('Arkadiusz Piątek',     'ar.piatek@firma.pl',          'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KRK'), true),
('Patrycja Orzechowska', 'pa.orzechowska@firma.pl',     'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='KRK'), true),
('Łukasz Madej',         'lu.madej@firma.pl',           'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KRK'), true),
('Magdalena Kędzierska', 'mag.kedzierska@firma.pl',     'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='KRK'), true),
('Marek Cieślak',        'mar.cieslak@firma.pl',        'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='KRK'), true),
('Joanna Krawczewska',   'jo.krawczewska@firma.pl',     'Prawny', 'PRJ-LEG-2024',        (SELECT office_id FROM offices WHERE code='KRK'), true),
('Sebastian Klimek',     'seb.klimek@firma.pl',         'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KRK'), true),
('Agata Wierzbicka',     'ag.wierzbicka@firma.pl',      'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='KRK'), true),
('Filip Borkowski',      'fi.borkowski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KRK'), true),
('Natalia Adamska',      'nat.adamska@firma.pl',        'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='KRK'), false),
('Krystian Mikulski',    'kr.mikulski@firma.pl',        'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='KRK'), true),
('Żaneta Walczyk',       'za.walczyk@firma.pl',         'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='KRK'), true),
('Przemek Olszewski',    'prz.olszewski@firma.pl',      'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KRK'), false),
('Karolina Stephan',     'kar.stephan@firma.pl',        'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='KRK'), true),
('Tadeusz Nowak',        'ta.nowak@firma.pl',           'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='KRK'), true),
('Bożena Kowalczyk',     'bo.kowalczyk@firma.pl',       'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='KRK'), true),
-- WRO — 20 osób
('Michał Ostrowski',     'mi.ostrowski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Karolina Wiśniewska',  'kar.wisniewska@firma.pl',     'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='WRO'), true),
('Bartosz Jasiński',     'bar.jasinski@firma.pl',       'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WRO'), true),
('Anna Maj',             'an.maj@firma.pl',             'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Piotr Wolański',       'pi.wolanski@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Zofia Głowacka',       'zo.glowacka@firma.pl',        'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='WRO'), true),
('Kamil Wierzbicki',     'kam.wierzbicki@firma.pl',     'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Klaudia Bednarz',      'kla.bednarz@firma.pl',        'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='WRO'), true),
('Tomasz Pędzich',       'to.pedzich@firma.pl',         'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WRO'), true),
('Izabella Skowron',     'iz.skowron@firma.pl',         'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Piotr Stasiak',        'pi.stasiak@firma.pl',         'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Marta Grzesiak',       'mar.grzesiak@firma.pl',       'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='WRO'), false),
('Rafał Kucharski',      'raf.kucharski@firma.pl',      'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Wioleta Chmielak',     'wi.chmielak@firma.pl',        'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='WRO'), true),
('Grzegorz Sawicki',     'gr.sawicki@firma.pl',         'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='WRO'), true),
('Hanna Kozak',          'ha.kozak@firma.pl',           'Prawny', 'PRJ-LEG-2024',        (SELECT office_id FROM offices WHERE code='WRO'), true),
('Łukasz Kępa',          'lu.kepa@firma.pl',            'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WRO'), false),
('Urszula Marek',        'ur.marek@firma.pl',           'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Wojciech Kapusta',     'wo.kapusta@firma.pl',         'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='WRO'), true),
('Celina Dębowska',      'ce.debowska@firma.pl',        'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='WRO'), true),
-- POZ — 15 osób
('Jacek Nowicki',        'jac.nowicki@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='POZ'), true),
('Marta Przybyszewska',  'mar.przybyszewska@firma.pl',  'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='POZ'), true),
('Tomasz Zieliński',     'to.zielinski@firma.pl',       'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='POZ'), true),
('Kinga Wojciechowska',  'ki.wojciechowska@firma.pl',   'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='POZ'), true),
('Dariusz Szymański',    'da.szymanski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='POZ'), true),
('Renata Kasprzak',      're.kasprzak@firma.pl',        'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='POZ'), true),
('Krzysztof Kowalski',   'krz.kowalski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='POZ'), true),
('Aneta Wiśniewska',     'ane.wisniewska@firma.pl',     'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='POZ'), true),
('Piotr Ogrodnik',       'pi.ogrodnik@firma.pl',        'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='POZ'), true),
('Paulina Skrzypek',     'pau.skrzypek@firma.pl',       'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='POZ'), false),
('Marek Filipowski',     'mar.filipowski@firma.pl',     'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='POZ'), true),
('Elżbieta Kula',        'el.kula@firma.pl',            'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='POZ'), true),
('Dawid Szczepański',    'daw.szczepanski@firma.pl',    'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='POZ'), true),
('Zofia Janik',          'zo.janik@firma.pl',           'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='POZ'), true),
('Leszek Bielak',        'le.bielak@firma.pl',          'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='POZ'), true),
-- KAT — 13 osób
('Mirosław Kowalski',    'mir.kowalski@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KAT'), true),
('Natalia Kuchta',       'nat.kuchta@firma.pl',         'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='KAT'), true),
('Zbigniew Malinowski',  'zb.malinowski@firma.pl',      'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='KAT'), true),
('Agnieszka Czerny',     'ag.czerny@firma.pl',          'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='KAT'), true),
('Paweł Dziedzic',       'paw.dziedzic@firma.pl',       'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KAT'), true),
('Wanda Socha',          'wa.socha@firma.pl',           'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='KAT'), true),
('Krzysztof Piasecki',   'krz.piasecki@firma.pl',       'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='KAT'), true),
('Monika Wachowiak',     'mo.wachowiak@firma.pl',       'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='KAT'), true),
('Artur Klimczak',       'ar.klimczak@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KAT'), true),
('Jolanta Kubiszewska',  'jo.kubiszewska@firma.pl',     'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='KAT'), true),
('Marek Czarnecki',      'mar.czarnecki@firma.pl',      'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='KAT'), false),
('Sylwia Górczak',       'sy.gorczak@firma.pl',         'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='KAT'), true),
('Bartosz Murawski',     'bar.murawski@firma.pl',       'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='KAT'), true),
-- BYD — 12 osób
('Patryk Wiśniewski',    'pat.wisniewski@firma.pl',     'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='BYD'), true),
('Justyna Szymańska',    'just.szymanska@firma.pl',     'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='BYD'), true),
('Krzysztof Lewandowski','krz.lewandowski@firma.pl',    'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='BYD'), true),
('Hanna Kowalczyk',      'han.kowalczyk@firma.pl',      'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='BYD'), true),
('Marek Grzelak',        'mar.grzelak@firma.pl',        'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='BYD'), true),
('Iwona Maj',            'iw.maj@firma.pl',             'Finanse', 'PRJ-FIN-2024',       (SELECT office_id FROM offices WHERE code='BYD'), true),
('Dariusz Olczak',       'da.olczak@firma.pl',          'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='BYD'), true),
('Magdalena Piekarz',    'mag.piekarz@firma.pl',        'Marketing', 'PRJ-MKT-2024',     (SELECT office_id FROM offices WHERE code='BYD'), true),
('Tomasz Grot',          'to.grot@firma.pl',            'Sprzedaż', 'PRJ-SALES-2024',      (SELECT office_id FROM offices WHERE code='BYD'), true),
('Elżbieta Maciejak',    'el.maciejak@firma.pl',        'HR', 'PRJ-HR-2024',            (SELECT office_id FROM offices WHERE code='BYD'), false),
('Rafał Ziółkowski',     'raf.ziolkowski@firma.pl',     'IT', 'PRJ-IT-2024',            (SELECT office_id FROM offices WHERE code='BYD'), true),
('Aneta Krawczyk',       'ane.krawczyk@firma.pl',       'Administracja', 'PRJ-ADM-2024', (SELECT office_id FROM offices WHERE code='BYD'), true);


-- ============================================================================
-- KROK 4: ASSETS — 500 urządzeń
-- office_id przez subquery po kodzie biura — odporne na reset sekwencji
-- ============================================================================
CREATE OR REPLACE FUNCTION seed_asset_status(n INT) RETURNS asset_status AS $$
BEGIN
    CASE
        WHEN n % 20 IN (0,1,2,3,4)              THEN RETURN 'stock';
        WHEN n % 20 IN (5,6,7,8,9,10,11,12,13,14,15,16) THEN RETURN 'given';
        WHEN n % 20 = 17                         THEN RETURN 'missing';
        WHEN n % 20 = 18                         THEN RETURN 'pending_return';
        ELSE                                     RETURN 'lost';
    END CASE;
END;
$$ LANGUAGE plpgsql;

-- Mapowanie indeks biura (1-8) → kod biura, żeby generate_series działał z subquery
CREATE TEMP TABLE office_map AS
SELECT
    ROW_NUMBER() OVER (ORDER BY office_id) AS rn,
    office_id,
    code
FROM offices;

INSERT INTO assets (model_id, serial_number, mac_address, status, current_user_id, office_id, purchased_at, notes)
SELECT
    (((i - 1) % 20) + 1) AS model_id,
    'SN-' || LPAD(i::TEXT, 5, '0') AS serial_number,
    -- MAC: deterministyczny format XX:XX:XX:XX:XX:XX
    LPAD(TO_HEX((i / 65536) % 256), 2, '0') || ':' ||
    LPAD(TO_HEX((i / 256)   % 256), 2, '0') || ':' ||
    LPAD(TO_HEX(i            % 256), 2, '0') || ':' ||
    LPAD(TO_HEX((i * 3 + 7)  % 256), 2, '0') || ':' ||
    LPAD(TO_HEX((i * 7 + 13) % 256), 2, '0') || ':' ||
    LPAD(TO_HEX((i * 11 + 17)% 256), 2, '0') AS mac_address,
    seed_asset_status(i) AS status,
    -- current_user_id tylko dla given/pending_return
    CASE
        WHEN seed_asset_status(i) IN ('given', 'pending_return') THEN (
            SELECT u.user_id FROM users u
            WHERE u.office_id = (SELECT office_id FROM office_map WHERE rn = ((i - 1) % 8) + 1)
              AND u.active = true
            ORDER BY u.user_id
            LIMIT 1 OFFSET (i % 8)
        )
        ELSE NULL
    END AS current_user_id,
    -- office_id przez tabelę pomocniczą
    (SELECT office_id FROM office_map WHERE rn = ((i - 1) % 8) + 1) AS office_id,
    CURRENT_DATE - (((i * 7 + 30) % 1000) || ' days')::INTERVAL AS purchased_at,
    CASE WHEN i % 5 = 0 THEN 'Zakup w ramach projektu Q' || ((i % 4) + 1) ELSE NULL END AS notes
FROM generate_series(1, 500) AS i;

DROP TABLE office_map;
DROP FUNCTION seed_asset_status;


-- ============================================================================
-- KROK 5: ASSET_ASSIGNMENTS — historia + aktywne przypisania
-- Trigger T8 (limit 2 assetów/user) tymczasowo wyłączony podczas seeda
-- bo dane historyczne celowo zawierają >2 przypisania per user (zakończone)
-- ============================================================================
ALTER TABLE asset_assignments DISABLE TRIGGER trg_validate_asset_limit;

-- Historia (zakończone) — co 3. asset, 1 poprzedni użytkownik
INSERT INTO asset_assignments (asset_id, user_id, office_id, assigned_at, returned_at, assigned_by, notes)
SELECT
    a.asset_id,
    (SELECT u.user_id FROM users u
     WHERE u.office_id = a.office_id
     ORDER BY u.user_id
     LIMIT 1 OFFSET ((a.asset_id * 3 + 5) % 8)),
    a.office_id,
    a.purchased_at + ((a.asset_id % 60)             || ' days')::INTERVAL,
    a.purchased_at + ((a.asset_id % 60) + (180 + (a.asset_id % 360)) || ' days')::INTERVAL,
    'admin',
    CASE WHEN a.asset_id % 7 = 0 THEN 'Pierwsze przypisanie po zakupie' ELSE NULL END
FROM assets a
WHERE a.asset_id % 3 != 0;

-- Drugie przypisanie historyczne (co 5. asset)
INSERT INTO asset_assignments (asset_id, user_id, office_id, assigned_at, returned_at, assigned_by, notes)
SELECT
    a.asset_id,
    (SELECT u.user_id FROM users u
     WHERE u.office_id = a.office_id
       AND u.active = true
     ORDER BY u.user_id
     LIMIT 1 OFFSET ((a.asset_id * 5 + 9) % 8)),
    a.office_id,
    a.purchased_at + ((a.asset_id % 60) + (200 + (a.asset_id % 360)) || ' days')::INTERVAL,
    a.purchased_at + ((a.asset_id % 60) + (400 + (a.asset_id % 180)) || ' days')::INTERVAL,
    'admin',
    'Drugie przypisanie historyczne'
FROM assets a
WHERE a.asset_id % 5 = 0;

-- Aktualne (otwarte) przypisania — dla given i pending_return
INSERT INTO asset_assignments (asset_id, user_id, office_id, assigned_at, returned_at, assigned_by, notes)
SELECT
    a.asset_id,
    a.current_user_id,
    a.office_id,
    CURRENT_DATE - ((a.asset_id % 180) + 1 || ' days')::INTERVAL,
    NULL,
    'admin',
    CASE WHEN a.asset_id % 11 = 0 THEN 'Przypisanie na czas projektu' ELSE NULL END
FROM assets a
WHERE a.status IN ('given', 'pending_return')
  AND a.current_user_id IS NOT NULL;


-- Przywróć trigger po załadowaniu danych historycznych
ALTER TABLE asset_assignments ENABLE TRIGGER trg_validate_asset_limit;

-- ============================================================================
-- KROK 6: REPAIR_HISTORY — ~300 napraw
-- ============================================================================

-- Naprawy zakończone
INSERT INTO repair_history (asset_id, repair_date, vendor, description, cost, status, notes)
SELECT
    a.asset_id,
    a.purchased_at + ((a.asset_id % 200 + 90) || ' days')::INTERVAL,
    CASE (a.asset_id % 6)
        WHEN 0 THEN 'Dell Service Center'
        WHEN 1 THEN 'Lenovo Authorized Service'
        WHEN 2 THEN 'Apple Premium Reseller'
        WHEN 3 THEN 'HP Service Partner'
        WHEN 4 THEN 'Serwis Lokalny Sp. z o.o.'
        ELSE        'TechFix Warsaw'
    END,
    CASE (a.asset_id % 8)
        WHEN 0 THEN 'Wymiana baterii — zużycie > 80%'
        WHEN 1 THEN 'Naprawa klawiatury — uszkodzone klawisze'
        WHEN 2 THEN 'Wymiana matrycy — pęknięcie po upadku'
        WHEN 3 THEN 'Czyszczenie układu chłodzenia'
        WHEN 4 THEN 'Wymiana dysku SSD'
        WHEN 5 THEN 'Naprawa gniazda ładowania'
        WHEN 6 THEN 'Reinstalacja systemu operacyjnego'
        ELSE        'Diagnostyka i przegląd techniczny'
    END,
    CASE (a.asset_id % 8)
        WHEN 0 THEN 350.00 WHEN 1 THEN 220.00 WHEN 2 THEN 890.00 WHEN 3 THEN 120.00
        WHEN 4 THEN 480.00 WHEN 5 THEN 180.00 WHEN 6 THEN 0.00   ELSE        150.00
    END,
    'completed'::repair_status,
    CASE WHEN a.asset_id % 9 = 0 THEN 'Naprawa gwarancyjna' ELSE NULL END
FROM assets a
WHERE a.asset_id % 4 IN (0, 1);

-- Druga naprawa (starsze assety)
INSERT INTO repair_history (asset_id, repair_date, vendor, description, cost, status, notes)
SELECT
    a.asset_id,
    a.purchased_at + ((a.asset_id % 200 + 350) || ' days')::INTERVAL,
    CASE (a.asset_id % 4)
        WHEN 0 THEN 'Dell Service Center' WHEN 1 THEN 'Apple Premium Reseller'
        WHEN 2 THEN 'Serwis Lokalny Sp. z o.o.' ELSE 'TechFix Warsaw'
    END,
    CASE (a.asset_id % 5)
        WHEN 0 THEN 'Wymiana pamięci RAM'  WHEN 1 THEN 'Wymiana wentylatorów'
        WHEN 2 THEN 'Naprawa portu USB-C'  WHEN 3 THEN 'Wymiana gładzika'
        ELSE        'Ogólny przegląd i serwis'
    END,
    CASE (a.asset_id % 5)
        WHEN 0 THEN 600.00 WHEN 1 THEN 280.00 WHEN 2 THEN 320.00
        WHEN 3 THEN 410.00 ELSE 200.00
    END,
    'completed'::repair_status, NULL
FROM assets a
WHERE a.asset_id % 8 = 0
  AND a.purchased_at < CURRENT_DATE - INTERVAL '18 months';

-- Naprawy w toku (missing / pending_return)
INSERT INTO repair_history (asset_id, repair_date, vendor, description, cost, status, notes)
SELECT
    a.asset_id,
    CURRENT_DATE - ((a.asset_id % 30) || ' days')::INTERVAL,
    CASE (a.asset_id % 3)
        WHEN 0 THEN 'Dell Service Center'
        WHEN 1 THEN 'Serwis Lokalny Sp. z o.o.'
        ELSE        'TechFix Warsaw'
    END,
    CASE (a.asset_id % 3)
        WHEN 0 THEN 'Diagnoza po zalaniu — ocena szkód'
        WHEN 1 THEN 'Wymiana płyty głównej'
        ELSE        'Naprawa po upadku — ocena uszkodzeń'
    END,
    NULL, 'in_progress'::repair_status, 'Oczekiwanie na wycenę'
FROM assets a
WHERE a.status IN ('missing', 'pending_return')
  AND a.asset_id % 2 = 0;


-- ============================================================================
-- KROK 7: ASSET_DOCUMENTS — ~540 dokumentów
-- ============================================================================

-- Faktura per model
INSERT INTO asset_documents (model_id, doc_type, file_name, file_url, uploaded_at)
SELECT DISTINCT
    a.model_id, 'invoice'::doc_type,
    'faktura_model_' || a.model_id || '.pdf',
    'https://storage.firma.pl/dokumenty/faktury/faktura_model_' || a.model_id || '.pdf',
    NOW() - ((a.model_id * 30) || ' days')::INTERVAL
FROM assets a;

-- Zdjęcia przy zakupie (co 2. asset)
INSERT INTO asset_documents (asset_id, doc_type, file_name, file_url, uploaded_at)
SELECT
    a.asset_id, 'photo'::doc_type,
    'zdjecie_' || a.serial_number || '_01.jpg',
    'https://storage.firma.pl/dokumenty/zdjecia/' || a.serial_number || '_01.jpg',
    a.purchased_at + INTERVAL '1 day'
FROM assets a WHERE a.asset_id % 2 = 0;

-- Gwarancje (co 3. asset)
INSERT INTO asset_documents (asset_id, doc_type, file_name, file_url, uploaded_at)
SELECT
    a.asset_id, 'warranty'::doc_type,
    'gwarancja_' || a.serial_number || '.pdf',
    'https://storage.firma.pl/dokumenty/gwarancje/gwarancja_' || a.serial_number || '.pdf',
    a.purchased_at + INTERVAL '2 days'
FROM assets a WHERE a.asset_id % 3 = 0;

-- Instrukcje per model
INSERT INTO asset_documents (model_id, doc_type, file_name, file_url, uploaded_at)
SELECT
    id, 'manual'::doc_type,
    LOWER(REPLACE(manufacturer,' ','_')) || '_' || LOWER(REPLACE(model_name,' ','_')) || '_manual.pdf',
    'https://storage.firma.pl/dokumenty/instrukcje/' || id || '_manual.pdf',
    NOW() - ((id * 15) || ' days')::INTERVAL
FROM laptop_models;

-- Zdjęcia po naprawach
INSERT INTO asset_documents (asset_id, doc_type, file_name, file_url, uploaded_at)
SELECT DISTINCT
    r.asset_id, 'photo'::doc_type,
    'zdjecie_po_naprawie_' || r.asset_id || '_' || r.repair_id || '.jpg',
    'https://storage.firma.pl/dokumenty/zdjecia/po_naprawie_' || r.asset_id || '.jpg',
    r.repair_date + INTERVAL '1 day'
FROM repair_history r
WHERE r.status = 'completed' AND r.asset_id % 3 = 0;


-- ============================================================================
-- WERYFIKACJA
-- ============================================================================
DO $$
DECLARE
    r        RECORD;
    tbl      TEXT;
    cnt      BIGINT;
BEGIN
    RAISE NOTICE '============================================';
    RAISE NOTICE ' Asset Tracker - podsumowanie seed';
    RAISE NOTICE '============================================';
    FOREACH tbl IN ARRAY ARRAY[
        'offices','laptop_models','users','assets',
        'asset_assignments','repair_history',
        'asset_documents','asset_status_log','assignment_audit_log'
    ] LOOP
        EXECUTE format('SELECT COUNT(*) FROM %I', tbl) INTO cnt;
        RAISE NOTICE '  % : % rekordów', tbl, cnt;
    END LOOP;
    RAISE NOTICE '============================================';
END $$;

COMMIT;
