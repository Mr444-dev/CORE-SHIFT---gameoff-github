# CORE // SHIFT — specyfikacja gry v1.2

Data: 01.12.2026. Autor dokumentu: propozycja przygotowana z pomocą AI na potrzeby tego projektu.

**Status: dokument projektu.** Główna pętla, nowe zdolności ram, fazy presji i zdarzenia areny są w kodzie źródłowym; nie były uruchamiane ani testowane. Wszystkie wartości balansu pozostają punktami startowymi.

## 1. Cel i zakres

Jednoekranowa gra akcji 2D do przeglądarki. Gracz jest cyfrowym rdzeniem przejmującym wrogie roboty. Ciało określa ruch, broń i pozostałą energię. Energia maleje od obrażeń oraz podczas sterowania. Kolejny przeciwnik jest więc jednocześnie zagrożeniem i następnym ciałem.

Cel produkcji: ukończony, czytelny projekt solo na około 33 godziny pracy, z mechaniką nadającą się do krótkiego filmu i kodem nadającym się do rozmowy o Unity/gameplay programming. Wydanie na desktopowe przeglądarki jest priorytetem. Android, dotyk i dalsze rozszerzenia są etapem po jamie.

Hasło: **Your next body is your next weapon.**

Wyróżnik rozgrywki: **przejmij wroga podczas telegraphu, przechwyć jego strzał i skieruj go w przeciwnika.** Udany Countershift daje +50 punktów i liczy się osobno w raporcie rundy.

## 2. Decyzja projektowa

Rozważone kierunki: arena ze zmianą biegów, łamigłówka przesuwająca kafelki, interfejs nocnej zmiany i przejmowanie robotów. Wybrany kierunek rozwija wcześniejszą rekomendację zaakceptowaną przez prośbę o szczegółowe rozpisanie projektu. Pozwala pokazać wspólnego aktora sterowanego przez AI lub gracza, a niewielka arena ogranicza koszt zawartości.

Moje decyzje wykonawcze w tym dokumencie: runda 90 s, dwa roboty, przejęcie w całej arenie, jeden wskaźnik energii, jeden typ punktacji, brak wybuchu opuszczonego ciała w MVP. Można je później zmienić, ale najpierw trzeba zaktualizować ten dokument i powiązany plik balansu. AI implementujące pojedyncze zadanie nie zmienia samodzielnie zasad.

## 3. Warunek sukcesu

- Obca osoba potrafi wykonać pierwsze przejęcie z podpowiedzi widocznej w grze.
- Gracz rozumie, czym różnią się Light i Heavy oraz kiedy użyć Q.
- Czerwony telegraph, złoty cel, energia nad sterowanym aktorem i ostrzeżenie zdarzenia są czytelne bez dźwięku i post-processingu; komunikaty KILL, HULL i COUNTERSHIFT unoszą się nad aktorami na warstwie HUD.
- Zagrożenie rośnie między trzema fazami, a zdarzenia zmieniają pozycjonowanie i wybór celu.
- Zmiana ciała jest czytelna natychmiast, także bez dźwięku i bez Bloom.
- Wybór następnego robota zależy od pozycji, energii i broni.
- Przechwycenie zapowiedzi ataku daje natychmiastową, czytelną korzyść i nagradza timing.
- Działa pełna droga: Start → instrukcja → runda → wynik → ponowna runda.
- Opublikowany build przechodzi test fokusu, dźwięku, restartu i rozmiaru okna.
- Repo opisuje rzeczywisty własny wkład, zależności i sposób uruchomienia.

## 4. Co wchodzi do MVP

Jedna arena, dwa podwozia z własnymi zdolnościami, jeden system pocisków z dwiema konfiguracjami broni, jedna energia na ciało, wybór celu, przejęcie i Countershift, przeciwnik dystansowy, narastający spawn i częstotliwość ataków, losowe zdarzenia obszarowe, wynik, tutorial, pauza, restart, Master Volume, oprawa i dźwięk.

