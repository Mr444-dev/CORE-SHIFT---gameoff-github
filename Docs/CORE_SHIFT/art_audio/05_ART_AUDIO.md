# CORE // SHIFT — grafika, interfejs i dźwięk

## Kierunek wizualny

Jedna arena 16:9 przypomina stanowisko testowe w elektronicznym laboratorium. Z góry widać ciemną płytę, subtelny obrys pola i prostą siatkę odniesienia. Najjaśniejsze elementy odpowiadają bieżącym decyzjom gracza. Cyjan wskazuje kontrolowany korpus, róż przeciwników, złoty gotowy cel przejęcia i nagrodę. Motywem przewodnim jest krótki przepływ sygnału między dwiema maszynami.

| Rola | Kolor | Drugi wyróżnik |
| --- | --- | --- |
| Tło areny | `#0B1020` | Cienka, przygaszona siatka pod robotami |
| Kontrolowany korpus | `#00F0FF` | Ciągły pierścień wokół korpusu |
| Przeciwnik | `#FF3366` | Proste nacięcia na pancerzu, bez pierścienia gracza |
| Cel przejęcia i nagroda | `#FFD166` | Cztery narożniki celownika na robocie i osobna etykieta przy nagrodzie w podsumowaniu |
| Tekst | `#FFFFFF` | Pełne krycie najważniejszych cyfr i etykiet |

Lekki korpus ma trójkątny obrys i wysunięty dziób. Ciężki zajmuje więcej miejsca na ekranie, ma kwadratowy obrys i szeroką krawędź przednią. Obie sylwetki zachowują orientację i czytelność po zmianie koloru. Robot trafiony celownikiem zachowuje różowy pancerz do chwili przejęcia. Złote narożniki można więc odczytać niezależnie od stanu korpusu.

## Inwentarz wizualny

Zacznij od prostych sprite’ów w Unity 6 i URP 2D. Korpusy składają się z jednej sylwetki z kilkoma nacięciami, granica z czterech pasków, a celownik z czterech narożników. Wspólne sprite’y robota mają neutralny kolor, dzięki czemu stan zmienia `SpriteRenderer.color`. Poniższe nazwy identyfikują pliki docelowe, gdy element trafia do projektu jako tekstura. Proste elementy można złożyć z wbudowanych kształtów Unity.

| Plik docelowy | Rozmiar i format | Pivot | Użycie |
| --- | --- | --- | --- |
| `Robot_Light.png` | 256 × 256, PNG RGBA | `(0.5, 0.5)` | Trójkątny pancerz, dziób do góry, sylwetka zajmuje ok. 80% rysunku |
| `Robot_Heavy.png` | 256 × 256, PNG RGBA | `(0.5, 0.5)` | Kwadratowy pancerz, przód u góry, ok. 80% rysunku |
| `Projectile.png` | 64 × 64, PNG RGBA | `(0.5, 0.5)` | Wydłużony jasny kształt skierowany w górę, obrót zgodny z kierunkiem lotu |
| `ControlRing.png` | 128 × 128, PNG RGBA | `(0.5, 0.5)` | Cienki ciągły pierścień o średnicy ok. 115% szerokości robota |
| `TargetBrackets.png` | 128 × 128, PNG RGBA | `(0.5, 0.5)` | Cztery narożniki, położone tuż za obrysem robota |
| `SoftGlow.png` | 128 × 128, PNG RGBA | `(0.5, 0.5)` | Biała poświata radialna, barwiona na cyjan podczas przejęcia |
| `ArenaFloor.png` | 1280 × 720, PNG RGB, opcjonalnie | `(0.5, 0.5)` | Cała arena 16:9, ciemny podkład i lekka siatka |
| `TitleKeyArt_1280x720.png` | 1280 × 720, PNG RGB, opcjonalnie | N/D | Ilustracja do menu i materiał źródłowy okładki |
| `ItchCover_630x500.png` | 630 × 500, PNG RGB | N/D | Ręczny kadr ilustracji z dodanym tytułem |
| `UIMoodboard_1280x720.png` | 1280 × 720, PNG RGB, opcjonalnie | N/D | Referencja kompozycji i hierarchii interfejsu |

