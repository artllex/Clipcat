# Clipcat — wersja zmodyfikowana

Prywatna wersja Windows programu [Clipcat](https://github.com/clipcat-app/clipcat-windows), utrzymywana przez Artllex. To zmodyfikowana dystrybucja, a nie oficjalne wydanie Clipcat. Oryginalne ikony aplikacji i zasobnika zachowano bez zmian.

Zdjęcie wykonane w [Clipcat na Androidzie](https://github.com/clipcat-app/clipcat-android) trafia przez sieć lokalną do schowka Windows. Wystarczy wkleić je przez **Ctrl+V**.

## Zmiany w wersji 1.0.3

- Automatyczne wklejanie zdjęć do aktywnego Painta.
- Zapis oryginalnego obrazu w aktywnym folderze lub karcie Eksploratora Windows, z poprawnym rozszerzeniem i unikalną nazwą.
- Automatyczne Ctrl+V po odebraniu zdjęcia, gdy aktywne jest desktopowe okno ChatGPT. Funkcja nie wysyła wiadomości.
- Wybór sieci Wi-Fi/Ethernet z bramą IPv4 przed kartami host-only VirtualBox i WSL.
- Odbiór przez lokalne adresy IPv4 także wtedy, gdy Wi-Fi połączy się dopiero po uruchomieniu programu.
- Odświeżanie adresu i otwartego kodu QR po zmianie sieci.
- Domyślnie wyłączony podgląd: kolejne zdjęcia nie otwierają nowych okien.
- Instalator domyślnie włącza autostart po zalogowaniu do Windows; aplikacja działa przy zegarze, bez głównego okna.
- Oryginalna ikona Clipcat w programie, instalatorze, skrótach i wpisie odinstalowania.

## Instalacja i parowanie

1. Pobierz `Clipcat-win-x64-setup-1.0.3.exe` z [Releases](https://github.com/Artllex/Clipcat/releases). Instalator dla Windows x64 działa dla bieżącego użytkownika i zawiera środowisko .NET.
2. Pozostaw zaznaczoną opcję autostartu, jeżeli Clipcat ma działać po zalogowaniu do Windows.
3. Przy ikonie Clipcat obok zegara wybierz **Show Pairing QR** i zeskanuj kod w aplikacji Android. Telefon i komputer muszą być w tej samej sieci lokalnej.
4. Gdy Windows zapyta o dostęp do sieci, zezwól na sieć prywatną.
5. Zrób zdjęcie na telefonie i wklej je na komputerze przez **Ctrl+V**.

Aktualizacja zachowuje `%APPDATA%\Clipcat\settings.json` i `pairing.identity`. Istniejące ustawienia mają pierwszeństwo przed nowymi wartościami domyślnymi. Podgląd można zmienić w **Settings**. Jeżeli router zmieni adres IP komputera, zeskanuj ponownie QR — aplikacja Android zapamiętuje adres z parowania.

## Automatyczne wklejanie do ChatGPT

Opcja **Automatically paste into active ChatGPT** w **Settings** jest domyślnie włączona. Wymaga **Copy to clipboard**. Gdy zdjęcie dotrze, Clipcat zapamiętuje aktywne desktopowe okno procesu `ChatGPT.exe` i sprawdza je ponownie przed wykonaniem Ctrl+V. Korzystaj z pola wiadomości tak jak przy ręcznym wklejaniu.

Clipcat nie przełącza aplikacji na pierwszy plan, nie otwiera nowej rozmowy i nie naciska Enter. Zmiana aktywnego okna lub przytrzymanie klawiszy Ctrl, Alt, Shift, Windows albo V pomija automatyczne wklejenie tego zdjęcia; obraz pozostaje w schowku. Nie ma opóźnionego wklejania po powrocie do ChatGPT. Funkcja dotyczy aplikacji desktopowej, nie karty ChatGPT w przeglądarce.

## Paint i Eksplorator Windows

Opcje **Automatically paste into active Paint** oraz **Save image in the active Explorer folder** są domyślnie włączone i można je osobno zmienić w **Settings**.

- **Paint:** po odebraniu zdjęcia Clipcat wykonuje Ctrl+V w aktywnym oknie `mspaint.exe`, z taką samą kontrolą aktywnego okna i klawiszy jak dla ChatGPT. Wymaga **Copy to clipboard** i aktywnego płótna, jak przy ręcznym wklejaniu.
- **Eksplorator:** Clipcat odczytuje folder aktywnego okna i aktywnej karty Windows 11. Przed zapisem ponownie sprawdza okno i folder. Zapisuje oryginalne bajty obrazu bez rekompresji, z rozszerzeniem zgodnym z formatem i nazwą `Clipcat_data_czas_unikalny-identyfikator.ext`. Istniejące pliki nie są nadpisywane. Ctrl+V nie jest wysyłane do Eksploratora.
- Widoki wirtualne, np. **Ten komputer**, **Strona główna**, wyniki wyszukiwania i wnętrze archiwum ZIP, nie są folderami docelowymi. Gdy nie ma jednoznacznego, dostępnego folderu, Clipcat nie wybiera zastępczej lokalizacji. Kopiowanie do schowka działa nadal, jeśli jest włączone.

Zapis do Eksploratora działa również przy wyłączonym kopiowaniu do schowka. Jeżeli włączono dotychczasową opcję **Save to folder**, aktywny folder Eksploratora ma pierwszeństwo; przy braku zapisu kontekstowego dotychczasowy zapis do skonfigurowanego folderu pozostaje dostępny.

Instalator nie wyłącza kart VirtualBox/WSL ani zapory Windows. Odbiornik nasłuchuje na lokalnych interfejsach IPv4; dostęp należy dopuszczać w zaufanej sieci prywatnej. Do ręcznego dodania reguły służy odziedziczony skrypt `scripts/Add-FirewallRule.ps1`.

## Budowanie i testy

Wymagane narzędzia: .NET SDK 8 i Inno Setup 6. Nie są potrzebne do uruchamiania gotowej aplikacji.

```powershell
dotnet run --project tests/NetworkVerification/Verification.csproj -c Release
.\scripts\Build-WindowsInstaller.ps1 -Version 1.0.3
```

Wyniki: `artifacts/installer/Clipcat-win-x64-setup-1.0.3.exe` oraz `artifacts/portable/Clipcat-win-x64-portable-1.0.3.zip`. Dla niestandardowej lokalizacji kompilatora ustaw `ISCC_PATH` na ścieżkę do `ISCC.exe`.

Workflow **Build Windows Packages** można uruchomić ręcznie w GitHub Actions. Buduje paczki jako artefakty, bez automatycznego publikowania release.

Testy sprawdzają domyślne kopiowanie bez podglądu, 24 kolejności kart, przypadki bez sieci i z samym VPN oraz szyfrowany odbiór TCP przez wybrany adres LAN.

Opcjonalne uruchomienie testów z `--installed` wysyła testowy PNG do działającej aplikacji i porównuje piksele obrazu w schowku. Przywraca poprzednią zawartość schowka. Używa lokalnej tożsamości parowania bez jej wyświetlania lub dołączania do repozytorium. Pełny restart Windows i łączność z fizycznym telefonem należy sprawdzić osobno.

Test `--installed` otwiera własne okno testowe i potwierdza brak wklejania do procesu innego niż ChatGPT. Do dodatniego testu natywnego skrótu można opublikować ten sam projekt z `-p:AssemblyName=ChatGPT`, uruchomić jego `ChatGPT.exe --installed --expect-paste` i sprawdzić dokładnie jedno Ctrl+V oraz brak Enter. Jest to symulator okna; nie zastępuje sprawdzenia załącznika w prawdziwej aplikacji ChatGPT.

Test `--explorer-installed <folder>` wymaga aktywnego własnego folderu testowego i sprawdza zapis oryginalnego PNG. Test `--paint-installed <plik-testowy.png>` wymaga własnego okna Painta z otwartym plikiem testowym, wkleja obraz, zapisuje ten plik przez przycisk Painta i porównuje piksele płótna. Nie używaj tego testu na własnych dokumentach — modyfikuje wskazany plik testowy.

## Pochodzenie i licencja

Podstawa: [clipcat-app/clipcat-windows](https://github.com/clipcat-app/clipcat-windows), commit `d61a851e027e2e9f9f56c16928fb6550c424cc0d`. Zmiany tej dystrybucji są oznaczone w historii Git. Licencja: GNU GPL v3, pełna treść w [LICENSE](LICENSE).
