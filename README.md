# Yoko Tamagotchi

Pixelowy piesek Yoko, który mieszka na pulpicie Windows. Trzeba go karmić, kąpać i się z nim bawić, a z czasem coraz bardziej Ci ufa.

## Bez keypada

Pobierz `JokoPet.exe` z zakładki **Releases** i uruchom. Nie wymaga instalacji ani uprawnień administratora.

- Lewy klik głaszcze, przeciąganie przenosi, prawy klik otwiera kartę ze stanem.
- Zabawki leżą na pulpicie: niebieski klapek z futerkiem (ulubiony), jeżyk, długi jeż i piłka. Yoko sama je bierze i nosi. Można je przeciągać i rzucać (przyniesie), a kliknięcie zaprasza ją do zabawy.
- Smaczki: serdelek, kabanos, ciasteczko i marchewka. Spadają przy kursorze, a Yoko biegnie je zjeść. Wybór w menu ikonki przy zegarze → „Smaczek” albo na keypadzie.
- Święta (6 grudnia – 6 stycznia, można przełączyć w menu): czapka Mikołaja, choinka i prezent, który od Wigilii Yoko rozpakowuje po kliknięciu. W środku jest pluszowy reniferek.
- Tryb spotkania: jeden przycisk chowa wszystko i zatrzymuje potrzeby, drugie naciśnięcie przywraca.
- Spacery po okienkach: Yoko wskakuje na górne krawędzie otwartych okien, chodzi po nich, leży i drzemie, a gdy okno zniknie, spada na ziemię. Sprawdza tylko położenie i rodzaj okien, nie czyta tytułów ani treści. Można to wyłączyć w menu przy zegarze.
- Sztuczki: siad, łapka, obrót i „zdechł pies”. Naciśnij sztuczkę i daj smaczka, po trzech lekcjach Yoko ją umie.
- Szafa: trzy kokardki i wianek, odblokowywane na poziomach 2–5.
- Skupienie: przez 25 minut Yoko odpoczywa, a potem przynosi klapek na znak przerwy.
- Śnieg: osiada na oknach i na dole ekranu, nie blokuje klikania.
- Kotek Rudzik: przychodzi zza krawędzi ekranu z własnym miętowym łóżeczkiem i tak samo z nim wychodzi. Bawi się z Yoko w berka i piłkę, myje ją, łasi się, robi zaczajki, podkrada klapek, zajmuje legowisko, a czasem śpi wtulony. Yoko dzieli się z nim smaczkami. Wspólną scenkę włącza „Razem”. Rudzika można wyłączyć.
- Dźwięki: chrupanie, chrapanie, tupot i miauczenie, z wyciszeniem. Yoko szczeka tylko mocno wystraszona.
- Chowany: Yoko chowa się za oknem, skrzynką, legowiskiem, prezentem albo dolną krawędzią ekranu i co chwilę wystaje jej ogon. Kliknij ją, żeby ją znaleźć. Program pamięta najlepszy czas.
- Sylwester: o północy ciche fajerwerki z pikseli, a Yoko chowa się pod kocykiem i czeka na głaskanie. Pokaz można też włączyć ręcznie („Fajerwerki”).
- Skrzynka na zabawki: zabawki można do niej wrzucać i wyciągać myszką, a Yoko sama w niej szpera. „Sprzątnij do skrzynki” chowa wszystkie naraz.
- Szare włochate legowisko: chodzi tam spać i znosi zabawki. Można je przestawić, a kliknięcie wysyła Yoko spać.
- Zabawki i legowisko można schować z menu ikonki przy zegarze.
- Ikonka przy zegarze: karmienie, zabawa, kąpiel, sen, styl LCD, „Uruchamiaj z Windows”.

## Z keypadem Logitech

1. Zainstaluj Logi Options+ i podłącz keypad.
2. Pobierz `YokoTamagotchi.lplug4` z zakładki **Releases** i otwórz go dwuklikiem.
3. Jeśli wtyczka jest wyłączona, włącz ją w Options+ (jest niepodpisana, więc Logi pyta o zgodę).
4. Przeciągnij folder **Yoko Tamagotchi** na przycisk. Aplikacja jest w paczce i uruchomi się sama.

## Przeniesienie tej samej Yoko

Stan jest w pliku `%LOCALAPPDATA%\JokoPet\joko.txt`. Zamknij Yoko na obu komputerach i skopiuj ten plik w to samo miejsce. Komputery nie synchronizują się same.

## Budowanie ze źródeł

```powershell
.\build.ps1
```

Sama aplikacja buduje się kompilatorem wbudowanym w Windows (`JokoPet\build.ps1`), bez instalowania czegokolwiek. Wtyczka wymaga .NET 10 SDK i LogiPluginTool (`dotnet tool install --global LogiPluginTool`).

- `JokoPet/`: aplikacja (C#, Windows Forms, .NET Framework 4.8). Skrypty `.py` służą tylko do przygotowania grafiki.
- `YokoPlugin/`: wtyczka do Logi Options+ (.NET 10).
- `JokoPet/tests.ps1`: testy więzi, pamięci i zapisu.