Poza MVP: multiplayer, proceduralne mapy, boss, ekwipunek, losowe ulepszenia, drzewko rozwoju, fabularne dialogi, online leaderboard, system kont, reklamy, monetyzacja, Addressables dla tej jednej sceny, ECS/DOTS, rozbudowany system DI, dodatkowy serializer, własny framework zdolności. Lista określa granice produkcji, nie kierunek długoterminowy.

## 5. Arena i kamera

Widok top-down. Logiczny kadr 16:9, szerokość 32 jednostki, wysokość 18; kamera ortograficzna o rozmiarze 9. Obszar ruchu 30 × 16, środek (0, 0), granice x = -15..15 i y = -8..8. Ściany blokują roboty i pociski. Arena nie ma stałych przeszkód ani pathfindingu; czasowe strefy Grid Surge zmuszają do ruchu bez zamykania korytarzy.

Kamera pozostaje nieruchoma. Przy innym aspekcie zachowaj cały logiczny kadr poprzez letterbox/pillarbox. Pointer spoza właściwego viewportu nie wskazuje celu i nie strzela. HUD musi korzystać z tego samego obszaru obrazu; nie wystarczy osobno zwęzić Camera.rect i pozostawić UI na całym ekranie.

Początek zwykłej rundy: gracz Light w (0, -5); wrogowie Light w (-8, 3), Light w (8, 3), Heavy w (0, 6). Pierwsze intencje strzału AI dopiero po jego pełnym okresie ataku.

## 6. Wejście

| Akcja | Binding | Reguła |
| --- | --- | --- |
| Ruch | WASD i strzałki | Wektor z ograniczeniem długości do 1 |
| Celowanie | Pozycja myszy | Konwersja przez właściwy viewport kamery |
| Ogień | Przytrzymany LPM | Broń respektuje własne NextFireAt |
| Przejęcie | Left Shift lub Spacja | Jedno zbocze; oba klawisze naraz to jedna próba |
| Pauza | P, Escape i przycisk UI | Escape może też opuścić fullscreen przeglądarki |
| Ponowna runda | R na ekranie wyniku i przycisk Retry | Bez restartu w środku aktywnej rundy |

Przy otwartym menu UI nie wykonuj poleceń walki. Po pauzie lub utracie fokusu wyczyść zatrzaśnięte przyciski, intencję strzału, ruch i żądanie przejęcia; wymagaj nowego wejścia. Nie kolejkuj wielu przejęć.

## 7. Stany gry

**Title → Tutorial → Running → Results.** Pauza to stan nakładany na Tutorial lub Running, z zapamiętanym stanem powrotu.

Title: tytuł, jedno zdanie zasad, Start, głośność, opcja ograniczenia efektów. Nie odtwarzaj obowiązkowej muzyki przed interakcją użytkownika.

Tutorial tylko przy pierwszym uruchomieniu rundy w danej sesji aplikacji: ruchomy gracz Light w (0, -5) i jeden nieruchomy Light w (0, 1), który od początku pokazuje zapowiedź ataku w kierunku gracza. Czas, drenaż, symulacja pocisków i AI stoją; czerwony telegraph jest ustawiony skryptowo, by wyjaśnić telegraph i Countershift bez otrzymania obrażeń. Ekran objaśnia cel, przejęcie, cel rundy oraz atak. Po przejęciu ćwiczebnego celu, jeśli jego zapowiedź wciąż trwa, nowy gracz oddaje jeden treningowy kontrstrzał do wrogów właściwej rundy; trening nie przyznaje punktów ani licznika Countershift. Ciało zachowuje ActorId, ale właściwy start rundy ustawia je w pozycji (0, -5) i tworzy trzech wrogów. Przez pierwsze 12 s pokazuj trzy wskazówki: ruch/celowanie/ogień, Q i różnice klas, następnie przechwycenie czerwonej zapowiedzi za +50. Cooldown przejęcia i zdolności, ochrona gracza, NextFireAt i bufory na początku właściwej rundy są wyzerowane, energia = maksimum.

