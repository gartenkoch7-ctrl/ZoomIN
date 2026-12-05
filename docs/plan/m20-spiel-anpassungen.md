# M20 – Spiel-Anpassungen (zuerst Bloons TD 6)

**Ziel:** Helle Comic-Spiele werden barrierefrei, ohne ihre Farben zu verlieren: Die Karte wird
dunkel, Menüs dunkel mit heller Schrift, Figuren bleiben bunt und heben sich klar ab. ZoomIN
erkennt das Spiel selbst und richtet die Anpassung auf Knopfdruck ein.

**Demo:**
- ZoomIN-Einstellungen → „Spiele“ → Bloons TD 6 wird als installiert erkannt → „Einrichten“ →
  Warnung zum Spielkonto bestätigen → fertig.
- BTD6 starten, Karte „Monkey Meadow“: Rasen dunkelgrün, Weg dunkelbraun, Upgrade-Panel dunkel mit
  heller Schrift, Bloons original mit hellem Umriss. Kein Nachziehen bei schnellen Runden.
- Kurzbefehl in ZoomIN → Anpassung live aus/an. ZoomIN-Farbfilter wirkt nicht doppelt.
- „Entfernen“ → Spielordner wieder wie vorher (Datei-Liste geprüft).

**Voraussetzungen:** [ADR-0034](../adr/0034-spiel-anpassungen-per-mod.md) (nach dem Spike angenommen).
**Herkunft:** Nutzerwunsch und Grilling 2026-12-05.

## Gemeinsame Entscheidungen (Grilling 2026-12-05)
| Thema | Entscheidung |
|---|---|
| Weg | Mod im Spielprozess (MelonLoader), kein Desktop-Shader – Nutzer, nach Abwägung der Risiken |
| BTD6-Inhalt | Karte + Menüs dunkel (Farbton bleibt), Figuren original, heller Umriss an Bloons |
| Erkennung | mitgelieferte Spieleliste (Programmname, Steam-App-ID) |
| Ab Werk | an, sobald eingerichtet |
| Einrichtung | ZoomIN per Knopf, MelonLoader in fester Version mit SHA-256, rückstandslos entfernbar (Empfehlung) |
| Steuerung | live über `UserData\ZoomIN\btd6.json` (der Mod prüft sie ~1×/s; ersetzt die Named Pipe, Spike), ZoomIN-Filter für das Spiel automatisch aus (Empfehlung) |
| Sicherheit | Freigabeliste ohne Anti-Cheat, Warndialog mit Zustimmung (Empfehlung) |

## Schritt 1 – Spike (Stufe 4, Fable/Opus `high`)
Ergebnis in `docs/kb/spiel-anpassungen.md`, danach ADR-0034 annehmen oder verwerfen.
- [x] Welche MelonLoader-Version läuft mit der aktuellen Steam-Version von BTD6? Ladezeit, Absturz?
- [x] Wo liegt die Karte (Renderer/Material/Textur)? Lässt sich der Farbton zur Laufzeit ändern
  (Material-Farbe, eigene Textur-Kopie per `RenderTexture`, eigenes Shader-Bundle)?
- [x] UI: Welche `Image`/`TMP_Text`-Komponenten bilden Panels und Schrift? Reicht Umfärben per
  `color`, oder braucht es Sprite-Austausch?
- [x] Bloons: eigener Renderer/Layer? Wie kommt ein Umriss dazu (zweiter Renderer, Shader, Sprite)?
- [ ] Bildrate mit Mod vs. ohne (gleiche Runde, gleiche Stelle).
- [x] Markiert Ninja Kiwi das Konto schon beim Laden von MelonLoader oder erst in bestimmten Modi?
  Quellen sammeln (öffentliche Aussagen von Ninja Kiwi).
- [x] Build: Lässt sich der Mod gegen die Interop-Assemblies bauen, ohne sie ins Repo zu legen
  (Referenz-Stubs, lokaler Pfad, CI überspringt das Projekt)?
- [x] Schreibrechte: Liegt BTD6 in `C:\Program Files (x86)\Steam\…` → Adminrechte nötig?

Spike-Code liegt auf `spike/m20-btd6-mod` (`mods/spike/Btd6Probe`, nur Werkzeug, wird nicht ausgeliefert).
Ergebnis (2026-12-05): bestanden, Details in ADR-0034 „Spike-Ergebnis“. Konto-Frage: BTD6 zeigt bei jedem
Start selbst das Popup „Modifizierter Client“ (Markierung möglich); Nutzer akzeptiert. Bildrate: keine
Kosten pro Bild für die Karte; die UI-Suche läuft alle 6 Bilder, Messung offen.

## Features (nach dem Spike im Detailplan)
| ID | Feature | Projekt/Ordner |
|---|---|---|
| S1 | Spieleliste + Erkennung (Prozess, Steam-Bibliotheken, `appmanifest_960090.acf`) | Core `Games/`, Platform `Games/` |
| S2 | Einrichtung/Entfernen mit Download, SHA-256, Datei-Manifest, Warndialog | Platform `Games/`, App `Games/` |
| S3 | BTD6-Mod: Karte, Menüs, Bloon-Umriss, defensiv bei unbekannten Strukturen | `mods/ZoomIN.Mods.Btd6` |
| S4 | Live-Konfiguration ZoomIN → Mod (Datei statt Pipe), Kurzbefehl, Fensterregel „Kein Filter“ für das Spiel | Core `Games/`, Platform, App, Mod |
| S5 | Einstellungsseite „Spiele“, Texte DE/EN, Telemetrie, KB | App, `docs/kb/` |