Punkt wyjścia do strojenia w ortograficznym widoku 16:9 to ok. 36 px szerokości lekkiego pancerza i 48 px ciężkiego w oknie 1280 × 720. Pocisk może mieć ok. 5–7 px szerokości. Trzy pociski ciężkiego rozchodzą się od wspólnego punktu i mają rozdzielne sylwetki po opuszczeniu korpusu. Przy przezroczystych sprite’ach oceń obrys na tle areny po zmniejszeniu do faktycznej skali. Zostaw oddzielne sortowanie dla podłogi, poświat, robotów, pocisków, oznaczeń i HUD-u.

## Czytelność podczas rundy

- **HUD.** U góry pokaż duży licznik czasu rundy i jeden pasek energii aktualnego korpusu. Przeciwnicy mają czystą sylwetkę. Przy niskiej energii dodaj etykietę `LOW ENERGY` i spokojny puls obwódki do jednego cyklu na sekundę. Unikaj stroboskopu i migania całego ekranu.
- **Przejęcie.** Sterowanie przechodzi na nowy korpus natychmiast po zaakceptowaniu akcji. W tej samej klatce nowy robot dostaje cyjan i pierścień, a stary gaśnie. Przez kolejne ok. `0.12 s` krótka linia sygnału i poświata pokazują kierunek przejęcia. Ruch i strzelanie działają w trakcie efektu.
- **Efekty.** Uruchom grę z subtelną lokalną poświatą. Bloom może delikatnie podkreślać najjaśniejsze efekty po sprawdzeniu kontrastu. Porównaj z bloom wyłączonym. Zacznij od maksymalnie 10 krótkich cząstek na przejęcie i 32 jednocześnie na ekranie. Opcjonalne drganie kamery wyłącz w trybie ograniczonego ruchu i pozostaw sygnał statyczny.
- **Weryfikacja.** Porównaj ekran w kolorze i skali szarości. Zmniejsz okno i sprawdź, czy rozpoznajesz dwa rodzaje korpusów, kontrolowany korpus i gotowy cel na podstawie kształtów. Podane czasy, prędkości pulsowania, rozmiary i limity efektów traktuj jako parametry prototypu.

## Prompty graficzne do skopiowania

Uruchamiaj każdy prompt osobno. Dla sprite’ów eksportuj pojedynczy plik PNG z prawdziwą alfą. Po wygenerowaniu usuń ewentualne tło, ustaw docelowy rozmiar, sprawdź środek i obejrzyj rezultat w skali gry. Przy ikonie, która traci czytelność, wróć do prostego kształtu. Ilustrację i moodboard opisuj jako materiały koncepcyjne. Zrzut gry zrób z uruchomionego Unity.

### 1. Lekki korpus

```text
Create one game-ready 2D sprite for CORE // SHIFT, a compact triangular surveillance drone seen from a perfectly orthographic top-down camera. The sharp nose points straight up toward the top edge. Use a strong symmetric arrowhead silhouette, two shallow cuts near the rear corners and a small dark central socket. Make the armor an opaque neutral near-white mask with a few simple grayscale details so Unity can tint it cyan or magenta. Use crisp large shapes, a restrained electronic laboratory aesthetic and just enough internal contrast to read at 36 pixels wide. Center the sprite on a square 256 by 256 canvas, occupy about 80 percent of the canvas, and export a PNG with genuine transparent alpha. Output one static sprite only. Exclude cast shadows, background, text, frames, glow, gradients on the outer edge, perspective and sprite sheets.
```

### 2. Ciężki korpus

