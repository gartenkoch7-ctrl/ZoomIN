# Spiel-Anpassungen (M20, ADR-0034)

Helle Spiele bekommen eine eigene Anpassung als Mod im Spielprozess (MelonLoader). Erstes Spiel:
*Bloons TD 6*. Entscheidung und Leitplanken: [ADR-0034](../adr/0034-spiel-anpassungen-per-mod.md),
Plan: [M20](../plan/m20-spiel-anpassungen.md). Ergebnisse des Spikes stehen unten unter „Mod-Seite“.

## ZoomIN-Seite

### Spieleliste
- `Core/Games/GameCatalog`: geprüfte Spiele ohne Anti-Cheat. BTD6: Id `btd6`, Steam-App `960090`,
  Programm `BloonsTD6.exe`, Mod `ZoomIN.Mods.Btd6.dll`, Live-Konfiguration `btd6.json`.
- Ein Spiel der Liste startet beim Filter pro Fenster mit „Kein Filter“ (wie Foto- und Video-Apps,
  `WindowFilterPresets.ChoiceWithoutRule(kind, adaptationActive)`), damit ZoomINs Farbfilter nicht
  doppelt wirkt – **nur solange seine Anpassung installiert und aktiv ist** (ADR-0034,
  Entscheidung 3). Eine Regel des Nutzers gewinnt weiterhin.
- Auch bei **ausgeschaltetem** Filter pro Fenster bleibt ein angepasstes Spiel ohne ZoomINs
  Farbfilter: `WindowFilterResolver.Resolve` gibt seinen Fenstern dann `WindowPalette.Original`
  (Prüfung `WindowFilterPresets.IsAdaptedGame`: Name in `AdaptedGames` **und** in `GameCatalog`),
  allen anderen Fenstern den Monitorfilter. Regeln des Nutzers gelten dann nicht – sie gehören zum
  Filter pro Fenster. Damit das wirkt, folgt der `WindowTracker` den Fenstern, solange
  `WindowFilterOptions.TracksWindows` gilt (`Enabled` oder `AdaptedGames` nicht leer); gemessen
  wird dabei nichts (`NeedsMeasurement` verlangt den eingeschalteten Filter), Kosten nur die
  Fensterliste nach Fensterereignissen. Popups des Spiels erben `Original` von ihrem Besitzer.
- Woher der Filter das weiß, ohne pro Fensterentscheidung auf die Platte zu schauen: In
  `settings.json` merkt sich `Games.Btd6.Installed` den zuletzt gesehenen Stand (gesetzt nach
  Installieren/Entfernen, beim Öffnen der Seite „Spiele“ und beim Start durch
  `App/Games/GameInstallCheck`). Daraus baut
  `GameOptions.AdaptedProcesses()` die Programmnamen, die als `WindowFilterOptions.AdaptedGames`
  (nicht gespeichert) beim Start und bei jeder Änderung (`App/Games/GameAdaptationSettings`) in den
  Filter gehen.
- Startprüfung (`GameInstallCheck`, aus `StartupNotices.Start`): liest Spielordner und Mod-Status im
  Hintergrund, speichert eine Änderung auf dem UI-Thread (nicht, solange ein Installieren/Entfernen
  der Seite läuft). Grund: Ein Mod, der an ZoomIN vorbei installiert wurde (von Hand, beim
  Entwickeln), stand als `Installed = false` – BTD6 bekam „Invertiert (intelligent)“ obendrauf, bis
  jemand die Seite öffnete (Beobachtung 2026-12-05). Wird das Spiel während ZoomIN läuft an ZoomIN
  vorbei geändert, gilt der alte Stand bis zum nächsten Start oder Öffnen der Seite.

### Spiel finden (`Platform/Games/SteamGameLocator`)
1. Steam-Ordner aus `HKCU\Software\Valve\Steam`, Wert `SteamPath` (Schrägstriche, wird normalisiert).
2. Bibliotheken: der Steam-Ordner selbst plus alle `"path"`-Einträge aus
   `<steam>\steamapps\libraryfolders.vdf` (KeyValues-Text, Backslashes doppelt maskiert).
3. Das Spiel liegt in der Bibliothek mit `steamapps\appmanifest_960090.acf`; Ordner =
   `<lib>\steamapps\common\<installdir>`. Zählt nur, wenn `BloonsTD6.exe` dort liegt.
