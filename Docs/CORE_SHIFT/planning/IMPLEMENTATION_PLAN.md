# CORE // SHIFT Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL w środowisku Superpowers: `superpowers:subagent-driven-development` lub `superpowers:executing-plans`, do realizacji zadanie po zadaniu. W środowisku bez tych umiejętności wykonuj identyczne kroki kolejno, z weryfikacją na końcu zadania. Są to wskazówki pracy agenta, nie zależności gry.

**Goal:** Wydać małą, grywalną w przeglądarce arenę z przejmowaniem robotów i przygotować jej prezentację do portfolio.

**Architecture:** Aktor posiada stan ciała, motor i broń; źródłem poleceń jest gracz albo AI. Jedna sesja koordynuje zegar, kolejność rozpatrywania zdarzeń i przejęcia, a prezentacja odczytuje zatwierdzony stan. Konfigurację przechowują ScriptableObjects, wielokrotnie używane obiekty trafiają do ograniczonych pul.

**Tech Stack:** Zainstalowane stabilne Unity 6 / Universal 2D / URP, C#, Input System, uGUI/TMP, jedna wybrana biblioteka tweenów jeśli już dostępna; opcjonalne narzędzia Odin poza podstawą runtime.

**Spec:** `docs/01_GAME_DESIGN.md`; kontrakty: `docs/02_UNITY_BLUEPRINT.md`; parametry: `config/BALANCE_REFERENCE.json`.

## Global Constraints

- 90 sekund aktywnej rundy, jedna arena 30×16 u w kadrze 32×18 u / 16:9, dwa typy robotów.
- Maksimum energii 100, drenaż tylko kontrolowanej powłoki 6,25/s.
- Zasięg przejęcia obejmuje całą arenę; promień wyboru kursora 1,25 u; globalny cooldown 1,50 s.
- Przejęcie zachowuje energię, pozycję i NextFireAt; stara powłoka Abandoned daje zero punktów.
- 100 punktów za eliminację wroga graczowym pociskiem, raz na ActorId życia.
- Jeden zegar, śmierć przed przejęciem, Lost wygrywa remis ze stanem Completed w tym samym kroku.
- Projectiles 192, aktorzy 11 na typ, krótkie efekty 24; bez rozrastania pul w Running.
- Podstawowy projekt kompiluje się bez komercyjnego Odina. Nie dodawaj systemów spoza MVP.
- Wszystkie kryteria poniżej są do wykonania. Ten pakiet nie jest dowodem działania Unity.

## Review Focus

1. Cel umiera lub identyfikator pochodzi z poprzedniego życia: brak cichego przejęcia innego aktora; T01/T02, zestaw A1/A2.
2. Stary pocisk przetrwał transfer i ponowne użycie obiektu: prawidłowa frakcja, własne pochodzenie, pojedyncze punkty; T02, A2.
3. Śmierć, koniec czasu i klawisz przejęcia wypadają razem: jawna kolejność GDD; T03, A3.
4. Focus/Resume/Retry przy przytrzymanym ogniu i pending spawnie: zamrożenie wszystkich zegarów i czysty reset; T04, A3/B.
5. Kursor po resize/fullscreen oraz audio przed/po pierwszym kliknięciu: rzeczywisty test embed, T00/T05/T08, B.

## Budżet i rytm

T00 1 h, T01 2 h, T02 5 h, T03 4 h, T04 3 h, T05 5 h, T06 4 h, T07 2 h, T08 3 h, rezerwa 4 h: **33 h pracy**. To szacunek dla znanego środowiska; pobieranie edytora, nieznane API i awarie mogą go zmienić.

Przykładowy podział: sobota T00–T02 (8 h), niedziela T03–T04 (7 h), poniedziałek T05–T06 (9 h), wtorek T07–T08 (5 h). Rezerwę trzymaj na build i krytyczne poprawki. Nowe funkcje zamknij w poniedziałek. Cel zgłoszenia we wtorek 1.12 do 20:00 Europe/Warsaw, deadline 22:37.

## Mapa plików

Pliki `Assets/_Game/...` opisane poniżej są **planowane**, nie zawarte w tym pakiecie. Pełna mapa odpowiedzialności i prefabów znajduje się w blueprint. Dokumentacja i prompty są gotowymi plikami; projekt Unity powstanie dopiero podczas wykonania planu.

