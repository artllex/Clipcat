# Clipcat — wersja zmodyfikowana

Prywatna wersja Windows programu [Clipcat](https://github.com/clipcat-app/clipcat-windows), utrzymywana przez Artllex. To zmodyfikowana dystrybucja, a nie oficjalne wydanie Clipcat. Oryginalne ikony aplikacji i zasobnika zachowano bez zmian.

Zdjęcie wykonane w [Clipcat na Androidzie](https://github.com/clipcat-app/clipcat-android) trafia przez sieć lokalną do schowka Windows. Wystarczy wkleić je przez **Ctrl+V**.

## Zmiany w wersji 1.0.1

- Wybór sieci Wi-Fi/Ethernet z bramą IPv4 przed kartami host-only VirtualBox i WSL.
- Odbiór przez lokalne adresy IPv4 także wtedy, gdy Wi-Fi połączy się dopiero po uruchomieniu programu.
- Odświeżanie adresu i otwartego kodu QR po zmianie sieci.
- Domyślnie wyłączony podgląd: kolejne zdjęcia nie otwierają nowych okien.
- Instalator domyślnie włącza autostart po zalogowaniu do Windows; aplikacja działa przy zegarze, bez głównego okna.
- Oryginalna ikona Clipcat w programie, instalatorze, skrótach i wpisie odinstalowania.

## Instalacja i parowanie

1. Pobierz `Clipcat-win-x64-setup-1.0.1.exe` z [Releases](https://github.com/Artllex/Clipcat/releases). Instalator dla Windows x64 działa dla bieżącego użytkownika i zawiera środowisko .NET.
2. Pozostaw zaznaczoną opcję autostartu, jeżeli Clipcat ma działać po zalogowaniu do Windows.
3. Przy ikonie Clipcat obok zegara wybierz **Show Pairing QR** i zeskanuj kod w aplikacji Android. Telefon i komputer muszą być w tej samej sieci lokalnej.
4. Gdy Windows zapyta o dostęp do sieci, zezwól na sieć prywatną.
5. Zrób zdjęcie na telefonie i wklej je na komputerze przez **Ctrl+V**.

Aktualizacja zachowuje `%APPDATA%\Clipcat\settings.json` i `pairing.identity`. Istniejące ustawienia mają pierwszeństwo przed nowymi wartościami domyślnymi. Podgląd można zmienić w **Settings**. Jeżeli router zmieni adres IP komputera, zeskanuj ponownie QR — aplikacja Android zapamiętuje adres z parowania.

Instalator nie wyłącza kart VirtualBox/WSL ani zapory Windows. Odbiornik nasłuchuje na lokalnych interfejsach IPv4; dostęp należy dopuszczać w zaufanej sieci prywatnej. Do ręcznego dodania reguły służy odziedziczony skrypt `scripts/Add-FirewallRule.ps1`.

## Budowanie i testy

Wymagane narzędzia: .NET SDK 8 i Inno Setup 6. Nie są potrzebne do uruchamiania gotowej aplikacji.

```powershell
dotnet run --project tests/NetworkVerification/Verification.csproj -c Release
.\scripts\Build-WindowsInstaller.ps1 -Version 1.0.1
```

Wyniki: `artifacts/installer/Clipcat-win-x64-setup-1.0.1.exe` oraz `artifacts/portable/Clipcat-win-x64-portable-1.0.1.zip`. Dla niestandardowej lokalizacji kompilatora ustaw `ISCC_PATH` na ścieżkę do `ISCC.exe`.

Workflow **Build Windows Packages** można uruchomić ręcznie w GitHub Actions. Buduje paczki jako artefakty, bez automatycznego publikowania release.

Testy sprawdzają domyślne kopiowanie bez podglądu, 24 kolejności kart, przypadki bez sieci i z samym VPN oraz szyfrowany odbiór TCP przez wybrany adres LAN.

Opcjonalne uruchomienie testów z `--installed` wysyła testowy PNG do działającej aplikacji i porównuje piksele obrazu w schowku. Przywraca poprzednią zawartość schowka. Używa lokalnej tożsamości parowania bez jej wyświetlania lub dołączania do repozytorium. Pełny restart Windows i łączność z fizycznym telefonem należy sprawdzić osobno.

## Pochodzenie i licencja

Podstawa: [clipcat-app/clipcat-windows](https://github.com/clipcat-app/clipcat-windows), commit `d61a851e027e2e9f9f56c16928fb6550c424cc0d`. Zmiany tej dystrybucji są oznaczone w historii Git. Licencja: GNU GPL v3, pełna treść w [LICENSE](LICENSE).
