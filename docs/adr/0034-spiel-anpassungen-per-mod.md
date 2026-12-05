# ADR-0034: Spiel-Anpassungen per Mod im Spielprozess (zuerst Bloons TD 6)

- **Status:** Angenommen (Spike 2026-12-05 bestanden, siehe unten; Nutzer hat das Kontorisiko nach
  Erklärung des Spiel-Popups akzeptiert)
- **Datum:** 2026-12-05
- **Ergänzt:** [ADR-0020](0020-filter-pro-fenster.md) (Filter pro App), [ADR-0024](0024-intelligent-invertieren.md)

## Kontext
Helle Spiele im Comic-Stil (erstes Ziel: *Bloons TD 6*, `BloonsTD6.exe`, Unity/IL2CPP, Steam-App
960090) blenden und sind für sehbehinderte Menschen schwer zu spielen. Ein ZoomIN-Shader auf dem
Desktop-Bild kennt nur Pixel: Er kann Karte, Figuren, Projektile und Menüs nicht unterscheiden und
muss raten. Raten mit Zustand über mehrere Bilder (wie beim intelligenten Invertieren) zieht bei
schnellen Szenen nach; der Nutzer befürchtet genau das.

Ein Mod im Spiel kennt die Ebenen des Spiels (Kartenmaterial, Bloons, Türme, UI-Canvas) und kann
gezielt nur Karte und Menüs abdunkeln, während Figuren original bleiben.

## Entscheidung (Nutzer, Grilling 2026-12-05)
1. **Weg:** Spiel-Anpassungen sind Teil von ZoomIN und laufen als **Mod im Spielprozess**, nicht als
   Desktop-Shader. Erstes Spiel: Bloons TD 6.
2. **Inhalt BTD6:** Karte (Rasen, Wege, Wasser) dunkel getönt mit erhaltenem Farbton, Menüs/Panels
   dunkel mit heller Schrift, Bloons, Türme und Projektile original; zusätzlich ein heller Umriss
   bzw. Leuchtrand an Bloons.
3. **Erkennung:** mitgelieferte Spieleliste (Programmname → Spiel-Anpassung). ZoomIN schaltet seinen
   eigenen Farbfilter für ein Spiel mit aktiver Anpassung aus (Fensterregel „Kein Filter“ ab Werk),
   damit nichts doppelt wirkt.
4. **Ab Werk an:** Ist die Anpassung eingerichtet, wirkt sie, sobald das Spiel läuft.
5. **Einrichtung durch ZoomIN** (Empfehlung übernommen, offen für Einspruch): Knopf „Spiel-Anpassung
   einrichten“ / „entfernen“. ZoomIN lädt den Mod-Loader **MelonLoader** (Apache-2.0) in einer festen
   Version mit geprüfter SHA-256-Prüfsumme, legt den eigenen Mod dazu, merkt sich jede geschriebene
   Datei und entfernt alles rückstandslos.
6. **Live-Steuerung:** ZoomIN schreibt `UserData\ZoomIN\btd6.json` im Spielordner, der Mod prüft die
   Datei etwa einmal pro Sekunde (Änderungszeit). Ersetzt die ursprünglich geplante Named Pipe: kein
   Thread, keine Verbindung, wirkt auch, wenn ZoomIN nicht läuft (Spike-Entscheidung).
7. **Sicherheit** (Empfehlung übernommen): Mods nur für Spiele einer geprüften **Freigabeliste** ohne
   Anti-Cheat (nie Easy Anti-Cheat, BattlEye, Vanguard o. ä.). Vor der Einrichtung erklärt ein Dialog
   das Risiko für das Spielkonto; ohne Zustimmung wird nichts geschrieben.

## Leitplanken
- ZoomIN liefert **keine** Grafiken, Texte oder Dateien von Ninja Kiwi aus. Der Mod ändert Farben zur
  Laufzeit auf dem Rechner des Nutzers.