### T00 — scena, pakiety i pierwszy Web build (1 h)

**Files:** `Assets/_Game/Scenes/Main.unity`, `Assets/_Game/Input/CoreShift.inputactions`, `Assets/_Game/Presentation/ViewportFitter.cs`; rzeczywiste `Packages/manifest.json`, `packages-lock.json` i ProjectSettings.

**Interfaces:** Dostarcza logiczny viewport 16:9 i referencje kamery/UI. Pozostałe komponenty muszą rzutować pointer przez ten kadr, nie przez cały ekran.

- [ ] Potwierdź dostęp do edytora i modułu Web; zapisz dokładną wersję. Obejrzyj zmiany istniejącego projektu przed dodawaniem plików.
- [ ] Utwórz foldery i Main.unity, kamerę oraz cztery granice areny. Utwórz Canvas i EventSystem obsługujący Input System.
- [ ] Ustaw kadr 16:9 z odpowiadającym mu obszarem UI; sprawdź 1280×720 i okno o innym aspekcie.
- [ ] Utwórz mapy wejścia i placeholder ekranu Start. Nie dodawaj jeszcze walki.
- [ ] Uruchom Play Mode i usuń błędy kompilacji oraz brakujące referencje.
- [ ] Dodaj Main.unity jako scenę startową aktywnego profilu Web, zamiast domyślnej SampleScene. Zrób pierwszy mały build Web i uruchom przez serwer/Build And Run. Jeśli brak edytora, zapisz NOT RUN i dokładne kroki wykonania.
- [ ] Zapisz stan w PROJECT_STATUS.md. Jeśli istnieje lokalne repo, wykonaj mały commit po sprawdzeniu diff.

**Gotowe:** kadr i podstawowa scena działają, a ryzyko buildu Web zostało sprawdzone lub jawnie pozostaje blockerem. Prompt P01.

### T01 — prototyp przejęcia i wspólny aktor (2 h)

**Files:** `Core/GameSession.cs`, `Actors/ActorController.cs`, `ActorMotor2D.cs`, `ActorEnergy.cs`, `ActorRegistry.cs`, `Input/PlayerInputReader.cs`, `TargetSelector.cs`, `Possession/PossessionService.cs`, minimalny stan `Combat/WeaponController.cs`, konfiguracje `Data/RobotDefinition.cs`, `WeaponDefinition.cs`, `RunDefinition.cs`, prefaby `RobotLight` i `RobotHeavy` — wszystkie pod `Assets/_Game/`.

**Interfaces:** `ReadCommand(controlledPosition)` daje ActorCommand; `TryConsumePossession(out targetId)` konsumuje jedno wejście; `TryGetAlive(actorId, out actor)` sprawdza konkretne życie; `TryPossess(targetId, now)` zwraca wynik. Nazwy i typy zgodne z blueprint. `GameSession.Tick(dt)` jest jedynym wejściem kroku logiki.

- [ ] Zdefiniuj wspólne typy, stan ciała i małe API energii. Przygotuj także minimalny WeaponController przechowujący NextFireAt, aby już teraz sprawdzić zachowanie cooldownu; pełne strzelanie powstaje w T02. Konfigurację zapisz w assetach, stan bieżący w instancji. Nie dodawaj niezaimplementowanych metod wywoływanych w prototypie.
- [ ] Zbuduj dwa prefaby na prostych kształtach z Rigidbody2D i jedną odpowiedzialnością za ruch. Różnią się prędkością 6,0 / 3,8.
- [ ] Utwórz rejestr aktywnych żyć i inicjalizację/zwrot do puli. Nie resetuj generatora ActorId podczas Retry.
- [ ] Włącz ruch i celowanie gracza; ustaw dwa nieruchome wrogie ciała do próby.
- [ ] Zaimplementuj selekcję jednego celu i atomowy transfer. Drenaż i pełna runda zostają na T03; prototyp nie udaje wersji końcowej.
- [ ] Wykonaj test rdzenia A1: cel 37,5 energii po wcześniejszym ApplyDamage(62,5), zachowanie stanu broni, wyłączenie starej kolizji, brak podwójnej kontroli, odrzucenie nieważnego ID i brak kosztu odrzuconej próby.
- [ ] Obejrzyj krótki przebieg bez wyjaśnień: czy widać, kto jest kontrolowany i co zrobił Shift? Popraw wybór celu przed dodawaniem zawartości.
- [ ] Zaktualizuj status i zatwierdź sprawdzoną zmianę lokalnie.