Running: 90 sekund aktywnego czasu symulacji. Przeżycie do końca daje wynik Completed. Energia sterowanego ciała <= 0 daje Lost. Wynik pokazuje status, punkty, eliminacje, udane przejęcia i Countershifty. Opcjonalny rekord lokalny po ukończeniu MVP może obejmować oba statusy, ale status ukończenia pokazuj oddzielnie.

Retry: nowa runda bez ponownego tutorialu; identyczny stan początkowy. Nie restartuj automatycznie po śmierci.

## 8. Energia

Każdy aktywny aktor ma `CurrentEnergy` i `MaxEnergy`; w MVP obie klasy zaczynają ze 100 energii. Obrażenia odejmują energię obu stronom. Drenaż 6,25 jednostki/s dotyczy tylko aktualnie sterowanego ciała w Running. Daje to 16 s bez obrażeń dla pełnego ciała.

Nie ma osobnego HP, baterii, regeneracji ani energii rdzenia. Przy przejęciu zachowaj bieżącą energię celu bez uzupełniania i reskalowania. Ciało z 12 energii nadal ma 12 energii po przejęciu. Wartość <= 0 oznacza zniszczenie; nie można przejąć martwej jednostki.

Po udanym przejęciu gracz otrzymuje 0,18 s ochrony przed obrażeniami pocisków. Ustaw `ProtectedUntil = max(ProtectedUntil, now + 0.18)`, żeby nie skracać istniejącej ochrony. Drenaż trwa nadal. Po skutecznym trafieniu gracza obowiązuje 0,20 s ochrony przed kolejnymi trafieniami; jest to wspólny czas gracza przenoszony między ciałami, a nie reset każdej powłoki. Obrażenia wolno zadać przy `now >= ProtectedUntil`. Pocisk, który trafia przeciwnika chronionego przed obrażeniami, znika. Własne i sojusznicze pociski są ignorowane, a nie blokowane.

Nie pokazuj dodatkowego paska tej ochrony; wystarczy krótka zmiana obrysu. Przy równoczesnych pociskach kolejność jest stabilna według identyfikatora wystrzału. Dzięki ochronie gracz nie przyjmuje całej nałożonej salwy w jednym kroku; przeciwnicy nie mają ochrony po trafieniu.

## 9. Wybór i przejęcie celu

W całej widocznej arenie można przejąć żywego, aktywnego wroga. Nie ma ograniczenia odległości od aktualnej powłoki ani przeszkód zasłaniających linię. Zasięg kursora: promień 1,25 jednostki od środka ciała. Wybierz najbliższy środek; remis rozstrzyga mniejszy ActorId. Przed aktywacją wyświetl dokładnie jeden złoty obrys.

Żądanie zapisuje ActorId celu, którego podświetlenie odpowiada wejściu. W kroku symulacji ponownie sprawdź, czy ten konkretny aktor żyje i jest wrogi. Jeżeli zniknął, odrzuć próbę — nie przenoś gracza po cichu do innego celu.

Globalny cooldown przejęcia 1,50 s zaczyna się tylko po sukcesie. Nieudana próba nie zmienia ciała, energii, wyniku ani cooldownu. Krótki komunikat może rozróżniać brak celu i ładowanie zdolności.

**Countershift:** jeśli wróg jest w stanie telegraphu, przejęcie anuluje jego zapowiedziany atak, a nowe ciało natychmiast oddaje jeden strzał w kierunku kursora z jego własną konfiguracją broni. Ustawia się zwykły cooldown broni. Gdy strzał uda się dodać do puli, gracz dostaje +50 punktów i jeden Countershift; nie zależy to od trafienia. Wskaźnik celu pokazuje możliwość przechwycenia, a komunikat i ekran wyniku potwierdzają nagrodę. Przejęcie poza telegraphem nie daje tego efektu.

Przejęcie jest synchroniczną transakcją w jednej klatce logiki:

