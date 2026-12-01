# CORE // SHIFT — testy i wydanie

Dokument opisuje testy do wykonania po zbudowaniu gry. Reguły pochodzą z [projektu gry](01_GAME_DESIGN.md), a liczby z [referencji balansu](../config/BALANCE_REFERENCE.json). Każdy przypadek pozostaje **NOT RUN**. Przed wydaniem zapisz SHA commita i oznaczenie ZIP-a sprawdzanego na itch.io.

## Trzy zestawy testów automatycznych

Testuj rzeczywisty krok rozgrywki i jego obserwowalne skutki. Ustawiaj stan przez istniejące wejścia symulacji, używaj kontrolowanego zegara i wyłącz losowe źródła obrażeń w przypadkach bazowych. Asercje obejmują stan rundy, aktorów, pociski i zdarzenia. Porównuj czasy zmiennoprzecinkowe z małą tolerancją, a na granicach przeprowadzaj osobne przypadki.

### A1. Przejęcie i kolejność wejścia — P0

1. W `Running` ustaw żywe źródło, kwalifikujący się cel z `37.5` energii i gotowe przejęcie. Cel ma rozpoczętą zapowiedź strzału oraz ustawione `NextFireAt`. Prześlij żądanie z jego `ActorId`, wykonaj jeden krok i sprawdź, czy sterowanie przechodzi natychmiast. Energia `37.5`, pozycja i czas gotowości broni celu mają pozostać takie same. Zużycie za ten krok dotyczyło wyłącznie poprzedniej powłoki. W kolejnych krokach spada energia przejętego ciała w tempie `6.25/s`. Stare ciało znika z rejestru, celu i kolizji jako `Abandoned`. Zapowiedź AI wygasa, licznik przejęć zwiększa się o jeden, wynik pozostaje bez zmian, a efekt przejęcia dostaje jedno zdarzenie.
2. Spróbuj zmienić ciało tuż przed upływem `1.50 s` aktywnego czasu. Powłoka oraz termin gotowości pozostają bez zmian po odrzuceniu. Na granicy gotowości przejęcie działa przy nowym zboczu klawisza. Bez celu albo z nieważnym `ActorId` próba nie zużywa cooldownu. Jednoczesne Shift i Spacja dają najwyżej jedną próbę.
3. Wprowadź pocisk niszczący wskazany cel przed etapem przejęcia w tym samym kroku. Żądanie zostaje odrzucone, choć inny wróg jest pod kursorem. W osobnym przebiegu zniszcz źródło przed przejęciem. Runda przechodzi w `Lost`, cel pozostaje wrogiem i nie powstaje nowy strzał gracza.
4. Złóż LPM i Shift w jednym kroku. Po sukcesie może strzelić tylko przejęte ciało, zgodnie ze swoim `NextFireAt`. Sprawdź warianty gotowej i zajętej broni. Przy odrzuconym przejęciu gotowa broń żywego źródła nadal strzela. Zestaw porównuj po pochodzeniu pocisków i liczbie salw, także gdy prezentacja odtwarza `0.12 s` efektu.

### A2. Pociski, pula i wynik — P0

1. Utwórz pocisk gracza przed przejęciem i wrogi pocisk z robota, który zaraz stanie się kontrolowany. Po przejęciu oba ignorują nowe ciało. Pierwszy ma `TeamAtFire = Player`, drugi ten sam `OriginActorId` co ciało. Wrogi pocisk z innego życia aktora może zranić po wygaśnięciu `0.18 s` ochrony. Przy kwalifikującym trafieniu pocisk znika również podczas ochrony. Pocisk sojuszniczy przechodzi przez ciało bez zniknięcia. Sprawdź też `0.20 s` ochrony po trafieniu oraz zachowanie tego terminu przy zmianie ciała.
2. Pozostaw wrogi pocisk w locie, oddaj jego strzelca do puli i pobierz ponownie tę samą instancję. Sprawdź nowy `ActorId` i reakcję na stary pocisk po zmianie nowego życia na frakcję gracza i wygaśnięciu ochrony. Trafienie ma zajść. Strzał zachowuje frakcję, pochodzenie i obrażenia zapisane w chwili wystrzału.
3. Dwa graczowe trafienia zadające śmiertelne obrażenia temu samemu wrogowi w jednym kroku dają `100` punktów i jedną eliminację. Uwzględnij pocisk z poprzedniego ciała gracza. Przejęcie oraz wygaszenie starego ciała dają zero punktów. Kolejny wróg z tej samej instancji puli może dać własne `100`, ponieważ reprezentuje nowe życie.

### A3. Granica rundy, spawn i reset — P0