**Gotowe:** można świadomie przejąć oba ciała i odczuć zmianę sterowania. To bramka po około 3 h łącznej pracy. Prompt P02.

### T02 — pociski, obrażenia, dwie bronie i AI (5 h)

**Files:** `Combat/WeaponController.cs`, `ProjectileSystem.cs`, `PooledProjectile.cs`, `Actors/EnemyBrain.cs`; uzupełnienia GameSession/ActorController i assetów broni; `Assets/_Game/Tests/EditMode/ProjectileRulesTests.cs` lub adekwatny Play Mode fixture.

**Interfaces:** `TryFire(direction, now)` respektuje NextFireAt i rezerwuje salwę. `BuildCommand(playerPosition, now)` daje to samo ActorCommand co wejście gracza. `ProjectileSystem.Tick(stepStart, dt)` zbiera trafienia przed ich rozpatrzeniem i zachowuje kolejność ShotId.

- [ ] Wstępnie utwórz 192 pociski. Wybierz jawne zachowanie przy braku miejsc: pominięcie całej salwy bez częściowego wydania; bez wzrostu puli.
- [ ] Zaimplementuj konfiguracje jednej i trzech kul, ruch oraz odcinkową kolizję przez stały bufor. Wybierz najbliższy kwalifikujący hit; przy remisie ściana przed aktorem.
- [ ] Zbieraj trafienia wszystkich istniejących pocisków przed mutacją celów. Każdy pellet ma własny ShotId.
- [ ] Zaimplementuj frakcję z wystrzału, OriginActorId życia i naliczanie eliminacji raz. Martwy wcześniej cel z tej samej paczki zużywa kolejny pocisk bez drugiej nagrody.
- [ ] Dodaj EnemyBrain z prostym utrzymywaniem dystansu i zapowiadanym kierunkiem salwy. Pierwszy atak dopiero po pełnym okresie.
- [ ] Rozszerz A1 o zachowanie NextFireAt i jednoczesny LPM/Shift. Uruchom przypadki A2 bez okien ochrony: własny, sojuszniczy i obcy pocisk po transferze; ponowne użycie strzelca z puli; duplikat śmiertelnego trafienia. Podprzypadki ochrony są przypisane do T03.
- [ ] W Play Mode sprawdź obie bronie, ściany i brak kontaktowych obrażeń; zachowaj podstawową czytelność.
- [ ] Zapisz rzeczywiste wyniki, status i commit.

**Gotowe:** można walczyć i przejmować walczących przeciwników; stany pocisków nie zmieniają się magicznie. Prompt P03.

### T03 — pełna runda, energia i director (4 h)

**Files:** `Core/GameSession.cs`, `Spawning/WaveDirector.cs`, `Data/RunDefinition.cs`, punkty spawnu w Main; `Assets/_Game/Tests/EditMode/RunRulesTests.cs` lub adekwatny Play Mode fixture.

**Interfaces:** Sesja posiada aktywny `now`, aktualne ciało, ochronę i wynik; `WaveDirector.Tick(now)` przetwarza harmonogram; `TrySpawn(definition, position, team, now, out actor)` jest wewnętrzną drogą tworzenia nowego życia.

- [ ] Uporządkuj krok zgodnie z GDD; odetnij ostatnie dt do końca 90 s. Wszystkie terminy wykonuj przy `now >= deadline`.
- [ ] Dodaj drenaż 6,25/s tylko aktualnej starej powłoce przed transferem, ochronę po trafieniu/przejęciu i rozstrzygnięcie Lost/Completed.
- [ ] Dodaj trzy fazy i cykl typów, bezpieczne punkty, jeden pending spawn oraz limit uzupełnienia raz na sekundę. Pierwszy normalny termin 3 s.
- [ ] Przy zmianie fazy nie zmieniaj już wyznaczonego terminu. Przeniesiona zapowiedź pozostaje tą samą rezerwacją. Nie nadrabiaj opóźnionych fal.
- [ ] Wykonaj A3 dla remisu 90 s / śmierć i końca bez nowych strzałów/spawnów. Sprawdź limity i celowe nasycenie planszy. Uzupełnij A2 o okna ochrony 0,18/0,20 s, warunek max przy przejęciu oraz znikanie pocisku bez obrażeń podczas ochrony.
- [ ] Zagraj pełną rundę, w tym sytuację niskiej energii i usunięcia ostatniego wroga. Zanotuj przerwy w dostępności ciał.
- [ ] Zapisz status, wartości i commit.