1. Zweryfikuj źródło, cel, stan rundy i globalny cooldown.
2. Wyłącz AI celu i anuluj jego zapowiedź ataku.
3. Ustaw go jako aktualne ciało gracza; zachowaj pozycję, energię i NextFireAt broni.
4. Usuń stare ciało z rejestru, kolizji i źródeł poleceń natychmiast; zwróć do puli. To `Abandoned`, nie `Killed`.
5. Ustaw cooldown i krótką ochronę, zwiększ statystykę przejęć, wyślij jedno zdarzenie wizualne.

Efekt może trwać 0,12 s, ale nie opóźnia sterowania ani logiki przejęcia. Gdy LPM i Shift są aktywne razem, w tym kroku strzela wyłącznie nowa powłoka, o ile jej broń jest gotowa. Kierunek wyznacz od pozycji nowej powłoki do kursora; przy wektorze zerowym zachowaj jej ostatni prawidłowy kierunek. Przy nieudanym przejęciu nadal może strzelać stare, żywe ciało.

## 10. Roboty i broń — wartości startowe

| Parametr | Light | Heavy |
| --- | ---: | ---: |
| Maksimum energii | 100 | 100 |
| Mnożnik otrzymanych obrażeń | 1,00 | 0,80 |
| Prędkość ruchu | 6,0 u/s | 3,8 u/s |
| Promień kolizji | 0,32 u | 0,48 u |
| Minimalny odstęp wystrzałów broni | 0,24 s | 0,75 s |
| Pociski w salwie | 1 | 3 |
| Kąty względem kierunku celu | 0° | -12°, 0°, 12° |
| Obrażenia pojedynczego pocisku | 25 | 18 |
| Obrażenia obszarowe po trafieniu | brak | promień 1,55 u, 40% obrażeń pocisku z zanikiem na krawędzi |
| Prędkość pocisku | 14 u/s | 12 u/s |
| Maksymalny czas życia pocisku | 3 s | 3 s |
| Docelowy dystans AI od gracza | 6,5 u | 5,0 u |
| Ruch boczny przy utrzymaniu dystansu | 0,55 prędkości | 0 |
| Okres intencji ataku AI | 1,2 s | 1,8 s |
| Zapowiedź ataku AI | 0,30 s | 0,45 s |
| Q — zdolność ramy | Dash: 17 u/s przez 0,18 s | Brace: 0,85 s, otrzymuje 45% obrażeń |

Wspólny cooldown Q wynosi 4,5 s i nie odnawia się przy przejęciu kolejnej ramy. Redukcja Heavy działa na obrażenia pocisków i Grid Surge; podczas Brace mnożniki łączą się.

AI zbliża się, kiedy dystans przekracza zadany o 0,4 u, oddala, gdy jest mniejszy o 0,4 u. W paśmie utrzymania Light zatacza łuk z ruchem bocznym równym 55% prędkości ciała; znak obiegu zależy od parzystości ActorId, aby lekkie jednostki nie flankowały zawsze z tej samej strony. Heavy utrzymuje pozycję i tworzy strefę ostrzału. Obie klasy zatrzymują ruch podczas telegraphu. Light ostrzega przez 0,55 s przed pojedynczym strzałem; Heavy przez 0,72 s pokazuje trzy linie wachlarza zgodne z salwą ±12°. Na początku zapowiedzi AI zapamiętuje kierunek strzału; salwa nie śledzi gracza przez cały czas zapowiedzi. Brak kontaktowych obrażeń i skomplikowanych uników. Roboty nie blokują się fizycznie wzajemnie.

Light aktywuje Q jako szybki dash w kierunku ruchu (lub celowania), trwający 0,18 s przy prędkości 17 u/s. Heavy otrzymuje 20% pasywnej redukcji obrażeń i może użyć Q, aby przez 0,85 s przyjmować 45% normalnych obrażeń. Wspólny cooldown Q dla aktualnego rdzenia wynosi 4,5 s. Zdolności nie dają nietykalności; zapowiedzi ataków i ruch gracza pozostają czytelne.

## 11. Pociski, frakcje i wynik

