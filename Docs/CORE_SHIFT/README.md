# CORE // SHIFT — zacznij tutaj

Pakiet projektu Unity 2D na Game Off 2026 i do portfolio. Zawiera projekt gry, instrukcję techniczną, plan około 33 h pracy oraz 27 gotowych promptów: 1 główny, 11 programistycznych/kontynuacyjnych, 3 do review i playtestu oraz 12 do grafiki i audio.

**To kompletny plan i materiały do realizacji, a nie gotowa gra Unity.** Wyniki testów gry pozostają NOT RUN. Parametry balansu są wartościami startowymi.

## Pierwsze 15 minut

1. Otwórz [projekt gry](docs/01_GAME_DESIGN.md) i zapoznaj się z mechaniką oraz zakresem.
2. Przygotuj istniejący projekt Unity 6 albo nowy Universal 2D. Nie aktualizuj działającego projektu wyłącznie na potrzeby planu.
3. Umieść dokumentację pakietu obok przyszłego `Assets/`, `Packages/` i `ProjectSettings/` lub załącz ją agentowi kodującemu.
4. Przekaż [prompt główny](prompts/00_MASTER.md), następnie P01 z [zadań kodowania](prompts/01_CODING_TASKS.md).
5. Po pierwszym etapie sprawdź rezultat i uzupełnij [PROJECT_STATUS](PROJECT_STATUS.md). Kolejny prompt uruchom, kiedy zależności istnieją.

## Mapa pakietu

| Plik | Do czego służy |
| --- | --- |
| [01_GAME_DESIGN](docs/01_GAME_DESIGN.md) | Kanoniczne reguły, energia, przejęcie, pociski, spawn, kolejność i MVP |
| [02_UNITY_BLUEPRINT](docs/02_UNITY_BLUEPRINT.md) | Scena, prefaby, komponenty, pakiety, API własnych systemów |
| [Implementation Plan](docs/superpowers/plans/2026-11-28-core-shift.md) | T00–T08 z plikami, warunkami ukończenia i budżetem |
| [04_QA_RELEASE](docs/04_QA_RELEASE.md) | Testy, playtest, pomiary, publikacja i osobne zgłoszenie |
| [05_ART_AUDIO](docs/05_ART_AUDIO.md) | Paleta, lista assetów, 12 promptów do grafiki i dźwięku |
| [06_PORTFOLIO](docs/06_PORTFOLIO.md) | README, opis itch.io, credits, AI disclosure, omówienie techniczne i CV |
| [07_SOURCES](docs/07_SOURCES.md) | Oficjalne źródła i zakres weryfikacji |
| [BALANCE_REFERENCE](config/BALANCE_REFERENCE.json) | Spójne liczby do przeniesienia do ScriptableObjects; nie jest runtime-loaderem |
| [00_MASTER](prompts/00_MASTER.md) | Stałe zasady pracy agenta kodującego |
| [01_CODING_TASKS](prompts/01_CODING_TASKS.md) | 9 zadań wykonawczych + debug + przekazanie pracy |
| [02_REVIEW_PLAYTEST](prompts/02_REVIEW_PLAYTEST.md) | Niezależne review, analiza obserwacji, cięcie zakresu |
| [PROJECT_STATUS](PROJECT_STATUS.md) | Uczciwy stan i kontekst dla kolejnego agenta |

## Jak używać AI

Agent implementujący dostaje pełny kontekst i jedno zadanie. Reviewer dostaje zmiany oraz reguły i sprawdza błędy bez dopisywania funkcji. Narzędzie graficzne lub dźwiękowe dostaje pojedynczy prompt konkretnego assetu. Nie wrzucaj kilkunastu różnych etapów do jednego polecenia.

Jeżeli agent ma dostęp do repozytorium, poproś o zmianę plików i realne sprawdzenie. Jeśli działa wyłącznie w czacie, potrzebujesz pełnych plików i instrukcji Inspectora; kompilację wykonujesz w Unity. Nigdy nie traktuj samego stwierdzenia „działa” jako wyniku buildu.

Kolejność źródeł prawdy: GDD określa reguły, blueprint określa kontrakty, JSON utrzymuje liczby, plan określa kolejność. Przy zamierzonej zmianie balansu zaktualizuj konfiguracje i te dokumenty razem. Przy sprzeczności zatrzymaj implementację tej części i nazwij różnicę.

## Najważniejsze bramki

- Po około 3 h: przejęcie na dwóch prostych podwoziach jest czytelne i daje różnicę w sterowaniu.
- Po około 12–15 h: pełna runda, wynik, pauza i Retry działają.
- Przed dodaniem dalszej oprawy: istnieje działający test Web.
- W poniedziałek: zamknij nowe funkcje.
- We wtorek 1.12.2026 do 20:00: cel roboczy zgłoszenia; deadline 22:37 Europe/Warsaw.

## Gdy czas się kończy

Ogranicz dekoracje, shake/hitstop, lokalny rekord i narzędzia edytorowe. Zachowaj przejęcie, czytelne wybieranie celu, energię, dwie już działające formy, wynik, restart, podstawowy dźwięk i sprawdzenie hostowanego buildu. Użyj promptu R03 z własnymi rzeczywistymi godzinami oraz statusem.

## Co musi zrobić człowiek

Ocenić frajdę z gry, potwierdzić działanie w Unity i przeglądarce, sprawdzić prawa do użytych materiałów, przygotować prawdziwe screenshoty, zdecydować o publikacji i potwierdzić zgłoszenie. AI może wykonać dostępne operacje narzędziowe, ale raport ma opisywać to, co rzeczywiście zostało wykonane.
