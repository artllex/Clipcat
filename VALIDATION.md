# Weryfikacja 1.0.1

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