**Gotowe:** gra ma pełną pętlę 90 s z jasną porażką i ukończeniem. Prompt P04.

### T04 — UI, tutorial, focus i restart (3 h)

**Files:** `Presentation/GameHUD.cs`, `Input/PlayerInputReader.cs`, `Core/GameSession.cs`, panele UI w Main; `Assets/_Game/Tests/PlayMode/SessionLifecycleTests.cs`.

**Interfaces:** `BeginRound()` inicjalizuje stan z właściwego ekranu; `SetPaused(bool)` zatrzymuje jednocześnie logikę i fizykę; HUD odczytuje zatwierdzony stan. UI nie inicjuje osobnej symulacji.

- [ ] Zbuduj Title, Tutorial, HUD, Pause, Results i jeden niepowielony EventSystem.
- [ ] Dodaj tutorial z nieruchomym celem i wyłączonym ogniem/drenażem; drugi komunikat pozostaje pierwsze 4 s rundy.
- [ ] Wyświetl energię, klasę, czas, wynik i cel; zachowaj czytelność w 960×540.
- [ ] Obsłuż pauzę po utracie fokusu i ręczny Resume. Wyczyść stare wejścia i nie przepuszczaj kliknięcia UI jako strzału.
- [ ] Doprowadź Retry do pełnego resetu opisanych zasobów, z nowym SessionId i ochroną przed podwójnym wywołaniem.
- [ ] Wykonaj test Play Mode obejmujący 10 restartów, pending spawn i stare callbacki. Sprawdź manualnie fokus oraz viewport w Web.
- [ ] Zapisz status i commit.

**Gotowe:** obca osoba może przejść od Start do Retry bez instrukcji autora. Prompt P05.

### T05 — spójna oprawa i dźwięk (5 h)

**Files:** `Presentation/FeedbackController.cs`, `AudioController.cs`, assety Art/Audio, ewentualny Volume Profile, aktualizacja prefabów i HUD.

**Interfaces:** Prezentacja reaguje na zdarzenia zatwierdzone przez sesję. Transfer trwa logicznie zero dodatkowych klatek; animacja 0,12 s jest równoległa.

- [ ] Wykonaj natywne proste sylwetki i oznaczenia z briefu. Jeżeli chcesz użyć generacji, wybierz tylko potrzebne prompty; nie czekaj na komplet dekoracji.
- [ ] Dodaj wyraźne zaznaczenie aktualnego ciała i celu oraz zapowiedzi ataków.
- [ ] Dodaj mały efekt transferu i trafienia; ogranicz równoległe obiekty i kasuj tweeny przy zwrocie do puli.
- [ ] Dodaj 6 SFX, podkład, Master Volume i Start uruchamiający audio. Sprawdź loop w finalnym kodowaniu Web.
- [ ] Włącz ewentualny lekki Bloom i porównaj czytelność oraz koszt z wariantem bez postprocessingu. Ograniczone efekty zachowują wszystkie informacje.
- [ ] Dodaj hitstop/shake tylko po powyższych krokach, jeżeli pozostał budżet. Sprawdź wpływ na pauzę; w przeciwnym razie zostaw statyczną kamerę.
- [ ] Wykonaj inspekcję wizualną i odsłuch; nie pisz testów jednostkowych dla samego koloru lub krzywej tweenu.

**Gotowe:** przejęcie jest czytelne i satysfakcjonujące, oprawa nie przeszkadza w grze. Prompt P06.

### T06 — balans, profilowanie i blokery (4 h)

**Files:** tylko systemy wymagające potwierdzonej poprawki, odpowiadające testy, konfiguracje i QA; wyniki w PROJECT_STATUS.