1. Doprowadź zegar do kroku kończącego `90 s`. Żywy gracz uzyskuje `Completed`. Śmiertelne trafienie lub drenaż w tym samym kroku dają `Lost`. W obu wariantach nowe strzały, przejęcia i spawny z tego kroku pozostają niewykonane. Aktywny czas na wyniku wynosi `90 s`.
2. Sprawdź limity `6/8/10` w kolejnych fazach. Do limitu wlicz aktywnych wrogów i jedną rezerwację. Gdy suma spadnie poniżej `2`, uzupełnianie ma pierwszeństwo przy odstępie co najmniej `1.0 s` pomiędzy rozpoczęciami. Znacznik po `0.75 s` zamienia się w ciało tylko w nadal bezpiecznym punkcie. Wymuś zajęcie wskazanego punktu i sprawdź ponowną zapowiedź lub odłożenie próby. Zablokowany spawn nie przesuwa kolejki `Light, Light, Heavy`.
3. Doprowadź do wyniku przy aktywnych pociskach, podświetlonym celu i oczekującym spawnie. Po szybkim podwójnym Retry powstaje jedna nowa runda. Czas startuje od zera, Light ma `100` energii, na arenie są trzej wrogowie, a statystyki, ochrona, cooldown, cache trafień i intencje wejścia są wyzerowane. Podaj spóźniony callback ze starej sesji. Nowy stan pozostaje bez zmian, a identyfikatory żyć pozostają unikalne.

## Próby manualne na itch.io

| ID | Priorytet | Scenariusz i oczekiwany efekt |
| --- | --- | --- |
| B1 | P0 | Otwórz wersję testową w Chrome i Firefox. Kliknij Play i Start. W świeżej sesji tutorial zatrzymuje zegar, AI, drenaż i strzały. Pierwsze przejęcie uruchamia rundę od `90 s`. Wynik i Retry działają, a Retry pomija tutorial. Lokalny rekord, jeśli został dodany, sprawdź osobno jako funkcję opcjonalną. |
| B2 | P0 | Przytrzymaj kierunek ruchu i LPM, po czym zmień kartę lub okno podczas tutorialu i podczas rundy. W tutorialu LPM nie strzela. Po powrocie widzisz pauzę, a zegar, energia, pociski i zapowiedzi są w tym samym miejscu. Dopiero kliknięcie Resume wznawia grę. Zwolnione poza kartą klawisze nie uruchamiają starych poleceń. |
| B3 | P0 | Przy `960 × 540`, po zmianie proporcji okna i po wejściu oraz wyjściu z fullscreen wskaż środek i brzegi areny. Celownik odpowiada położeniu myszy, HUD mieści się w kadrze. Nad czarnymi pasami LPM i próba przejęcia nie mają skutku. Kliknij canvas i sprawdź Spację, Shift oraz Escape z uwzględnieniem wyjścia z fullscreen. |
| B4 | P1 | Uruchom grę po interakcji. Odsłuchaj muzykę, każde SFX i jedno przejście pętli. Wycisz Master Volume, przywróć głośność, wykonaj pauzę i wróć. Dźwięki wracają do oczekiwanego poziomu, kolejne rundy nie nakładają pętli. Przy wyciszeniu transfer i ostrzeżenia pozostają czytelne. |
| B5 | P0 | Wykonaj 10 cykli wynik → Retry bez odświeżania strony. Przeplataj porażki, pauzy i przejęcia. Każdy start tworzy tę samą konfigurację. Konsola jest wolna od błędów resetu, liczba efektów i źródeł dźwięku nie narasta, a poprzednie zapowiedzi i intencje nie pojawiają się w nowej rundzie. |

### Rejestr wykonania

Po próbie wpisz `PASS`, `FAIL` lub `BLOCKED`, dokładną wersję i link do logu, nagrania lub zgłoszenia. `P0` blokuje publikację do czasu poprawki i ponownego testu. Dla znanego `P1` zapisz wpływ i decyzję przed wydaniem.

| ID | Status | Build i środowisko | Wynik rzeczywisty i dowód | Poprawka lub blokada |
| --- | --- | --- | --- | --- |
| A1 | NOT RUN | — | — | — |
| A2 | NOT RUN | — | — | — |
| A3 | NOT RUN | — | — | — |
| B1 | NOT RUN | — | — | — |
| B2 | NOT RUN | — | — | — |
| B3 | NOT RUN | — | — | — |
| B4 | NOT RUN | — | — | — |
| B5 | NOT RUN | — | — | — |
| Playtest | NOT RUN | — | — | — |
| Wydajność | NOT RUN | — | — | — |

## Playtest i pomiar

