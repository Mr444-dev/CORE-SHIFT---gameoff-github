# CORE // SHIFT — portfolio, strona gry i credits

Poniższe teksty są materiałem do użycia **po faktycznym wdrożeniu opisanych funkcji**. Pakiet nie potwierdza istnienia buildu, repozytorium, testów ani wyników konkursu. Pola wielkimi literami zastąp danymi rzeczywistego projektu.

## 1. Co pokazać

Kolejność prezentacji: link do działającego buildu, 20–40 sekund nagrania, krótki opis własnego wkładu, kod dwóch istotnych systemów i zwięzłe wyjaśnienie decyzji. W nagraniu rozpocznij od przejęcia pod presją, następnie pokaż zmianę broni i ekranu wyniku. Ekran startowy nie musi zajmować pierwszych sekund filmu.

Epic w sekcji portfolio programistycznego wskazuje repozytorium pracy, opis projektów i wydane aplikacje z informacją o realizacji. To odniesienie do sposobu prezentacji, nie obietnica spełnienia wymagań konkretnego stanowiska Unity. [Epic: Career Paths](https://www.epicgames.com/site/earlycareers/career-paths)

## 2. Szkielet README po angielsku

```markdown
# CORE // SHIFT

A compact 2D arena game about taking control of enemy robots before your current body runs out of energy.

Play: PUBLIC_PLAY_URL
Source: PUBLIC_REPOSITORY_URL
Gameplay clip: REAL_GAMEPLAY_VIDEO_URL

## How to play

- Move: WASD or arrow keys
- Aim: mouse
- Fire: hold the left mouse button
- Take control of the highlighted robot: Left Shift or Space
- Pause: P, Escape, or the on-screen button
- Retry from the results screen: R or Retry

Survive a 90-second round. A light body moves quickly and fires precise shots; a heavy body fires a wider spread. Every body loses energy while you control it. Taking over a damaged robot preserves its remaining energy, so choose your next host carefully.

## My contribution

Solo developer responsible for LIST_ONLY_ACTUAL_CONTRIBUTIONS.
Development period: ACTUAL_DATES_AND_HOURS_IF_RECORDED.
Tools: ACTUAL_UNITY_VERSION_AND_PACKAGES.

## Technical highlights

- A shared actor model driven by player input or enemy AI.
- Synchronous control transfer that preserves body energy and weapon cooldown.
- Projectile ownership recorded at firing time, with per-life actor identifiers.
- ScriptableObject configurations and bounded pools for frequently reused objects.

Code to review: ACTUAL_RELATIVE_PATH_TO_POSSESSION_SERVICE and ACTUAL_RELATIVE_PATH_TO_PROJECTILE_SYSTEM.

## Run the project

1. Clone the repository.
2. Open it with EXACT_UNITY_EDITOR_VERSION and install the Web Build Support module if you need a browser build.
3. Restore the packages recorded in Packages/manifest.json and Packages/packages-lock.json.
4. Open Assets/_Game/Scenes/Main.unity.
5. Enter Play Mode. Optional editor tools are described below and are not required for the baseline project.

## Verification

ACTUAL_TESTS_RUN_AND_THEIR_RESULT.
ACTUAL_BROWSER_AND_DEVICE_TESTED.
Known limitations: ACTUAL_LIMITATIONS.

## Credits and AI use

See CREDITS.md for third-party material and licenses.
ACTUAL_AI_DISCLOSURE.

## License

CHOSEN_LICENSE_FOR_ORIGINAL_CODE. Third-party material retains its own terms.
```

Przed publikacją usuń lub uzupełnij każde pole wielkimi literami. Jeśli którejś funkcji nie ma w końcowym zakresie, usuń ją z opisu zamiast traktować plan jako fakt.

## 3. Opis itch.io

**Short description:**

```text
Your next body is your next weapon. Take over enemy robots and survive a 90-second arena trial.
```

**Opis główny do dopasowania do ukończonego buildu:**

```text
You are a digital core trapped in an automated combat laboratory. Your current robot is running out of energy. The next body you need is already trying to destroy you.

Aim at an enemy and press Shift or Space to take control. Switch between a fast, precise drone and a slower chassis with a wider shot. Your new body keeps its remaining energy, so every damaged enemy changes your options.

Survive for 90 seconds, score points by destroying hostile robots, and try again for a cleaner run.

Controls
WASD / arrow keys — move
Mouse — aim
Left mouse button — fire
Shift / Space — take control
P / Escape — pause
R on the results screen — retry

Click Start in the game to begin and enable audio. Master Volume is available in the menu.

Made for Game Off 2026: SHIFT.
Source, credits and AI use: ADD_REAL_LINKS_AND_DISCLOSURE.
```

Instrukcje o funkcjach, których nie udało się dowieźć, usuń. Wskaż faktycznie przetestowane platformy; desktopowy build nie potwierdza gotowości na telefon.

## 4. Informacja o AI

Szablon należy uzupełnić zgodnie z rzeczywistym wykorzystaniem narzędzi. Samo posiadanie promptów nie oznacza, że grafika lub muzyka zostały wygenerowane.

```text
AI assistance was used for ACTUAL_CATEGORIES, with ACTUAL_TOOLS_IF_YOU_WANT_TO_NAME_THEM. I reviewed and integrated the results, made the final design decisions, and performed the testing described in the project documentation. Generated assets, if any, are identified in CREDITS.md.
```

Jeśli testowanie jeszcze nie zostało wykonane, zmień zdanie o testach. Jeśli nie ma wygenerowanych assetów, napisz to wprost albo usuń ostatnie zdanie. Reguły Game Off dopuszczają użycie AI i proszą o ujawnienie jego użycia przy zgłoszeniu. [Ogłoszenie organizatora](https://github.blog/open-source/gaming/game-off-2026-the-theme-is-shift/)

## 5. CREDITS.md i rejestr materiałów

Utrzymuj prostą tabelę. Osobny wpis dla własnych kształtów, fontu, tekstury, paczki audio i wygenerowanych plików. Zapisuj rzeczywistą nazwę licencji i odnośnik; określenie „free” nie zastępuje warunków użycia.

| Element/pliki | Autor lub narzędzie | Źródło | Licencja/warunki | Modyfikacje | AI |
| --- | --- | --- | --- | --- | --- |
| Kształty robotów | Do uzupełnienia | Do uzupełnienia | Do uzupełnienia | Do uzupełnienia | Tak/Nie |
| Font | Do uzupełnienia | Do uzupełnienia | Do uzupełnienia | Do uzupełnienia | Tak/Nie |
| Muzyka | Do uzupełnienia | Do uzupełnienia | Do uzupełnienia | Do uzupełnienia | Tak/Nie |
| SFX | Do uzupełnienia | Do uzupełnienia | Do uzupełnienia | Do uzupełnienia | Tak/Nie |

Płatne narzędzia mogą pozostać lokalnym wsparciem pracy. Nie kopiuj komercyjnej paczki do publicznego repo wyłącznie dlatego, że jest używana w projekcie. Dokumentuj zależności i zachowaj samodzielną kompilację podstawy. [Odin EULA](https://odininspector.com/eula)

## 6. Jedna strona omówienia technicznego

Tytuł: **Preserving actor state during runtime possession in Unity**.

1. **Problem:** trzeba przenosić kontrolę bez resetowania energii, broni i pocisków.
2. **Model:** ciało posiada stan, AI/gracz dostarcza ActorCommand; transfer to jedna synchroniczna operacja.
3. **Kolejność:** trafienia i śmierć przed próbą przejęcia, jeden aktywny zegar, jedno źródło sterowania.
4. **Przypadek brzegowy:** stary pocisk i obiekt ponownie użyty z puli; dlaczego potrzebny jest identyfikator życia.
5. **Sprawdzenie:** nazwa rzeczywistego testu i krótki klip zachowania.
6. **Kompromis:** mały stały zbiór aktorów pozwala na prostą selekcję liniową; nie potrzebuje przestrzennego drzewa.
7. **Wniosek z playtestu:** rzeczywista obserwacja i jedna poprawka, np. czytelność celu lub balans Heavy.

## 7. Wpis do CV po ukończeniu

Przykładowe sformułowanie do użycia dopiero wtedy, gdy odpowiada rzeczywistej realizacji:

```text
CORE // SHIFT — Solo Unity/C# gameplay project
Built and released a browser-based 2D arena game featuring runtime control transfer between enemy actors, shared player/AI movement and weapons, data-driven configurations, and pooled projectiles. Documented edge-case handling and verified the release in ACTUAL_TESTED_BROWSERS. Playable build and source: REAL_LINKS.
```

Jeśli zmierzyłeś wydajność, dodaj jeden konkretny rezultat z urządzeniem i scenariuszem. Nie wpisuj planowanych 60 FPS jako osiągnięcia. Po jamie rozwijaj projekt w kierunku stanowiska: build Android i pomiary na telefonie dla mobile, małe narzędzie konfiguracji dla tools, dodatkowa forma z zachowaniem wspólnej architektury dla gameplay.