## Parallelisierung
Integrationsbranch **`feat/m20-spiel-anpassungen`** (von `develop`). Regeln: [AGENTS.md §11](../../AGENTS.md).

```
Spike ─► Schritt 0: Pipe-Protokoll + Spieleliste ─┬─► Spur A: S3 Mod ─────────────┐
                                                  ├─► Spur B: S1+S2 Erkennung/Setup┼─► Integration ─► Test BTD6 ─► Review ─► develop
                                                  └─► Spur C: S5 Seite ───────────┘
```

| Spur | Inhalt | Branch | Wartet auf | EventIds (vorläufig, im Detailplan prüfen) |
|---|---|---|---|---|
| 0 | Protokoll-Typen, `GameCatalog` | `feat/m20-spiel-anpassungen` | Spike | App 1800–1809, Platform 2980–2989 |
| A | S3 + Mod-Seite von S4 | `feat/m20-s3-btd6-mod` | Schritt 0 | – (MelonLogger im Spiel) |
| B | S1, S2, ZoomIN-Seite von S4 | `feat/m20-s12-erkennung-setup` | Schritt 0 | Platform 2990–2999 |
| C | S5 | `feat/m20-s5-seite` | Schritt 0 | App 1810–1819 |

**Exklusiv:** A → `mods/`; B → `*/Games/` in Core/Platform; C → `App/Games/`, `Views/Pages/GamesPage*`.
**Hotspots:** Settings, Texte DE/EN, Kurzbefehle, `docs/kb/telemetrie.md`.
**Merge-Reihenfolge:** B → A → C.

## Stand (2026-12-05)
Auf `spike/m20-btd6-mod` umgesetzt (noch nicht nach Spuren aufgeteilt, da Spike und Umsetzung ineinander liefen):
- [x] S1 Spieleliste + Steam-Erkennung (`Core/Games`, `Platform/Games/SteamGameLocator`)
- [x] S2 Installieren/Entfernen mit SHA-256, Manifest, Warndialog (`GameModInstaller`)
- [x] S3 Mod: Karte (Texturen + Wasser-Farben), Menüs, Bloon-Rand, robust bei Szenenwechsel
- [ ] S4 Kurzbefehl für live aus/an (Datei-Konfiguration und Fensterregel „Kein Filter“ sind fertig)
- [x] S5 Seite „Spiele“ mit Spielsymbol, Texte DE/EN, Telemetrie (App 1800–1819, Platform 2980–2999; Belegung in `docs/kb/telemetrie.md`), KB
- [ ] Sichtprüfung der Seite „Spiele“ und Einrichten/Entfernen am echten Spiel (Ordnerliste vorher/nachher)
- [ ] Bildrate mit/ohne Mod

## Detailplan
Folgt nach dem Spike (AGENTS.md §13), vorher keine Umsetzung.

### S6 – Eigene Zeigergröße in BTD6 (Nutzerwunsch 2026-12-05)
Branch `feat/m20-btd6-cursor-size` von `feat/m20-btd6-game-filter`. Entscheidungen (Nutzer):
Schieberegler 1–4× (1 = Zeiger des Spiels), weißer Pfeil mit schwarzem Rand, liegt überall im
Spiel oben (Karte, Knöpfe, Popups). Ein Paket, Stufe 3 (IL2CPP-Interop, Overlay im Spiel),
steuernde Sitzung selbst (Opus `high`).

| Datei | neu/ändern | Was genau | Tests | ca. Zeilen |
|---|---|---|---|---|
| `Core/Games/GameAdaptationOptions.cs` | ändern | `CursorScale` (1, Min 1, Max 4), in `Normalized()` begrenzen | `GameOptionsTests` | +15 |
| `Core/Games/GameModConfig.cs` | ändern | `CursorScale` (Vertrag, Version bleibt 1), `From` übernimmt | `GameOptionsTests` | +5 |
| `Platform/Games/GameModConfigWriter.cs`, `GamesLog.cs` | ändern | 2990 mit Zeigergröße, Tag `zoomin.games.cursor_scale` | `GameModConfigWriterTests` | +3 |
| `App/ViewModels/GameRow.cs`, `GamesViewModel.cs` | ändern | `CursorScale` wie `Enabled` (Rückruf), speichern + schreiben | Build | +25 |
| `App/Games/AppGamesLog.cs` | ändern | 1807 `CursorScaleChanged` | – | +3 |
| `App/Views/Pages/GamesPage.xaml`, Texte DE/EN | ändern | Zeile 4: `ValueSlider` 1–4, Schritt 0,25, wie `PointerPage` | – | +15 |
| `mods/ZoomIN.Mods.Btd6/ModConfig.cs`, `Btd6Mod.cs` | ändern | `CursorScale`, Teil `cursor` | Spiel | +8 |
| `mods/ZoomIN.Mods.Btd6/CursorOverlay.cs`, `ArrowShape.cs` | neu | Overlay-Canvas (sortingOrder max), RawImage ohne Raycast, `Cursor.visible = false` je Bild, Pfeiltextur aus Distanzfeld | Spiel (`screen`) | 150 |
| KB `spiel-anpassungen.md`, `telemetrie.md` | ändern | Vertrag, Mod-Teil, Ids | – | +15 |

## Offene Fragen / Risiken
- Konto-Markierung durch Ninja Kiwi (siehe ADR-0034).
- Spiel-Updates brechen Mod/Loader → Versionsprüfung und „wirkt nicht“-Anzeige.
- Antivirus-Fehlalarme bei `version.dll`-Proxy von MelonLoader.
- Overlay von ZoomIN über Vollbild-Spiel: BTD6 im randlosen Fenster nötig?