- Der Mod ist eigener Code (MIT), getrennt von den vier Schichten (`mods/`), ohne Abhängigkeit von
  ZoomIN-Projekten. Gemeinsam ist nur das Format der Live-Konfiguration (Feld `Version`).
- MelonLoader wird nicht im Repo oder Installer mitgeliefert, sondern bei der Einrichtung geladen.
- Fehlt im Spielordner das Schreibrecht, meldet ZoomIN das („kein Schreibrecht“) und umgeht es
  nicht. Eine Einrichtung mit Adminrechten ist offen; laut Spike ist der Steam-Ordner unter
  `Program Files (x86)` für Benutzer beschreibbar, der Fall also selten.
- Der ZoomIN-Desktop-Shader bleibt Rückfall für Spiele ohne Mod.

## Spike-Ergebnis (2026-12-05, BTD6 58.1, Build 27107919, MelonLoader 0.7.2)
- MelonLoader 0.7.2 (Empfehlung des BTD6-Mod-Helpers) läuft; erster Start erzeugt die
  Interop-Assemblies in wenigen Minuten. Der Spielordner unter `Program Files (x86)\Steam` ist für
  Benutzer beschreibbar (Steam setzt Vollzugriff): **keine Adminrechte** nötig.
- BTD6 erkennt Mods und zeigt bei **jedem Start** das Popup „Modifizierter Client“ (Weiter /
  Abmelden / Spiel schließen). ZoomIN blendet es nicht aus.
- Karte: alles unter dem Wurzelobjekt `Map` (Gelände, Hecken, Bäume), Shader
  `NinjaKiwi/BTD6/UnlitWithDiffuse`, der `_Color` **ignoriert**. Lösung: jede Kartentextur einmal per
  `Graphics.Blit` mit getöntem `Sprites/Default`-Material in eine dunklere `RenderTexture` kopieren
  und tauschen. Affenaue: 4 Texturen, einmalig, danach keine Kosten pro Bild.
- Bloons: `SpriteRenderer` unter `Engine/Objects`, Sortierebene „Bloons“. Rand: Kind-Sprite 1,16×
  mit `GUI/Text Shader` (Silhouette). `SortingLayer.layers` ist aus dem Spiel gestrippt; Unity-Aufrufe
  mit `string`-Parameter (`new GameObject(name)`, `NameToID`, `ScreenCapture`) scheitern an der
  Interop (`MissingMethodException`).
- Menüs: Panels über Sprite-Namen (`MainBGPanelBlueNotches`, `SmallFrameThin`, `BrownInsertPanel` …),
  Farbe × 0,38; dunkle TMP-Texte werden hell. Knöpfe/Icons bleiben.
- Build: Das Mod-Projekt braucht eigene `NullableAttribute`-Typen (CS0656 durch `Il2Cppmscorlib`)
  und lässt sich nur mit installiertem Spiel bauen (Interop-Assemblies aus dem Spielordner).

## Konsequenzen
- ✅ Präzise: Figuren bleiben original, keine Fehlentscheidungen pro Pixel, kein Nachziehen.
- ✅ Keine GPU-Last im ZoomIN-Render-Loop.
- ⚠️ Ninja Kiwi kann Konten mit Mods in Ranglisten/Wettbewerben markieren („flagged“). Der Nutzer
  trägt dieses Risiko nach Warnung selbst.
- ⚠️ Jedes Spiel-Update kann den Mod oder MelonLoader brechen. Der Mod muss bei unbekannten
  Strukturen still nichts tun statt abzustürzen; ZoomIN zeigt „Anpassung wirkt nicht“ an.
- ⚠️ Pro Spiel eigene Arbeit; die Spieleliste wächst nur mit geprüften Spielen.
- ⚠️ Der Mod-Build braucht die von MelonLoader erzeugten IL2CPP-Interop-Assemblies → CI-Frage im Spike.