Pocisk zapisuje niezmienny `OriginActorId`, `TeamAtFire`, `Damage`, `ShotId` i czas wygaśnięcia. Każdy pellet ma osobny ShotId. Nie przepisuj go przy przejęciu ani zwrocie strzelca do puli. Dla segmentu ruchu wybierz najbliższą kwalifikującą kolizję; przy remisie odległości ściana ma pierwszeństwo, następnie mniejszy ActorId. Zebrane trafienia rozpatruj według ShotId. Gdy poprzedni pocisk w tej samej paczce już zniszczył wybrany cel, zużyj następny pocisk bez kolejnych obrażeń i punktów; nie szukaj dla niego ponownie celu.

Trafienie jest możliwe między różnymi frakcjami. Dodatkowo pocisk zawsze ignoruje własne życie aktora o OriginActorId. Dzięki temu:

- dawne pociski gracza nie ranią jego nowego ciała;
- własny wrogi pocisk przejętego robota nie rani jego samego po przejęciu;
- pociski innych wrogów nadal są niebezpieczne;
- stary pocisk po późniejszym zwrocie obiektu do puli nie ignoruje przypadkiem nowej jednostki.

ActorId zmienia się przy każdym nowym życiu pobranego z puli obiektu. Sam `GetInstanceID` nie wystarcza do tej reguły. Po trafieniu ściany lub kwalifikującego się aktora pocisk wraca do puli. Nie ma przebijania ani rykoszetu.

100 punktów za każdą eliminację wroga spowodowaną pociskiem z TeamAtFire = Player; naliczenie dokładnie raz na życie aktora. Obie klasy dają tyle samo. Udany Countershift daje dodatkowe 50 punktów, kiedy strzał został utworzony; trafienie nie jest wymagane. Zwykłe przejęcie, opuszczenie starej powłoki i zniszczenie gracza nie dają punktów. Nie ma mnożnika ani bonusu za czas. Pocisk gracza zachowuje prawo do punktów po kolejnym przejęciu.

## 12. Spawn i intensywność

| Aktywny czas | Normalny odstęp rozpoczęcia spawnu | Limit wrogów | Mnożnik okresu ataku |
| --- | ---: | ---: | ---: |
| 0–30 s | 3,0 s | 6 | 1,00 |
| 30–60 s | 2,4 s | 8 | 0,90 |
| 60–90 s | 1,8 s | 10 | 0,78 |

Kolejka klas: Light, Light, Heavy; przesuwana dopiero po udanym utworzeniu aktora. Jeden pending spawn naraz. Aktywni wrogowie i zarezerwowany pending spawn liczą się do limitu. Zapowiedź pojawienia trwa 0,75 s; sam znacznik nie jest celem przejęcia.

Jeżeli aktywnych wrogów i pending razem jest mniej niż 2, priorytetem jest uzupełnienie ciał. Nadal można rozpocząć najwyżej jeden spawn na 1,0 s. To celowy element utrzymania pętli; nie ma natychmiastowego spawnu przy każdym killu. Pierwszy normalny termin wynosi 3,0 s. Udane rozpoczęcie dowolnego spawnu ustawia następny normalny termin na `now + odstęp bieżącej fazy`. Zmiana fazy nie przepisuje już wyznaczonego terminu; nowy odstęp zaczyna obowiązywać przy następnym rozpoczęciu. Nie nadrabiaj zaległych fal po pauzie.

Okresy ataku Light/Heavy mnożą się przez wartość fazy, co skraca przerwę między salwami do 90% i 78% wartości bazowej; czas telegraphu pozostaje bez zmian. Pierwsze zdarzenie areny pojawia się losowo po 16–22 s, kolejne co 18–24 s. Grid Surge ostrzega przez 1,35 s, po czym zadaje 28 obrażeń wszystkim aktorom w promieniu 2,35 u; nie daje punktów. Energy Relay pojawia się w losowym, widocznym miejscu, oddalonym co najmniej 4,5 u od gracza; wejście sterowanej ramy w jego cyanowy pierścień przywraca do 24 energii, maksymalnie do limitu ciała. Relay wygasa po 9 s. Weapon Cache ma 25% szansy wylosowania; wejście w złoty pierścień przed jego wygaśnięciem uruchamia 8 s Overdrive, który zwiększa obrażenia gracza o 30%, a splash Heavy o dodatkowe 35%. Surge jest neutralny wobec drużyn, a pancerz Heavy i aktywna osłona ograniczają jego obrażenia.

