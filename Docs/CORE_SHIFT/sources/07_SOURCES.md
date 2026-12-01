# Źródła i granice weryfikacji

Sprawdzenie dokumentacji: 28 listopada 2026. Linki prowadzą do organizatora, dokumentacji producentów lub wskazanych autorów. Parametry balansu i szacunki pracy są propozycją, nie danymi z tych stron.

| ID | Źródło | Wykorzystanie |
| --- | --- | --- |
| S1 | [Game Off 2026 na itch.io](https://itch.io/jam/game-off-2026) | Temat SHIFT, termin zgłoszeń, wymagane repo i zgłoszenie, kategorie głosowania |
| S2 | [GitHub: Game Off 2026](https://github.blog/open-source/gaming/game-off-2026-the-theme-is-shift/) | Zasady organizatora, użycie AI, osobne zgłoszenie itch.io |
| S3 | [Unity 6.3: Web technical limitations](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/intro/technical-overview) | Ograniczenia zarządzanych wątków C#, timerów i pracy asynchronicznej w Web |
| S4 | [Unity 6.3: Audio in Web](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/develop/audio) | Start audio po interakcji; AudioListener i częściowe API audio/miksera |
| S5 | [Unity 6.3: Pooling and reusing objects](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/performance-memory/managed-memory/optimizing-code-managed-memory/reusable-code) | Uzasadnienie ograniczania powtarzanego tworzenia obiektów |
| S6 | [Unity 6.3: Add post-processing in URP](https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/urp/add-post-processing) | Camera Post Processing, Volume i maska warstw |
| S7 | [Unity 6.3: Bloom](https://docs.unity.com/en-us/engine/6000.3/manual/post-processing-and-full-screen-effects/urp/effect-list/bloom) | Ustawienia efektu i opcje kosztu renderowania zależne od wersji |
| S8 | [Unity 6.3: Deploy a Web application](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/webgl/building-distribution/deploying) | Kompresja i konsekwencje JavaScript Decompression Fallback |
| S9 | [itch.io: Uploading HTML5 games](https://itch.io/docs/creators/html5) | ZIP, index.html, embed, ścieżki i obsługa kompresji |
| S10 | [itch.io: Getting started](https://itch.io/docs/creators/getting-started) | Format okładki i materiały strony |
| S11 | [Odin Inspector EULA](https://odininspector.com/eula) | Rozróżnienie dystrybucji gry i udostępniania komercyjnego narzędzia |
| S12 | [Epic: Career Paths](https://www.epicgames.com/site/earlycareers/career-paths) | Prezentowanie kodu i ukończonych projektów w portfolio technicznym |
| S13 | [Ubisoft Sofia: hiring process](https://www.ubisoft.com/en-us/company/careers/locations/articles/our-hiring-process) | Kontekst własnej pracy i jakość portfolio |
| S14 | [Unity Rigidbody2D.linearVelocity](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/rigidbody2d/linearvelocity) | API ruchu 2D; zweryfikuj nazwę w konkretnej wersji projektu |
| S15 | [Unity Physics2D.Raycast](https://docs.unity.com/en-us/engine/6000.3/script-reference/unityengine/physics2d/raycast) | Query kolizji z filtrem i buforem |

## Co zweryfikowano

Sprawdzono oficjalne informacje o konkursie i dokumentację najważniejszych ograniczeń platformy. Sprawdzono spójność dokumentów, numerów zadań, pliku JSON, promptów i planowanej kolejności reguł.

## Czego nie zweryfikowano

Nie uruchomiono edytora Unity, nie utworzono produktu, nie skompilowano kodu, nie wykonano testów opisanych w QA i nie przesłano gry na itch.io. Nie ma pomiarów wydajności ani wyników playtestów. Prompty nie są dowodem wygenerowania assetów. Aktualizacje narzędzi mogą zmieniać nazwy pól; implementacja ma sprawdzać dokładne wersje obecne w projekcie.

## Termin

Organizator podaje 1 grudnia 2026, 13:37 PST. W Polsce to 1 grudnia, 22:37 CET. Planowany roboczy cel 20:00 pozostawia 2 godziny 37 minut bufora. Harmonogram nie tworzy przypomnień ani automatycznych zgłoszeń.
