// ============================================================================
// Program.cs — punkt wejścia aplikacji WinForms
//
// Autor: Maciej H. Banasiak
// Projekt: Asset Tracker — PSI 2025/2026
//
// To jest pierwsza metoda wywołana przez .NET przy uruchomieniu aplikacji.
//
// FLOW URUCHAMIANIA:
// 1. ApplicationConfiguration.Initialize()
//    — ustawia DPI awareness i visual styles (wygląd kontrolek Windows)
//
// 2. Pokaż ConnectionForm
//    — użytkownik wpisuje dane bazy i klika "Połącz"
//    — jeśli kliknie Anuluj (DialogResult.Cancel) — zamykamy aplikację
//
// 3. Pokaż MainForm
//    — główne okno aplikacji z sidebarem i panelami
//    — Application.Run() trzyma aplikację przy życiu aż do zamknięcia okna
//
// DLACZEGO ConnectionForm ZAMIAST appsettings.json?
// Aplikacja desktopowa może działać z różnymi bazami danych
// (lokalną, testową, produkcyjną) — wybór przy starcie jest praktyczniejszy
// niż edytowanie pliku konfiguracyjnego.
// Dane można też zapamiętać przez Environment Variables lub registry.
// ============================================================================

using AssetTracker.Forms;

namespace AssetTracker;

static class Program
{
    // [STAThread] — Single Threaded Apartment
    // WinForms wymaga tego atrybutu na metodzie Main.
    // COM (Component Object Model — używany przez clipboard, drag-and-drop, OLE)
    // musi działać w trybie STA. Bez tego atrybutu clipboard by nie działał.
    [STAThread]
    static void Main()
    {
        // Inicjalizacja WinForms:
        // - EnableVisualStyles() = nowoczesny wygląd przycisków (zamiast flat Windows 2000)
        // - SetCompatibleTextRenderingDefault(false) = używaj GDI+ do renderowania tekstu
        // - SetHighDpiMode(HighDpiMode.SystemAware) = poprawne skalowanie na ekranach 4K
        ApplicationConfiguration.Initialize();

        // Pokaż okno logowania do bazy danych
        // using var = automatyczne wywołanie Dispose() po wyjściu z bloku
        using var connForm = new ConnectionForm();

        // ShowDialog() = modal — blokuje wykonanie do zamknięcia okna
        // DialogResult.OK = użytkownik kliknął "Połącz" i baza odpowiedziała
        // DialogResult.Cancel = użytkownik kliknął "Anuluj" lub zamknął okno
        if (connForm.ShowDialog() != DialogResult.OK)
            return;  // Zakończ aplikację — użytkownik nie chciał się połączyć

        // Uruchom główne okno aplikacji
        // Application.Run() utrzymuje "message loop" — pętlę zdarzeń Windows
        // Aplikacja żyje dopóki MainForm jest otwarty
        Application.Run(new MainForm());
    }
}