Light jest precyzyjnym Pulse Rifle do pojedynczych celów. Heavy ma trójlufowy Blast Cannon: każdy pocisk salwy eksploduje przy trafieniu i zadaje pobliskim przeciwnikom obrażenia obszarowe z zanikiem od środka do krawędzi. Wybór ciała zmienia więc sposób walki: Light szybciej skupia ogień na jednym celu, Heavy karze zbite grupy, ale wymaga podejścia bliżej.

Punkty na obwodzie: x = -10, -3,3, 3,3, 10 przy y = ±6,5 oraz x = ±13,5 przy y = ±3. Wybieraj je cyklicznie. Punkt musi znajdować się minimum 4 u od gracza i minimum 1,2 u od innego aktora. Sprawdź ponownie na końcu zapowiedzi; jeśli jest zajęty, wybierz inny bezpieczny punkt i pokaż zapowiedź od początku. Jest to przeniesienie tej samej rezerwacji: nie zmienia lastStartAt, następnego normalnego terminu ani kolejki klas. Gdy brak punktu, anuluj rezerwację i ponów najwcześniej po 1 s. Nie zwiększaj tempa za pominięte próby. Tuż po pojawieniu AI czeka pełny okres ataku.

Runda kończy się przed tworzeniem nowych jednostek na granicy 90 s. W razie opóźnienia dostaw ciał testuj przyczynę; nie wprowadzaj ukrytego leczenia. Gracz może świadomie zniszczyć korzystny cel, ale uzupełnianie nie powinno tworzyć długich pustych okresów.

## 13. Zegar, kolejność i remisy

Jeden aktywny zegar rundy służy energii, broni, AI, spawnom, zdolnościom, zdarzeniom, pociskom i przejęciom. Stan pauzy zatrzymuje całość. Dane wejściowe czytaj w Update, żądania zatrzaskuj, a logikę wykonuj w jednym koordynowanym kroku FixedUpdate. Termin wykonuj w pierwszym kroku z `now >= deadline`; nie zaokrąglaj czasów zapowiedzi i cooldownów w dół do liczby kroków.

Kolejność Running w kroku dt, ograniczonym do pozostałego czasu:

1. Przesuń aktywny zegar o dt.
2. Przemieść już istniejące pociski, zbierz trafienia, rozpatrz je w stabilnej kolejności; nalicz poprawne eliminacje.
3. Odejmij drenaż starej, aktualnie kontrolowanej powłoce; rozstrzygnij zgony.
4. Jeśli gracz zginął, Lost. W remisie śmierć i koniec czasu w tym samym kroku wygrywa Lost.
5. Jeśli osiągnięto 90 s i gracz żyje, Completed. Koniec logiki tego kroku.
6. Rozpatrz maksymalnie jedną zatrzaśniętą próbę przejęcia.
7. Oblicz polecenia gracza i AI, ruch i nowe strzały. Q aktywuje dash Light albo brace Heavy. Nowe pociski ruszają w następnym kroku.
8. Obsłuż spawn i najwyżej jedno zdarzenie areny. Surge zadaje obrażenia po ostrzeżeniu; Relay przywraca energię po wejściu w pierścień. Zdarzenie neutralne nie nalicza punktów za zabójstwa.
9. Opublikuj dane dla prezentacji i zaktualizuj HUD.

Nie odejmuj drenażu drugiemu ciału po przejęciu w tym samym kroku. Kod obrażeń nie może niezależnie mutować energii w OnTriggerEnter2D i omijać powyższej kolejności. Szczegóły proponowanej implementacji są w 02_UNITY_BLUEPRINT.md.

