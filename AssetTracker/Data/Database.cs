// ============================================================================
// Database.cs — fabryka połączeń z bazą PostgreSQL
//
// Autor: Maciej H. Banasiak
// Projekt: Asset Tracker — PSI 2025/2026
//
// ZADANIE TEJ KLASY:
// 1. Zapamiętać connection string po konfiguracji (raz przy starcie aplikacji)
// 2. Udostępniać nowe połączenia przez metodę GetConnection()
// 3. Testować połączenie (przycisk "Testuj" w oknie logowania)
//
// DLACZEGO KLASA STATYCZNA?
// W całej aplikacji mamy JEDEN adres bazy danych — nie ma sensu tworzyć
// wielu instancji tej klasy. Klasa statyczna = jeden egzemplarz na cały program.
// Wzorzec podobny do Singleton, ale prostszy w użyciu.
//
// CONNECTION POOLING (pula połączeń):
// Biblioteka Npgsql automatycznie zarządza pulą połączeń TCP do bazy.
// Kiedy wywołujemy GetConnection() + conn.Open() — NIE otwieramy nowego
// połączenia sieciowego za każdym razem. Npgsql pobiera gotowe połączenie
// z puli (to jest szybkie). Po wyjściu z bloku "using" połączenie wraca
// do puli i czeka na następne użycie. Dzięki temu aplikacja działa szybko
// nawet przy wielu zapytaniach.
// ============================================================================

using Npgsql;

namespace AssetTracker.Data;

public static class Database
{
    // Przechowuje connection string po konfiguracji.
    // Zaczyna jako pusty string — połączenie niemożliwe zanim użytkownik
    // nie wpisze danych w oknie ConnectionForm.
    private static string _connectionString = string.Empty;

    /// <summary>
    /// Buduje connection string z danych wpisanych przez użytkownika.
    /// Wywoływana jeden raz — przy kliknięciu "Połącz" w ConnectionForm.
    ///
    /// DLACZEGO "Client Encoding=UTF8"?
    /// Windows domyślnie używa kodowania Windows-1252 (lub cp1250 dla polskich).
    /// Bez tego parametru polskie znaki (ą, ę, ó, ś, ź, ż, ć, ń, ł)
    /// zamieniają się na "???" przy odczycie z bazy PostgreSQL.
    /// Jawne ustawienie UTF-8 rozwiązuje ten problem całkowicie.
    /// </summary>
    public static void Configure(string host, int port, string db, string user, string password)
    {
        _connectionString =
            $"Host={host};Port={port};Database={db};" +
            $"Username={user};Password={password};Client Encoding=UTF8;";
    }

    /// <summary>
    /// Zwraca nowy obiekt połączenia z bazą danych (nieotwarte).
    /// Połączenie pochodzi z puli Npgsql — jest gotowe niemal natychmiast.
    ///
    /// WZORZEC UŻYCIA — zawsze w bloku "using":
    ///   using var conn = Database.GetConnection();
    ///   conn.Open();                    // otwórz połączenie
    ///   // ... wykonaj zapytania ...
    ///   // tutaj conn.Dispose() wywołany automatycznie przez "using"
    ///   // i połączenie wraca do puli Npgsql
    ///
    /// DLACZEGO "using"?
    /// Bez "using" połączenie pozostaje otwarte aż do garbage collection.
    /// Przy wielu zapytaniach może to wyczerpać limit połączeń w PostgreSQL
    /// i spowodować błąd "too many connections".
    /// </summary>
    public static NpgsqlConnection GetConnection()
    {
        if (string.IsNullOrEmpty(_connectionString))
            throw new InvalidOperationException(
                "Baza nie jest skonfigurowana. Wywołaj Configure() przed GetConnection().");

        return new NpgsqlConnection(_connectionString);
    }

    /// <summary>
    /// Sprawdza czy dane logowania są poprawne.
    /// Próbuje otworzyć i natychmiast zamknąć połączenie z bazą.
    ///
    /// Używana przez przycisk "Testuj połączenie" w ConnectionForm.
    /// Zwraca true = sukces, false = jakikolwiek błąd
    /// (zły host, złe hasło, baza nie istnieje, serwer niedostępny...).
    ///
    /// Celowo NIE rzucamy wyjątku na zewnątrz — interesuje nas tylko bool.
    /// </summary>
    public static bool TestConnection()
    {
        try
        {
            using var conn = GetConnection();
            conn.Open();   // Rzuci wyjątek jeśli cokolwiek jest nie tak
            return true;
        }
        catch
        {
            return false;  // Łapiemy wszystkie typy wyjątków jednym catch
        }
    }
}