```text
Create one game-ready 2D sprite for CORE // SHIFT, a heavy robotic chassis seen from a perfectly orthographic top-down camera. Build a broad nearly square silhouette with clipped corners, compact lateral armor panels and a clearly identifiable front edge facing straight up. Use a wide geometric muzzle recess along the front to imply a short three-projectile spread. Make the opaque armor neutral near-white with simple grayscale recesses for cyan or magenta tinting in Unity. Keep an understated electronic laboratory aesthetic, with large details that read at 48 pixels wide. Center the chassis on a 256 by 256 square canvas, leave transparent margins and export one true-alpha PNG. Exclude firing effects, wheels outside the silhouette, lettering, scenery, shadows, bloom, perspective and sprite sheets.
```

### 3. Miękka poświata

```text
Create one 128 by 128 transparent RGBA PNG for a Unity 2D effect. Draw a perfectly centered neutral-white radial glow, gently brightest at its center, falling smoothly to zero alpha before every canvas edge. Maintain neutral white wherever alpha is visible so the game can apply a cyan tint. Keep the outer edge soft and free of dark halos or banding. Use true transparency with clean edges. Output only the glow. Exclude opaque backgrounds, checkerboard, hard circles, sparks, lens flares, stars, text and extra elements.
```

### 4. Ilustracja do menu i okładki

```text
Create an original 1280 by 720 landscape key art illustration for CORE // SHIFT, a minimalist top-down arcade game set in an electronic test laboratory. Show two distinct top-down robot silhouettes, a compact cyan triangular drone and a pursuing square magenta chassis. A precise cyan signal passes between them to communicate possession. Add small golden targeting corners around the magenta chassis and use a dark navy #0B1020 arena floor with a faint circuit-grid. The accent colors are #00F0FF, #FF3366 and #FFD166. Keep the robots, signal and target corners inside the central 65 percent of the image width and leave calm dark space above the action for manually typeset title text. Keep enough breathing room for a centered 630 by 500 cover crop. Use restrained bloom, a clear focal point and clean edges that survive a small thumbnail. Output finished key art without text, logos, HUD, screenshots, side panels, extra forms or realistic weapons.
```

Przygotuj kadr `630 × 500` z obrazu źródłowego z zachowaniem proporcji. Obejrzyj go w miniaturze, skoryguj pozycję kadru pod obie sylwetki i nałóż tytuł ręcznie. W menu zostaw dość miejsca na przyciski i wskazówki sterowania.

### 5. Moodboard interfejsu

```text
Create a 1280 by 720 UI moodboard for the original arcade game CORE // SHIFT. Present one clean design-reference board with an unlabeled top-down arena composition, a minimal large 90-second timer, a single segmented energy meter, a selected-target bracket motif and a compact result card. Use #0B1020 for the background, #00F0FF for the controlled robot, #FF3366 for hostiles, #FFD166 for the eligible target and white for typography references. Show a triangular light robot and a square heavy robot at small gameplay scale. Use aligned spacing, legible type and sparse electronic-lab detailing. The moodboard should suggest visual hierarchy, spacing, contrast and shape language. Exclude photorealism, secondary meters, upgrade trees, obstacles, multiple arenas, dramatic bloom, fake gameplay captures and imitation of any existing interface.
```

## Audio

Zaprojektuj jedną instrumentalną pętlę. **120 BPM w 4/4, 16 taktów, 32 sekundy** mieści dwa pełne przebiegi i kolejne 26 sekund podczas 90-sekundowej rundy. Delikatny syntezator i rytm zostawiają miejsce na krótkie sygnały strzału i przejęcia. Sześć efektów to osobne pliki. Możesz przygotować je w narzędziach, które już masz. Wystarczą `AudioSource` w Unity, a suwak głośności głównej może sterować `AudioListener.volume` w zakresie `0–1`. W buildzie Web `AudioMixer` pozostaje opcjonalny.