## 14. Pauza, focus i restart

Utrata fokusu automatycznie pauzuje Tutorial/Running. Powrót nie wznawia gry bez kliknięcia Resume. W pauzie zamrożone są ruch, pociski, aktywny czas, drenaż i wszystkie terminy rozgrywki; UI nadal działa.

Restart czyści aktorów, pociski, pending spawn, zdarzenie areny, cooldowny zdolności, trafienia, intencje wejścia, podświetlenie, stan ochrony, wynik, statystyki, efekty i wszystkie terminy. Zwiększa identyfikator sesji, aby spóźnione callbacki nie zmieniały nowej rundy. Nie resetuje globalnego generatora ActorId do wartości używanych przez stare callbacki. Zablokuj wielokrotne Retry w trakcie resetu.

Ekran wyników pokazuje także lokalny rekord gracza. Rekord jest zapisywany między restartami i kolejnymi uruchomieniami, pozostaje osobny od wyniku bieżącej rundy i nie wpływa na rozgrywkę ani balans.

Jeśli później dodasz hitstop, wszystkie aktywne zegary muszą zatrzymywać się razem. Przywrócenie czasu używa czasu nieskalowanego i jednego właściciela Time.timeScale. Funkcja jest opcjonalna po ukończeniu pętli gry.

## 15. Czytelność i oprawa

Tło #0B1020, gracz #00F0FF, wróg #FF3366, cel/nagroda #FFD166. Wrogie ramy są powiększone wizualnie o 20% bez zmiany kolizji; każdy wróg ma widoczny magentowy obrys. Wskazany cel otrzymuje większy złoty obrys, a atakujący mocny czerwony obrys, gruby kierunkowy telegraph i znacznik miejsca strzału; Heavy pokazuje trzy linie swojej salwy. Grid Surge oznacza czerwony, powiększający się pierścień, Energy Relay cyanowy pierścień. Kolor uzupełniają: inny kształt klas, znacznik gracza i pasek energii celu.

HUD: kompaktowa energia i klasa w lewym górnym rogu, czas i faza na środku, wynik w prawym górnym rogu. Feed celu pokazuj tylko przy namierzonym wrogu; status umiejętności tylko podczas cooldownu/aktywnego Q. Krótki pasek sterowania jest przy dolnej krawędzi. W tutorialu ukryj HUD rundy; mała karta w lewym górnym rogu zostawia widoczny środek areny i przyciemnia tło o 12%. Ekran wyniku i pauzy używa jednego środkowego raportu/menu oraz przezroczystszego tła. Kamera używa łagodnego follow oraz krótkiego impulsu podczas trafień i przejęć. Standardowy wariant łączy post-processing, pulowany ParticleSystem ruchu i uderzeń oraz czytelne sygnały; tryb ograniczonych efektów zmniejsza emisję, impulsy i post-processing, zachowując obrysy, paski energii, telegraphy oraz pierścienie zdarzeń.

Pełny brief i 12 promptów graficzno-dźwiękowych: 05_ART_AUDIO.md. Szczegóły artystyczne nie zmieniają zasad logiki.

## 16. Kryterium decyzji po prototypie

Po maksymalnie 3 h sprawdź: czy transfer jest zrozumiały, czy zmiana ciała daje korzyść taktyczną, czy użytkownik wybiera cel celowo i czy próbuje ponownie po porażce. Gdy wybieranie celu jest trudne, popraw promień/obrys i ogranicz tłok. Gdy gracz zawsze zostaje w jednej klasie, zmień jej prędkość lub broń. Gdy wszystko zależy wyłącznie od energii, wyeksponuj różnicę pozycji i salwy. Dopiero potem dodawaj efekty.

## 17. Źródła i własne założenia

Zasady gry, liczby, budżet czasu i architektura są autorską propozycją do walidacji. Wymagania konkursu i zachowanie platform potwierdzają źródła w 07_SOURCES.md. Ten dokument nie jest wynikiem playtestu ani deklaracją ukończenia projektu.