- [ ] Uruchom odpowiednie zestawy A1–A3, następnie B1–B5 w rzeczywistym Web buildzie przez lokalny HTTP. Gdy autor zleci wcześniejsze umieszczenie szkicu na itch.io, sprawdź także embed. Obowiązkowe ponowienie na finalnym hostowanym buildzie należy do T08; lokalny test nie potwierdza hostingu.
- [ ] Przeprowadź krótki playtest z osobą nieznającą instrukcji. Zapisz obserwacje, nie tylko opinię autora.
- [ ] Sprawdź, czy Heavy jest wybierany dla jego broni. Jeżeli test pokazuje dominację Light, spróbuj pojedynczej zmiany: np. odstęp Heavy 0,75 → 0,60 s, zachowując pozostałe wartości. Jest to eksperyment, nie domyślny balans.
- [ ] Sprawdź rytm energii i dostaw ciał. Zmieniaj jedną grupę parametrów naraz i aktualizuj wszystkie referencje.
- [ ] Zmierz wskazany scenariusz na określonym sprzęcie; optymalizuj tylko zaobserwowany problem. Zachowaj porównywalne ustawienia przed/po.
- [ ] Usuń krytyczne problemy i ponów tylko właściwy test regresji. Jeśli wersja jest wystarczająco sprawdzona, zakończ dodatkowe testowanie i przejdź do wydania.

**Gotowe:** brak znanych blokerów podstawowej pętli i uczciwy raport sprawdzeń. Prompt P07/R01/R02.

### T07 — portfolio i materiały strony (2 h)

**Files:** `README.md`, `CREDITS.md`, opis strony, trzy screenshoty, film/GIF i `docs/TECHNICAL_NOTES.md` w przyszłym repo gry.

- [ ] Uzupełnij materiały z 06_PORTFOLIO.md wyłącznie rzeczywistymi funkcjami, nazwami i linkami.
- [ ] Nagraj 20–40 s z uruchomionej gry: trudna pozycja, przejęcie, druga broń, wynik.
- [ ] Przygotuj trzy screenshoty i okładkę. Wygenerowana key art pozostaje ilustracją, nie dowodem gameplayu.
- [ ] Opisz wspólny aktor/AI/gracz, stan pocisków i jedną decyzję wynikającą z testu.
- [ ] Dodaj credits i zgodne z faktami AI disclosure.

**Gotowe:** użytkownik portfolio może szybko uruchomić grę i znaleźć własny kod autora. Prompt P08.

### T08 — finalny release i zgłoszenie (3 h)

**Files:** finalny release Web ZIP, pliki repo do publikacji, notatka wersji, commit/tag `jam-1.0`.

- [ ] Sprawdź czysty klon projektu bez opcjonalnych płatnych paczek; popraw referencje i README.
- [ ] Utwórz release Web, ZIP z index.html w korzeniu, sprawdź hostowany szkic itch.io.
- [ ] Testuj audio po kliknięciu, pełną rundę, pauzę/focus, fullscreen i Retry. Zapisz konkretny sprawdzony ZIP/commit.
- [ ] Upublicznij repo i stronę po świadomym poleceniu autora, zgodnie z instrukcją wydania.
- [ ] Sprawdź grę i repo w incognito bez dostępu właściciela.
- [ ] Osobno wykonaj Submit your project na stronie jamu; potwierdź obecność zgłoszenia.
- [ ] Zachowaj wersję konkursową, późniejsze rozszerzenia oznacz osobno.

**Gotowe:** projekt jest publicznie grywalny, repo dostępne, a zgłoszenie potwierdzone. Sam lokalny ZIP ani git push nie spełnia tego warunku. Prompt P09.

## Plan cięć przy opóźnieniu

Najpierw usuń z harmonogramu: generowaną ilustrację menu, shake/hitstop, narzędzie ProjectValidator, lokalny rekord, dodatkową warstwę muzyki, trzecią formę jeśli trafiła do pomysłów. Zachowaj przejęcie, czytelny cel, dwie już działające bronie, energię, wynik, restart, podstawowy dźwięk i test hostowanego buildu. Jeżeli nadal brakuje czasu, skróć rundę dopiero jako świadomą zmianę specyfikacji i zaktualizuj dokumenty. Zostaw co najmniej końcowy bufor na wydanie.

## Samokontrola dokumentu

Plan obejmuje reguły, dane, wejście, prezentację, lifecycle, testy i wydanie. T00–T08 mają odrębne wyniki. Kontrakty należy utrzymać zgodnie z blueprint, a dowody testów odnotowywać na konkretnym commicie. Przy wykonywaniu nie wymagaj dodatkowego zatwierdzania każdego odwracalnego kroku już zawartego w poleceniu użytkownika. Publikacja pozostaje osobną czynnością wymagającą polecenia obejmującego publikację.
