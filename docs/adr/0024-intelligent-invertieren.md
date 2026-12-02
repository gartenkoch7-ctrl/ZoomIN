# ADR-0024: Intelligentes Invertieren im Shader

- **Status:** Angenommen (Umsetzung nach Spike); Entscheidung 6, Rückfall `budget`: ersetzt durch [ADR-0032](0032-intelligent-invertieren-ohne-tempo-rueckfall.md)
- **Datum:** 2026-11-06
- **Ergänzt:** [ADR-0020](0020-filter-pro-fenster.md) und [ADR-0023](0023-filter-pro-fenster-titelleiste.md)
  (bleiben gültig)

## Kontext
Der Filter pro Fenster entscheidet hell oder dunkel für das **ganze** Fenster. Viele Fenster sind
gemischt. Ein Beispiel ist die Systemsteuerung im dunklen Windows-Design: eine helle Inhaltsfläche
unter einer dunklen Navigations- und Adressleiste. Beim Invertieren wird diese Leiste hell und
blendet. Die Titelleisten-Logik (ADR-0023) löst das nur für die Titelleiste. Auch der Monitorfilter
(`Strg+Alt+C`) dreht dunkle Flächen heute ins Helle. Der Shader wendet bisher nur eine affine
Farbmatrix je Bereich an und kennt keine Helligkeit der Umgebung.

## Entscheidung (Grilling 2026-11-06)
1. **Neuer Filter** „Invertiert (intelligent)“ (`ColorFilter.InvertedSmart`), wählbar überall, wo
   Filter wählbar sind: Monitor, Automatik-Filter, Regeln je App. Er wirkt im Vollbild-Zoom, in der
   Lupe und im Angedockt-Modus. Das klassische „Invertiert“ bleibt.
2. **Entscheidung je Bildstelle, live:** Ein verkleinertes Umgebungsbild des Desktops (je Monitor,
   nur neu bei geändertem Desktop) liefert die mittlere Helligkeit der Umgebung und ein Maß für
   Farbigkeit und Detailreichtum. Der Shader liest es bilinear in **Quell-Koordinaten** und
   invertiert mit einer weichen Schwelle nur klar helle Umgebungen. Dunkle Bereiche bleiben, und am
   Übergang wird gemischt.
3. **Fotos und Videos** gelten als bunte, detailreiche Umgebung und bleiben original. Ein Schalter
   unter „Erweitert“ ist ab Werk an. Wo invertiert wird, bleibt der **Farbton erhalten** (Matrix wie
   `InvertedKeepHue`).
4. **Kein Flackern:** Ein breiter weicher Bereich statt einer harten Schwelle, dazu eine zeitliche
   Glättung (~150 ms, unabhängig von der Bildrate) über eine kleine Gedächtnis-Textur je Monitor.
5. **Fenster-Einstufung und Titelleiste bleiben.** Sie entscheiden weiter, welche Fenster gefiltert
   werden und wann das Overlay pausiert. Innerhalb wirkt „intelligent“.
6. **Budget und Rückfall:** höchstens 1 ms zusätzliche GPU-Zeit pro Frame bei 1440p auf
   Onboard-Grafik. Fehlt eine GPU-Funktion (Feature-Level 10_0 muss reichen) oder wird das Budget
   gerissen, gilt „Invertiert, Farbton erhalten“. Das wird geloggt und in der Diagnose angezeigt.
7. **Ab Werk:** Der Automatik-Filter wird „intelligent“. Bestehende Einstellungen werden nur
   umgestellt, wenn der Automatik-Filter noch auf dem alten Werkswert „Invertiert“ steht.
   Monitorfilter und App-Regeln bleiben, wie der Nutzer sie gewählt hat.

Schwelle, Umgebungsgröße, Foto-Kriterium und Glättung legt der Spike fest. Sie werden hier
nachgetragen und sind keine Einstellungen.

## Nachtrag Spike (2026-11-06)
- Kachel 16 px, Umfeld 32 px, Probe hell ab Luma 0,55–0,75, Glättung τ = 50 ms.
- Statt einer weichen Schwelle entscheidet jede Kachel **binär** nach Mehrheit und speichert die
  Luma ihres Hintergrunds. Magnify skaliert **kantenerhaltend** hoch: bilinear × Ähnlichkeit von
  Pixel- und Hintergrund-Luma, σ = 0,12. Die weiche Schwelle gab an jeder Kante einen grauen Saum
  (Fehler beim Hovern in der Systemsteuerung). Weich bleibt nur die zeitliche Glättung.
- Foto: Mehrheit eines 64-px-Umfelds bunt (Chroma 0,10–0,25) und Farbstreuung 0,06–0,15; Symbole
  und farbiger Text sind damit keine Fotos (sonst graue Höfe).
- Heller Hintergrund = helle Mehrheit **und** ein einheitlicher Papierton (≥ 6/16 Proben); hell ohne
  Papier ist Seite nur zwischen Papier und Papier/Dunkel, sonst original (Fotos, Symbole im Foto).
  Ein Nachbarschafts-Durchgang (`PhotoFill.hlsl`) füllt Löcher in Fotos. Zeitliche Glättung nur bei
  ähnlichem Hintergrund (Sprung > 0,25 gilt sofort; sonst graue Geister beim Scrollen).
