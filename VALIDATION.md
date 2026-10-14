# Weryfikacja

## 1.0.3

- Paint: test zainstalowanego odbiornika i rzeczywistego osobnego okna Painta. Zapisany przez Paint plik testowy zawiera piksele przesłanego obrazu.
- Eksplorator: rzeczywisty zapis oryginalnego PNG w otwartym folderze oraz wybór folderów A/B przy przełączaniu między kartami tego samego okna Windows 11.
- Testy jednostkowe obejmują odrzucanie wirtualnych i względnych lokalizacji, zachowanie oryginalnych bajtów oraz rozszerzeń JPG/PNG/GIF/BMP/WebP, unikalne nazwy i brak tworzenia niedostępnych katalogów.
- Wspólne warunki wklejania nadal obejmują aktywne okno, proces, przytrzymane klawisze oraz pomijanie Ctrl+V dla Eksploratora.
- Zachowano tożsamość parowania i pozostałe ustawienia. Włączono dwa nowe przełączniki Painta i Eksploratora.

Testy używają szyfrowanego przesyłania obrazu do działającego odbiornika. Ostateczny scenariusz zdjęcia z fizycznego telefonu oraz pełny restart Windows pozostają do potwierdzenia w użyciu.

## 1.0.2

- Testy rozpoznawania procesu ChatGPT i pomijania przeglądarek oraz innych aplikacji: zaliczone.
- Testy pomijania wklejenia po zmianie okna, zmianie procesu, przytrzymaniu klawiszy i zmianie aktywnego okna tuż przed wstrzyknięciem: zaliczone.
- Sekwencja klawiatury: wyłącznie Ctrl+V, z właściwymi zdarzeniami wciśnięcia i zwolnienia; brak Enter.
- Test zainstalowanego odbiornika: szyfrowany PNG trafia do schowka; własne okno procesu innego niż ChatGPT otrzymuje 0 skrótów wklejania.
- Test zainstalowanego odbiornika z własnym oknem testowym procesu ChatGPT.exe: dokładnie 1 Ctrl+V oraz 0 Enter.
- Poprzednia zawartość schowka jest przywracana po testach. Nie wysyłano testowej wiadomości w prawdziwej aplikacji ChatGPT.
- Pozostałe ustawienia i plik tożsamości parowania zachowano bez zmian; włączono AutoPasteIntoActiveChatGpt.

Natywny test klawiatury używa symulatora okna. Załączenie rzeczywistego zdjęcia z telefonu w prawdziwej aplikacji ChatGPT wymaga osobnego potwierdzenia użytkownika. Nie wykonywano pełnego restartu Windows.

## 1.0.1

- Kompilacja .NET 8, samodzielny Windows x64: zakończona powodzeniem.
- Instalator Inno Setup: zakończony powodzeniem; test aktualizacji istniejącej instalacji, kod wyjścia 0.
- Ustawienia i plik tożsamości parowania po aktualizacji: identyczne sumy SHA-256.
- Autostart: wpis HKCU Run wskazuje zainstalowany plik Clipcat.exe; preferencja aplikacji włączona.
- Praca w tle: brak głównego okna po uruchomieniu i odebraniu zdjęcia testowego.
- Schowek: testowy PNG przesłany z użyciem istniejącej tożsamości parowania; zgodność pikseli w schowku Windows. Przywrócono poprzedni schowek.
- Wybór sieci: 24 kolejności kart oraz przypadki bez sieci, z samym VPN i z Wi-Fi pojawiającym się obok karty host-only.
- Ikona: wszystkie 6 oryginalnych rozmiarów (16, 32, 48, 64, 128, 256 px) identyczne w plikach aplikacji, instalatora i deinstalatora.
- Oryginalne pliki ikon aplikacji i zasobnika: bez zmian względem kodu upstream.

Test odbiornika nie zastępuje testu fizycznym telefonem ani pełnego restartu Windows. Transfer z telefonu był wcześniej potwierdzony przez użytkownika dla poprawki sieciowej; pełnego restartu Windows podczas przygotowania wydania nie wykonywano.

Nie dołączono do repozytorium danych użytkownika, kluczy parowania, plików schowka ani lokalnego środowiska budowania.
