namespace ZoomIN.App.Localization;

/// <summary>German texts of the page "Spiele" (M20, ADR-0034).</summary>
internal static class TextsGermanGames
{
    public static IReadOnlyDictionary<string, string> All { get; } = new Dictionary<string, string>
    {
        ["NavGames"] = "Spiele",
        ["Games.Title"] = "Spiele",
        ["Games.Intro"] = "Für diese Spiele bringt ZoomIN eine eigene Anpassung mit. Sie wirkt im Spiel selbst und ändert nur die Farben. Solange die Anpassung eines Spiels installiert und aktiv ist, wirkt ZoomINs eigener Farbfilter auf dieses Spiel nicht, damit nichts doppelt wirkt. Ist der Filter pro Fenster eingeschaltet, geht eine eigene Fensterregel für das Spiel vor.",
        ["Games.Desc.btd6"] = "Karte dunkel mit erhaltenem Farbton und einem hellen Band entlang der Strecke, Menüs dunkel mit heller Schrift. Bloons, Türme und Geschosse bleiben bunt, Bloons bekommen einen hellen Rand.",
        ["Games.Status.NotFound"] = "Spiel nicht gefunden",
        ["Games.Status.NotInstalled"] = "Anpassung nicht installiert",
        ["Games.Status.Installed"] = "Anpassung installiert",
        ["Games.Status.Off"] = "Anpassung installiert, aber aus",
        ["Games.Install"] = "Installieren",
        ["Games.Uninstall"] = "Deinstallieren",
        ["Games.Update"] = "Aktualisieren",
        ["Games.Active"] = "Aktiv",
        ["Games.Cursor"] = "Zeigergröße im Spiel",
        ["Games.Cursor.Desc"] = "Ab 1,25 × zeigt das Spiel einen großen weißen Pfeil mit schwarzem Rand, auch über Knöpfen und Menüs. 1 × lässt den Zeiger des Spiels.",
        ["Games.ModMissing"] = "Diese ZoomIN-Version enthält die Anpassung für {0} nicht. Sie wird nur auf einem Rechner mit installiertem Spiel gebaut.",
        ["Games.Busy.Install"] = "Wird installiert …",
        ["Games.Busy.Uninstall"] = "Wird entfernt …",
        ["Games.Done.Install"] = "Installiert. Die Anpassung wirkt beim nächsten Start von {0}.",
        ["Games.Done.Uninstall"] = "Entfernt. Der Spielordner ist wieder wie vorher.",
        ["Games.Done.Update"] = "Aktualisiert. Die neue Anpassung wirkt beim nächsten Start von {0}.",
        ["Games.Result.Busy"] = "Für {0} läuft schon eine Installation oder Entfernung. Bitte warten Sie, bis sie fertig ist.",
        ["Games.Result.ConfigNotWritten"] = "Die Anpassung ist installiert, aber ihre Einstellungen konnten nicht in den Spielordner geschrieben werden. Bitte schalten Sie „Aktiv“ einmal aus und wieder ein.",
        ["Games.Result.GameRunning"] = "{0} läuft gerade. Bitte beenden Sie das Spiel und versuchen Sie es dann noch einmal.",
        ["Games.Result.ModFileMissing"] = "Die Datei der Anpassung fehlt in dieser ZoomIN-Version.",
        ["Games.Result.DownloadFailed"] = "MelonLoader konnte nicht heruntergeladen werden. Bitte prüfen Sie die Internetverbindung und versuchen Sie es noch einmal.",
        ["Games.Result.ChecksumMismatch"] = "Der Download von MelonLoader hatte nicht die erwartete Prüfsumme und wurde verworfen. Es wurde nichts installiert.",
        ["Games.Result.AccessDenied"] = "ZoomIN darf nicht in den Spielordner schreiben. Der Spielordner bleibt, wie er war.",
        ["Games.Result.Failed"] = "Das hat nicht geklappt. Der Spielordner bleibt, wie er war. Details stehen im Protokoll.",
        ["Games.Result.Uninstall.AccessDenied"] = "ZoomIN darf im Spielordner nichts löschen. Die Anpassung ist noch ganz oder teilweise installiert.",
        ["Games.Result.Uninstall.Failed"] = "Das Entfernen hat nicht geklappt. Bitte versuchen Sie es noch einmal; Details stehen im Protokoll.",
        ["Games.Result.Unexpected"] = "Das hat nicht geklappt. Details stehen im Protokoll.",
        ["Games.Result.SwitchNotWritten"] = "Die Einstellung ist gespeichert, konnte aber nicht in den Spielordner geschrieben werden. Bitte ändern Sie sie gleich noch einmal.",
        ["Games.PageFailed"] = "Die Spiele konnten nicht geladen werden. Details stehen im Protokoll.",
        ["Games.Warn.Title"] = "Anpassung für {0} installieren?",
        ["Games.Warn.Text"] = "Bitte lesen Sie vor der Installation diese Hinweise:\n\n"
            + "• {0} zeigt bei jedem Start einen Hinweis „Modifizierter Client“.\n\n"
            + "• Ninja Kiwi kann Konten markieren, die Mods verwenden. Markierte Konten können Online-Funktionen verlieren, zum Beispiel Ranglisten, Wettbewerbe und das gemeinsame Spielen (Koop).\n\n"
            + "• Wir empfehlen, für das Spiel mit Anpassung ein eigenes Konto zu verwenden oder abgemeldet zu spielen.\n\n"
            + "• ZoomIN lädt dafür den Mod-Loader MelonLoader {1} (Lizenz Apache-2.0) von GitHub herunter und schreibt Dateien in den Spielordner.\n\n"
            + "• Mit „Deinstallieren“ entfernt ZoomIN alles wieder.\n\n"
            + "Möchten Sie die Anpassung jetzt installieren?",
        ["Games.Warn.Confirm"] = "Installieren",
        ["Games.Warn.Cancel"] = "Abbrechen",
    };
}