1. **Pierwsza próba.** Daj świeży build osobie, która nie czytała specyfikacji. Powiedz „Uruchom grę i spróbuj zagrać”. Ustal zgodę, jeśli nagrywasz. Zmierz czas od kliknięcia Start do pierwszego przejęcia. Zanotuj nietrafione próby, zatrzymania i prośby o pomoc. Pozwól samodzielnie dojść do ekranu wyniku.
2. **Taktyka i ponowna runda.** Obserwuj, którą sylwetkę osoba wybiera w trakcie walki, jak często zmienia ciało i czy samodzielnie klika Retry. Po próbie zapytaj „Co wpłynęło na tę decyzję?” i „Co było jasne lub niejasne na ekranie?”. Oddziel obserwacje od interpretacji. Po poprawce sprawdź pierwsze przejęcie z nową osobą.
3. **Wydajność.** Nazwij urządzenie i zapisz CPU, GPU, RAM, system, wersję Unity, przeglądarkę z pełnym numerem wersji, SHA, profil builda, rozdzielczość canvasu i skalę renderowania. Po rozgrzaniu nagraj trzy próby, w tym końcową fazę z limitem 10 wrogów i salwami Heavy. W Web porównaj czas klatki w Chromium Performance między embedem i fullscreen. Zapisz medianę i p95, widoczne skoki CPU, liczbę aktywnych aktorów i moment przejęcia. W profilowanej wersji Unity zapisz czas głównego wątku oraz `GC Alloc` w ścieżce walki. Rozdziel pomiary Development i Release. **60 FPS to cel, około 16,7 ms na klatkę**, do zweryfikowania na opisanym sprzęcie. Raportuj alokacje i skoki, które rzeczywiście zmierzono.

## Publikacja po testach

1. **Repozytorium.** Publiczne repo na GitHubie zawiera własny kod gry, materiały, które możesz udostępnić, `Assets/` z plikami `.meta`, `Packages/`, `ProjectSettings/` oraz README z wersją Unity i instrukcją uruchomienia. Wyklucz `Library/`, `Temp/`, `Logs/`, `Obj/` lub `obj/`, `Builds/`, płatne pakiety Odin i klucze. Przed publikacją sprawdź też historię i referencje pakietów. Sklonuj do czystego katalogu, otwórz wskazaną wersją edytora i sprawdź kompilację oraz scenę bez opcjonalnych pluginów.
2. **ZIP Web.** Spakuj zawartość folderu buildu tak, aby `index.html`, `Build/` i `TemplateData/` leżały w korzeniu ZIP-a. Pierwszy Release ustaw na `Gzip` z `Decompression Fallback` wyłączonym i przetestuj go naprawdę na itch.io. Przy problemie z kompresją użyj `Disabled` do diagnozy. Fallback rozważ, jeśli pomiar wskazuje niedostępne właściwe nagłówki. Po zmianie ponów test hostowanego ZIP-a. [Dokumentacja Unity o wdrażaniu Web](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/deploying)
3. **Szkic itch.io.** Ustaw `HTML Game`, wgraj ZIP i oznacz plik do odtwarzania w przeglądarce. Na początek wybierz embed `960 × 540` oraz dostępny fullscreen. `Mobile Friendly` ustaw dopiero po faktycznej próbie rozgrywki na urządzeniu mobilnym. [Dokumentacja HTML5 itch.io](https://itch.io/docs/creators/html5)
4. **Materiały i ujawnienie AI.** Dodaj okładkę `630 × 500` przy minimum `315 × 250`, sterowanie, link do repo oraz trzy autentyczne zrzuty gry. Pokaż arenę, udane przejęcie i wynik. W `CREDITS.md` zapisz asset, źródło, autora i warunki użycia. Podaj na stronie rzeczywiste użycie AI w kodzie, grafice, audio lub dokumentacji. Wymień tylko użyte kategorie. [Wytyczne tworzenia strony itch.io](https://itch.io/docs/creators/getting-started)
5. **Udostępnienie i zgłoszenie.** Po udanych testach szkicu opublikuj stronę i wejdź publicznie w incognito. Uruchom pełną ścieżkę do Retry i sprawdź dostępność repo. Następnie osobno wykonaj Submit na stronie jamu i sprawdź obecność wpisu. Cel operacyjny to **1 grudnia 2026 r., 20:00 w Warszawie**, przed końcem zgłoszeń o **22:37**. Zachowaj commit, ZIP i tag `jam-1.0`, żeby późniejsze zmiany dało się odróżnić od wydania konkursowego.

## Diagnoza typowych usterek

| Objaw | Co sprawdzić i poprawić |
| --- | --- |
| Czarny canvas | Odczytaj pierwszy błąd w konsoli. Zweryfikuj `index.html`, scenę startową i odpowiedzi dla plików `Build/`. Przetestuj ZIP lokalnie przez HTTP i na itch.io. |
| Brak audio | Kliknij Play lub Start, sprawdź wyciszenie karty, Master Volume, aktywny AudioListener i ostrzeżenia o autoplay. |
| Loader stoi | W Network sprawdź kod odpowiedzi, wielkość liter, `Content-Encoding` i `Content-Type`. Przy błędzie dekompresji porównaj z osobnym buildem `Disabled`. |
| Celowanie obok kursora | Sprawdź faktyczny viewport kamery, mapowanie współrzędnych po resize i wspólne granice HUD-u. |
| Brak wrogów | Sprawdź aktywny czas, limit, rezerwację, bezpieczną pozycję i termin uzupełnienia. |
| Klawisze przewijają stronę | Kliknij canvas i sprawdź fokus okna oraz iframe. Testuj blokowanie domyślnego przewijania tylko przy wejściu przechwyconym przez aktywną grę. |