- Hysterese gegen Flackern (Video): Entscheidungen kippen nur bei klarer Evidenz, solange derselbe
  Inhalt dort liegt; Papier-Inseln (ausgebranntes Weiß in Fotos) sind keine Seite.
- GPU auf der RTX 3060 Ti bei 1440p: +0,094 ms pro Frame (Umgebung zwei Schritte 0,071 ms).

## Konsequenzen
- ✅ Gemischte Fenster und der ganze Monitor sehen sauber aus; das gilt auch, wenn sich der Inhalt
  ändert (Navigieren, Scrollen).
- ✅ Icons, Links und Fotos behalten ihre Farben.
- ⚠️ Neuer GPU-Durchgang und neue Texturen je Monitor. Sie werden beim Start oder bei Resize
  angelegt (keine Allokation im Render-Loop) und laufen nur, wenn „intelligent“ irgendwo aktiv ist.
- ⚠️ Saum an Kanten zwischen hell und dunkel, bei hohem Zoom breiter; Text auf mittlerem Grau kann
  Kontrast verlieren.
- ⚠️ Die Palette wächst um einen Eintrag, und ein Eintrag ist nicht mehr nur eine Matrix: Shader und
  `WindowConstants` ziehen mit.
- ⚠️ Kein Gerät mit Onboard-Grafik zum Messen; das Budget wird zunächst hochgerechnet.
- ⚠️ Sichtprüfung durch einen Menschen nötig (Overlay nicht in Screenshots).

## Nachtrag 2026-11-17: Budget zur Laufzeit (M13-Abschluss)
- Befund: Auf dem Rechner des Nutzers (RTX 3060 Ti) fiel „intelligent“ am 2026-11-16 auf „Farbton
  erhalten“ zurück: gemessen 1,68 ms, offline sind es 0,05–0,2 ms. Vermutung: Die Grafikkarte taktet im
  Leerlauf herunter, die Zeitstempel zeigen dann lange Zeiten, ohne dass ein Bild verloren geht. Ein
  einziger Mittelwert über 1 ms schaltete die Funktion bis zum Neustart der Pipeline ab.
- Entscheidung (Nutzer): Das Budget zur Laufzeit ist ein **Anteil der Bildzeit** des Monitors –
  20 % (`SmartBudget`, 3,3 ms bei 60 Hz, 1,4 ms bei 144 Hz; Bildrate aus der Desktop Duplication) –
  und erst **drei Mittelwerte hintereinander** (je 120 Frames) darüber lösen den Rückfall aus. Die
  einmalige Messung des Mehraufwands im Magnify-Durchgang entscheidet nicht allein.
- Das Ziel „≤ 1 ms bei 1440p auf Onboard-Grafik“ bleibt die Auslegungsgrenze für den Shader; belegt
  ist es durch die Hochrechnung (≈ 0,8–0,9 ms). Die echte Onboard-Messung geht als offener Punkt in
  die Release-Tests (M8).

## Nachtrag 2026-12-02: helle Inseln auf dunklen Leisten (Teams-Besprechungsleiste)
- Befund: Ein weißer oder hellgrauer Button (ab ca. 28 px, abgerundet, antialiased) auf einer dunklen
  Leiste galt als Seite (Papier) und wurde invertiert: Fläche schwarz, Rand fleckig, weil die
  Randtexel der dunklen Seite folgen, die Mitte der hellen.
- Entscheidung (Grilling 2026-12-02): `PhotoFill.hlsl` erkennt **Inseln**. Eine helle Texel ist eine
  Insel, wenn in allen vier Richtungen innerhalb von 4 Texeln (waagerecht) bzw. 3 Texeln (senkrecht)
  eine Grenze liegt – dunkel oder Foto. Inseln bleiben original (Gewicht 0). Seiten, Textfelder und
  Streifen lassen mindestens eine Richtung offen und werden weiter invertiert.
- Ruhe: War die Texel zuvor original, wird die Reichweite um 1 Texel größer (Hysterese); zusammen mit
  der bestehenden Glättung bleibt die Entscheidung in bewegtem Inhalt stabil. Harte Sprünge gelten wie
  bisher sofort.
- Schalter „Genaue Symbolerkennung“ (Filter-Seite, `AppSettings.PreciseIcons`, ab Werk an). Aus =
  bisheriger Algorithmus. Reine Pixel-Heuristik, keine UI Automation.
- Kosten: höchstens 18 zusätzliche Texel-Ladevorgänge je heller Texel (14 ohne Hysterese) auf dem 160 × 90-Raster, nur im
  Durchgang `PhotoFill`; Konstantenpuffer unverändert 32 B (`IconIslands` ersetzt ein Füllfeld).
- Grenzen: Der Bildschirmrand gilt nicht als Grenze (Buttons näher als 64/48 px am Rand werden wie bisher invertiert). Die Hysterese hebt die Breite von 8 auf 10 Texel, wenn die Texel vorher original war. Gitterlinien in Tabellen sind meist hell und zählen nicht als dunkle Grenze. Ein weißes Textfeld in einer dunklen Leiste, das breiter als 8 Texel ist, wird weiter
  invertiert; sehr kleine helle Fenster (Dialog unter ca. 64 × 48 px) bleiben original.
- Tests: `SmartInvertPillTests`, `SmartInvertIconTests`. Sichtprüfung in einem Teams-Testmeeting offen.