- Das Lesen der Texte ist reine Logik in `Core/Games/SteamLibraryParser` (getestet). Ein
  `installdir` mit `\`, `/`, `:` oder `..` wird verworfen.

### Installieren (`Platform/Games/GameModInstaller`)
- Nur nach Zustimmung im Warndialog (Hinweis „Modifizierter Client“, mögliche Markierung des
  Kontos durch Ninja Kiwi, eigenes Konto oder abgemeldet spielen, Download von MelonLoader, alles
  entfernbar).
- Abgelehnt, solange `BloonsTD6.exe` läuft, und wenn `GameMods\ZoomIN.Mods.Btd6.dll` neben
  `ZoomIN.exe` fehlt. Die DLL kopiert `ZoomIN.App.csproj` nur, wenn sie gebaut ist
  (`mods\ZoomIN.Mods.Btd6\bin\Release\net6.0\`); sie lässt sich nur auf einem Rechner mit BTD6 bauen.
- Liegt schon `version.dll` oder `MelonLoader\` im Spielordner, gehört der Loader jemand anderem:
  kein Download, nur unser Mod. Sonst lädt ZoomIN
  `MelonLoader.x64.zip` v0.7.2 nach `%LocalAppData%\ZoomIN\games\`, prüft SHA-256
  `5cedb66d…a1f7` (`MelonLoaderRelease`) und entpackt erst dann. Falsche Prüfsumme → Datei gelöscht,
  nichts geschrieben. Eine passende Datei im Cache wird wiederverwendet.
- Entpacken überschreibt nie eine vorhandene Datei; Einträge außerhalb des Spielordners werden
  übersprungen. Unser Mod nach `Mods\` (eigene Datei, wird bei erneuter Installation ersetzt).
- Manifest `UserData\ZoomIN\install.json`:
  `{ "Version": 1, "LoaderInstalledByZoomIN": bool, "Files": [...], "PreexistingPaths": [...] }`
  (relative Pfade). `PreexistingPaths`: welche von `Mods\`, `Plugins\`, `UserLibs\`, `UserData\`,
  `UserData\MelonPreferences.cfg`, `UserData\Loader.cfg` vor unserem Loader schon da waren – die
  rührt ZoomIN beim Entfernen nie an. Fehlt das Feld (ältere Manifeste): nichts vorher da. Bei erneuter
  Installation bleibt ein von ZoomIN installierter Loader „unserer“.
- Schlägt etwas fehl (jede Ausnahme), entfernt ZoomIN sofort, was es bis dahin geschrieben hat
  (`ModRemovalPlan.ForRollback`): bei einer Erstinstallation nur die geschriebenen Dateien,
  `UserData\ZoomIN\` und – nur mit eigenem Loader – `MelonLoader\` sowie Datenordner, die vorher
  nicht da waren und jetzt leer sind (keine von MelonLoader erzeugten Dateien: es lief noch nicht).
  Liegt schon eine frühere Installation vor, gehen nur neu
  geschriebene Dateien; `UserData\ZoomIN\` mit dem alten Manifest und unsere Mod-Datei (ersetzt,
  gehört uns ohnehin) bleiben – die frühere Installation bleibt intakt.
- Je Spiel läuft höchstens ein Installieren/Entfernen (`GameOperationGate`); ein zweiter Aufruf
  bekommt `Busy`. Eine Seite, die währenddessen neu geöffnet wird, wartet auf den laufenden Vorgang
  (`IGameModInstaller.Pending`).
- Lässt sich nicht prüfen, ob das Spiel läuft (Prozessliste nicht lesbar), lehnt ZoomIN ab (`Failed`).
- Kann die Live-Konfiguration nach der Installation nicht geschrieben werden: `ConfigNotWritten`
  (installiert, Hinweis: „Aktiv“ aus- und einschalten).
- Schlägt das Schreiben beim Umschalten von „Aktiv“ fehl, ist die Einstellung trotzdem gespeichert;
  die Karte zeigt einen Hinweis, nochmals umzuschalten. Fehlertexte beim Entfernen sind eigene
  (`Games.Result.Uninstall.*`: Anpassung ggf. noch teilweise da), beim Installieren neutral
  („Der Spielordner bleibt, wie er war“).
- **Aktualisieren:** Weicht die Mod-Datei im Spielordner von der in `GameMods\` ab (Länge + SHA-256),
  zeigt die Seite „Aktualisieren“; das installiert erneut (ohne neuen Warndialog).
- ⚠️ Kein Schreibrecht im Spielordner (z. B. Steam unter `Program Files`): Ergebnis
  `AccessDenied` mit Hinweis, **keine** Erhöhung auf Adminrechte (noch offen, siehe ADR-0034).

### Entfernen
Reine Entscheidung in `Core/Games/ModRemovalPlan` (getestet), in dieser Reihenfolge:
1. Dateien aus dem Manifest (unsichere Einträge fallen weg); mit eigenem Loader immer auch
   `version.dll` und die von MelonLoader beim ersten Start erzeugten `UserData\MelonPreferences.cfg`
   und `UserData\Loader.cfg` – außer sie stehen in `PreexistingPaths` (⚠️ unverifiziert, ob 0.7.2
   dort noch mehr anlegt).
2. Ganze Ordner: `UserData\ZoomIN\`, mit eigenem Loader auch `MelonLoader\` (MelonLoader erzeugt
   dort beim ersten Start viele Dateien).
3. Nur mit eigenem Loader: `Mods\`, `Plugins\`, `UserLibs\`, `UserData\` – nur wenn sie dann leer sind
   und nicht in `PreexistingPaths` stehen.
- Fremder Loader: nur unser Mod und `UserData\ZoomIN\`; deren Ordner bleiben, auch wenn leer.
- Unlesbares Manifest: nur unser Mod und `UserData\ZoomIN\`.
- Abgelehnt, solange das Spiel läuft.

### Live-Konfiguration
`UserData\ZoomIN\btd6.json`, atomar geschrieben (Temp-Datei + Verschieben), nach der Installation
und bei jedem Umschalten auf der Seite „Spiele“:
`{ "Version": 1, "Enabled": true, "MapDarkness": 0.42, "Panels": true, "Outline": true, "Track": true, "CursorScale": 1 }`.
Der Mod liest die Datei etwa einmal pro Sekunde. In `settings.json` steht
`Games.Btd6 { Enabled, MapDarkness, CursorScale, Installed }` (für alle Profile gleich, ab Werk an, 0,42, 1).
- `CursorScale`: Zeigergröße im Spiel, 1–4 (ZoomIN und Mod begrenzen gleich, ungültig → 1). 1 = Zeiger
  des Spiels; darüber zeichnet der Mod einen eigenen (siehe „Großer Zeiger“). Neues Feld ohne
  Versionssprung: ein älterer Mod ignoriert es, ein neuer Mod nimmt ohne Feld 1.
- `MapDarkness` ist trotz des Namens (Vertrag mit dem Mod) ein **Helligkeitsfaktor** der Karte:
  1 = original, kleiner = dunkler, 0,15–1 (ZoomIN und Mod begrenzen gleich), ab Werk 0,42.
- `Panels` (Menüs dunkel), `Outline` (heller Rand an Bloons) und `Track` (helles Band entlang der
  Strecke) sind vorerst immer an.

### Einstellungsseite „Spiele“
- Menüpunkt nach „Farbfilter“, Glyph `E7FC`. Je Spiel eine Karte: Symbol des Spiels (zur Laufzeit
  aus der installierten `BloonsTD6.exe` gelesen, `StorageFile.GetThumbnailAsync`; nie im Repo, wegen
  Urheberrecht; sonst ein Glyph), Status („Spiel nicht gefunden“, „Anpassung nicht installiert“,
  „… installiert“, „… installiert, aber aus“), „Installieren“/„Aktualisieren“/„Deinstallieren“,
  Schalter „Aktiv“, Kurzbeschreibung. Unerwartete Fehler der Knöpfe werden geloggt (1803) und als
  „hat nicht geklappt“ angezeigt. Scheitert das Öffnen der Seite selbst: Log 1804 und ein Hinweis
  oben auf der Seite; ein unlesbares Symbol lässt still den Glyph stehen.
- Regler „Zeigergröße im Spiel“ (1–4 ×, Schritt 0,25, wie „Zeigergröße ohne Zoom“ auf der Seite
  „Zeiger“), nur sichtbar, wenn die Anpassung installiert ist, bedienbar wie „Aktiv“. Jede Änderung
  wird gespeichert, geloggt (1807) und sofort in die Live-Konfiguration geschrieben (Nutzerwunsch
  2026-12-05: großer Zeiger, auch über den Knöpfen im Spiel).
- Telemetrie: App 1800–1819, Platform 2980–2999, Abläufe `zoomin.games.*` – siehe
  [telemetrie.md](telemetrie.md). Keine Pfade in Logs (enthalten den Benutzernamen).

## Mod-Seite (`mods/ZoomIN.Mods.Btd6`, Spike 2026-12-05, BTD6 58.1, MelonLoader 0.7.2)

### Aufbau
- `Btd6Mod`: liest die Live-Konfiguration (`ConfigWatcher`, Änderungszeit alle 60 Bilder) und ruft
  fünf Teile auf. Wirft ein Teil eine Ausnahme, setzt der Mod dessen Änderungen zurück und schaltet nur diesen Teil ab (Log
  „… switched off“), das Spiel läuft weiter.
- `MapDarkener`: Karte und Kulisse des Hauptmenüs dunkler, Farbton bleibt.
- `PanelDarkener` + `PanelNames`: Menü-Panels dunkel, dunkle Schrift hell.
- `BloonOutline`: heller Rand hinter jedem Bloon.
- `TrackOutline` + `TrackField`: Band entlang der Bloon-Strecke (gelber Rand, dunkle Kontur, leicht
  helle Füllung), als Distanzfeld-Textur.
- `CursorOverlay` + `ArrowShape`: großer Zeiger (siehe unten).

### Großer Zeiger
- Das Spiel setzt seinen Zeiger selbst (`Cursor.SetCursor`, Hardware-Zeiger) und hat eigene
  Zeigergrößen in seinen Einstellungen (Namen `standardCursorToggle`, `largeCursorToggle`,
  `xLargeCursorToggle` in `Assembly-CSharp`, eigene Beobachtung BTD6 58.1). Der Mod ersetzt den
  Zeiger nicht, sondern blendet ihn aus (`Cursor.visible = false`, jedes Bild, weil das Spiel ihn
  wieder einschalten kann) und zeichnet darüber einen eigenen.
- Eigener Zeiger: weißer Pfeil mit schwarzem Rand, 256×256-Textur mit Mipmaps (trilinear; der Pfeil wird bis 9× verkleinert) aus einem vorzeichenbehafteten
  Abstand zum Umriss (`ArrowShape`, glatt in jeder Größe), `RawImage` ohne Raycast (nimmt keine
  Klicks) auf einem eigenen `ScreenSpaceOverlay`-Canvas mit `sortingOrder` 32767 → über Karte,
  Knöpfen und Popups. `DontDestroyOnLoad`, Textur `HideAndDontSave` (Szenenwechsel).
- Größe: 22 Einheiten × Faktor × Bildschirmhöhe / 1080 Pixel; bei 1× wäre das etwa ein normaler
  Windows-Pfeil auf 1080p. Spitze = Pivot, Position = `Input.mousePosition` (Legacy-Input ist im
  Spiel aktiv: `UnityEngine.InputLegacyModule` steht in `ScriptingAssemblies.json`).
- Im Spiel geprüft (2026-12-05, 1080p, Probe `screen`): Hauptmenü und Kartenauswahl zeigen den
  Pfeil über allem; 3× → 4× → 1× wirkt live binnen etwa einer Sekunde, bei 1× ist der eigene Pfeil
  weg. Der Hardware-Zeiger des Spiels ist in `screen` nie zu sehen, nur der eigene Pfeil.
- Maus außerhalb des Spielfensters: eigener Zeiger aus, `Cursor.visible = true`. Zeigergröße 1 oder
  Anpassung aus: nichts ausgeblendet, das Spiel zeigt seinen Zeiger.

### Wie die Karten gebaut sind
- Wurzelobjekt `Map` (im Spiel) bzw. `MainMenuWorld` (Hauptmenü). Alles darunter ist Kulisse;
  Bloons, Türme und Geschosse liegen unter `Engine/Objects`.
- Gelände, Hecken, Bäume: Shader `NinjaKiwi/BTD6/UnlitWithDiffuse` (ignoriert `_Color`) bzw.
  `Universal Render Pipeline/Unlit`, wenige große Texturen (Affenaue: 4; Hauptmenü: Hintergrund-
  Ebenen 1024×512 für Sand, Palmen, Hütten, Hügel).
  → Jede Textur einmal per `Graphics.Blit` mit getöntem `Sprites/Default` in eine `RenderTexture`
  kopieren und im Material tauschen. Keine Kosten pro Bild.
- Wasser und Brandung: Shader-Graphs (`Shader Graphs/WaterPanning`, `Shader Graphs/ShoreFoam`) ohne
  Haupttextur; Farbe kommt aus Eigenschaften wie `_Light_Water_Colour`, `_Medium_Water_Colour`,
  `_Dark_Water_Colour`. → `ColourTint` skaliert alle Farb-Eigenschaften (RGB × Faktor, Alpha
  bleibt). **Nur** bei `Shader Graphs/…`: das eingebaute `Sprites-Default` ohne Textur teilen sich
  auch Bloons und Türme.
- Figuren im Hauptmenü (Affen, Truhe) nutzen `NinjaKiwi/SimpleUnlitOutline` und bleiben original.
- Offen: einzelne Grasbüschel auf der Karte bleiben hell (eigene Renderer, noch nicht zugeordnet).

### Menüs (die blauen Popups mit weißer Schrift)
- Panels erkennt der Mod am Sprite-Namen (`MainBGPanelBlueNotches`, `SmallFrameThin` (blau
  eingefärbt), `BrownInsertPanel`, `InsertPanelWhiteRound`, `SmallSquareWhite` …), Ausschlüsse für
  Knöpfe, Icons, Sterne, Medaillen. `Image.color` × 0,38. Weiße Schrift bleibt weiß und steht jetzt auf dunklem Grund.
- **Texte reines Weiß** (`TextColours`, 2026-12-05): grau (0,5 / 0,926), dunkel (Maximum < 0,5)
  oder gedeckt (Sättigung < 0,65, z. B. Braun 0,808/0,608/0,337) → `(1, 1, 1)`. Das frühere Hellgrau
  des Mods (0,92/0,94/0,97) sah nicht sauber aus. Signalfarben bleiben: Grün (Preise, XP), Gold
  (Kosten), Gelb (Bänder), Rot. Gemessen mit Probe-Befehl `texts`: keine Farb-Tags im Text, keine
  Vertex-Verläufe, keine animierten Textfarben in Hauptmenü, Affenauswahl, Upgrade-Ansicht,
  Schwierigkeit und im Spiel (Sandkasten).
- Setzt das Spiel eine Farbe neu, wendet der Mod sie erneut an; beim Ausschalten setzt er nur
  zurück, was noch seine Farbe trägt.
- **Fast schwarz (× 0,1, Wunsch des Nutzers 2026-12-05):** blaue Knöpfe (`BlueBtn`,
  `BlueBtnSquare`, `BlueBtnCircleSmall`, `BlueBtnLong` – weiße Schrift auf Hellblau war schlecht
  lesbar), die Klassen-Felder hinter den Affen in der Turmliste (`TowerContainerPrimary/Military/
  Magic/Support/Hero`, ab Werk weiß/grün/lila/gold) und die blauen Kacheln der Upgrade-Ansicht
  (`UpgradeContainerBlue`), dazu die Klassen-Reiter der Affenauswahl (`PrimaryBtn`,
  `MilitaryBtn`, `MagicBtn`, `SupportBtn`). Die Icons darauf bleiben original und heben sich
  sauber ab. Gesperrte Felder tragen das Material `GrayscaleUI` – Farbe × 0,1 wirkt dort gleich.
- **Animierte Grafiken** (`DrivenColours`): Die Upgrade-Kacheln und `TowerContainerPrimaryLarge`
  bekommen ihre `Image.color` jedes Bild vom Spiel neu gesetzt (im Test 2026-12-05 blieb die Farbe
  trotz Mod bei 1,0). Erkennung: Beim nächsten Durchlauf steht wieder genau die Originalfarbe da.
  Dann dunkelt der Mod über `CanvasRenderer.SetColor` ab (multipliziert mit der Grafikfarbe, von
  der Animation unberührt). Ein Knopf-Übergang (`CrossFadeColor`) setzt diese Farbe ebenfalls;
  dann wird sein Wert das neue Original. Log: „UI: n effect(s) hidden, m animated graphic(s)
  darkened“ (in der Upgrade-Ansicht 16).
- **Ausgeblendet** (`EffectHider`, Komponente `enabled = false`, nicht Alpha, weil das Spiel die
  Farbe der Sterne animiert): `GodRay`, `GodRaySmallUi`, `paragonpattern01/02`,
  `GlowSkillStarParagon(Text)` – gilt überall, betrifft vor allem die Upgrade-Ansicht
  (`TowerUpgradesUI`), aber auch Strahlen im Hauptmenü. Auswahlrahmen (`…GlowOutline…`) bleiben.
  Beim Ausschalten schaltet der Mod sie wieder ein (auch eins, das das Spiel inzwischen selbst
  ausgeschaltet hätte – bei reiner Deko hingenommen).
- Außerdem ausgeblendet, nur bei **ganzem** Namen (ohne „(Clone)“): `GlowyStar` (Glitzersterne,
  ~80 je Bildschirm), `SparkleUI`, `GlowUi` (cyanfarbener Schein), `SmallSquareGlow` (pulsierender
  Schein, Alpha 0,02–0,55). `SmallSquareGlowOutline` (Auswahl) bleibt.
- **Signalknöpfe** `GreenBtn…`, `RedBtn…`, `YellowBtn…`, `OrangeBtn…`: Rolle `Panel` (dunkler, Farbton
  bleibt), damit die weiße Schrift darauf lesbar ist.
- **Icons** (Name endet auf `Icon` oder `Portrait`, z. B. `DartMonkeyIcon(Clone)`, `CoinIcon`,
  `Sheriff1Portrait`): Farbe bleibt, `IconOutliner` hängt eine `UnityEngine.UI.Outline` an (weiß,
  Alpha 0,85, Abstand 1,5). Ihr eigener Rand ist dunkel und verschwand auf den schwarzen Kacheln.
  Icons mit eigenem `Shadow`/`Outline` des Spiels bleiben unberührt; beim Ausschalten oder wenn das
  Spiel das Sprite tauscht, wird die Komponente zerstört. Im Spiel (Affenaue) ≈ 75 Icons.
- Rollen nach Namen in `PanelNames.RoleOf` (`UiRole`: `Keep`, `Panel`, `Black`, `Hide`, `Icon`);
  Reihenfolge: Schwarz, Ausblenden, Signalknopf, Icon, dann Panel/Keep.
- Ab 2026-12-05 bekommt BTD6 keinen ZoomIN-Filter mehr, sobald die Anpassung installiert ist – auch
  wenn sie an ZoomIN vorbei kopiert wurde und ZoomIN neu startet (`GameInstallCheck`). „Installiert“
  heißt: ZoomINs `UserData/ZoomIN/install.json` liegt im Spielordner. Ein von Hand kopierter Mod
  hat sie nicht – einmal über die Seite „Spiele“ installieren.

### Strecke
- Pfade aus `InGame.instance.bridge.Simulation.map.mapModel.paths[].points[].point` (`SMath.Vector3`,
  Simulations-Einheiten). Unity-Welt = (x, z, −y), am Bildschirm geprüft.
- **Distanzfeld** (`TrackField`): eine Textur über den Boden der Strecke (0,25 Sim-Einheiten je
  Texel, höchstens 4096 je Seite). Jedes Texel färbt sich nach dem Abstand zum nächsten Pfad:
  außen dunkle Kontur (1,06), dann gelber Rand (2,66), innen schwach hell; Übergänge über ein
  Texel weich. Gezeichnet als **ein** Viereck (`MeshRenderer`, `Sprites/Default`,
  `HideAndDontSave`) in Höhe max(z) + 0,5. Einmal pro Karte gebaut (Zeiger der Karte alle 30
  Bilder geprüft), nichts pro Bild; Textur und Mesh werden beim Kartenwechsel zerstört.
- Warum kein `LineRenderer` mehr: Als Linien liefen die gelben Ränder quer über Kreuzungen, und die
  Füllung lag doppelt. Linien an Kreuzungen zu kappen ließ bei flachen Kreuzungswinkeln schiefe
  Enden und Keile ohne Füllung (Karte 2). Das Distanzfeld ist die Vereinigung aller Pfade:
  Kreuzungen, Abzweige und gemeinsame Stücke kommen bei jedem Winkel sauber, die Füllung genau
  einmal, Kurven und Enden rund (Beobachtung 2026-12-05, Karten 1–3 geprüft).
- Breite der Strecke auf Affenaue ≈ 15 Sim-Einheiten, Band 17 (halbe Breite 8,5).
- Karte 3 hat 8 Pfade und Höhe bis 2; Felsen und Brücken der Spielgrafik liegen über dem Band.
- Textur auf Karten 1–3 bis ca. 1700×1600 Texel (≈ 11 MB RGBA), Aufbau beim Laden der Karte.
- **Grasbüschel** (`GrassUnderTrack`): 3D-Meshes unter `Map/Environment/Grass/<Büschel>/Grass@Wave/
  NonKeyableGrp/Grass` (Sortierung Default:0), höher als das Band und deshalb darüber gezeichnet.
  Büschel, die das Band berühren (Name „grass“ im Pfad, Ausdehnung < 30, Oberkante über dem Band),
  werden am Büschel-Objekt (höchster Elternteil mit nur diesem Renderer, über der Wellen-Animation)
  in y auf 2 % gestaucht, notfalls unter das Band gesenkt. Die Kamera sieht die Halme von der
  Seite, flach sind sie praktisch unsichtbar; Büschel neben dem Band bleiben. Zurückgesetzt bei
  Kartenwechsel oder wenn das Band ausgeht. Affenaue: 11 Büschel.
- Braucht eine Referenz auf `Assembly-CSharp.dll` (Interop des Spielcodes).

### Bloon-Rand
- Bloons: `SpriteRenderer`, Sortierebene „Bloons“. Rand = Kind-Objekt mit gleichem Sprite, 1,16×,
  Shader `GUI/Text Shader` (nur Alpha → Silhouette), Farbe (1, 1, 0,92, 0,9), eine Ebene dahinter.
  Folgt dem Sprite, solange der Bloon sichtbar ist (`isVisible`); Bloons werden vom Spiel
  wiederverwendet, unsichtbare kosten nur einen Aufruf pro Bild.
- Offen: Am Spawnpunkt am Kartenrand ist kurz ein weißer Rand ohne Bloon zu sehen (der Bloon ist
  dort schon „sichtbar“, sein Bild aber noch nicht). Kosmetisch, noch nicht behoben.

### Eigenheiten der IL2CPP-Interop (wichtig für jede Änderung)
- Unity-Aufrufe mit `string`-Parameter scheitern teils mit `MissingMethodException`
  (`new GameObject(name)`, `SortingLayer.NameToID`, `ScreenCapture`). Funktionieren:
  `GameObject.Find`, `Shader.Find`, `Material.HasProperty`. Wo möglich über Ids arbeiten
  (`Shader.GetPropertyNameId`, `Material.GetColor(int)`).
- `SortingLayer.layers` ist gestrippt → Ebenen-Id vom ersten Bloon-Sprite lesen.
- **`UnloadUnusedAssets` beim Szenenwechsel** zerstört
  - selbst erzeugte Materialien/Texturen, die gerade niemand nutzt (C#-Hülle bleibt, Zugriff →
    `NullReferenceException`) → eigene Objekte mit `HideFlags.HideAndDontSave`;
  - ausgetauschte Originaltexturen (Zurücksetzen zeigte weiße Palmen) → Originale während des
    Tauschs mit `HideFlags.DontUnloadUnusedAsset` schützen, beim Zurücksetzen alte Flags wieder.
- `Il2Cppmscorlib` verdeckt die Nullable-Attribute (CS0656) → eigene Attribute im Mod
  (`CompilerAttributes.cs`).
- Unity-Objekte auf `null` immer mit `==` prüfen (Unity-Gleichheit), nicht mit `??=`.

### Testen ohne Maus
Das Spike-Werkzeug `mods/spike/Btd6Probe` (nicht ausgeliefert) liest Befehle aus
`UserData\ZoomINProbe\cmd.txt`: `dump`, `buttons`, `click <Pfad oder Beschriftung>`,
`props <Pfadteil>` (Shader-Eigenschaften), `blit`, `panels`. `texts` schreibt jede sichtbare TMP-Schrift mit
Farbe, Farb-Tags, Verlauf, Materialfarben und Änderung seit dem letzten Aufruf nach `texts.txt`
(enthält Spieltexte, auch den Kontonamen im Modding-Popup – nicht weitergeben). Damit lässt sich das Spiel per Skript
bis in eine Karte steuern, wenn ein anderes Fenster vor dem Spiel liegt.
- `shot`: rendert die Kameras nach `UserData\ZoomINProbe\shot.png` (ein Bildschirmfoto des
  DX12-Fensters von außen ist schwarz, wenn das Spiel verdeckt ist).
- Nach einem Neustart fragt das Spiel „Spielstand überschreiben?“ →
  `click CommonPopup(Clone)/AnimatedObject/Layout/Buttons/ConfirmButton`.