| Plik | Długość | Moment odtworzenia |
| --- | --- | --- |
| `Music_ArenaLoop.wav` | 32 s | Podczas aktywnej rundy, odtwarzanie w pętli |
| `SFX_LightShot.wav` | 100 ms | Raz na pojedynczy strzał lekkiego korpusu |
| `SFX_HeavyShot.wav` | 160 ms | Raz na całą salwę trzech pocisków |
| `SFX_Transfer.wav` | 120 ms | W chwili udanego przejęcia |
| `SFX_Impact.wav` | 90 ms | Przy trafieniu, z ograniczeniem nakładających się głosów |
| `SFX_LowEnergy.wav` | 260 ms | Raz po wejściu w niski stan energii |
| `SFX_RoundEnd.wav` | 480 ms | Raz przy przejściu z rundy do wyniku |

Eksportuj WAV z zapasem poziomu. Dla efektów zacznij od mono i płytkiej panoramy w Unity. Przejęcie, ostrzeżenie i koniec rundy trzymaj blisko środka. W Unity i w buildzie Web odsłuchaj przejście pętli oraz sumę muzyki, salwy i trafienia. W razie potrzeby dotnij pętlę na granicy taktu, usuń kliknięcie i obniż poziomy. Sprawdź rzeczywisty czas plików, brak przesterowania i czytelność na małych głośnikach.

### 6. Muzyka

```text
Compose one original seamless 16-bar instrumental loop at exactly 120 BPM in 4/4, total duration 32 seconds. Use a tight soft electronic kick, a restrained low-mid synth pulse and sparse filtered ticks with enough midrange space for arcade sound effects. Give it a calm, focused electronic test-lab feel with steady intensity over a 90-second session. Make bar 16 lead naturally back to bar 1. Render a single stereo WAV with headroom and a loop-ready edit at the bar boundaries. Exclude vocals, prominent lead melodies, risers, intro, outro, forced fades and reverb tails past the loop boundary.
```

### 7. Pojedynczy strzał

```text
Create one 100 ms dry mono arcade sound for a light robot firing a single energy projectile. Use a tiny sharp digital attack and a fast descending zap, with no harsh sustained treble. Make it clear when repeated, with a clean, quiet end. Export a single WAV with headroom, no room echo and no realistic gunshot.
```

### 8. Salwa ciężkiego korpusu

```text
Create one 160 ms dry mono arcade sound for a square heavy robot firing a three-projectile spread in one action. Use a rounded low-mid electronic thump and a short fused texture with three tiny partials inside one onset. Keep it tighter and deeper than an energy zap. Export a single WAV with headroom and a clean end, without large sub-bass, reverb, discrete delayed shots or realistic gunfire.
```

### 9. Przejęcie

```text
Create one 120 ms dry mono arcade sound for a digital core instantly transferring between robots. Use a crisp lock-in tick followed by a short rising clean chirp that resolves to a soft click. Give it a distinct pitch contour so it reads over a shot and a music loop. Export one WAV with headroom and no long tail, reverb or speech.
```

### 10. Trafienie

```text
Create one 90 ms dry mono arcade impact for an energy projectile touching robotic armor. Use a short deadened metallic tap with just a trace of noise. Keep the transient controlled, the decay very fast and the pitch less prominent than the possession cue. Export one WAV with headroom, no bass boom and no echo.
```

### 11. Niska energia

```text
Create one 260 ms dry mono low-energy warning for an arcade game. Use two soft descending oscillator notes with a short gap, recognizable under music even at a moderate volume. End in silence so the cue plays cleanly once when the meter crosses its low threshold. Export one WAV with headroom. Exclude alarm sirens, urgent repeated beeps, reverb and speech.
```

### 12. Koniec rundy

```text
Create one 480 ms dry mono end-of-round cue for a 90-second arcade survival game. Use a short clean digital arpeggio that lands on a stable final note as the results appear. Keep it neutral enough to work with different scores and leave space for the player to hear the music stop. Export one WAV with headroom, no percussion fill, no voice and no long tail.
```

## Tekst do prezentacji

- **Tagline** — `Your next body is already in the arena.`
- **Krótki opis** — `Jump between enemy robots and survive a 90-second arena trial.`
- **Instrukcja główna** — `Aim at an enemy. Press Shift or Space to take control. Keep moving as your body's energy drains.`
