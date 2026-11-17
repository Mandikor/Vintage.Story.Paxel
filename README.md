# paxelvanilla

## Rezeptdateien

Die Grid-Rezepte für Paxel und Paxelköpfe liegen gemeinsam in `recipes/grid/paxel-stone.json`
und `recipes/grid/paxel-metal.json`. Je zehn Vorlagen verwenden benannte Material-Wildcards
mit `allowedVariants`. Alle zusammengehörigen Werkzeugzutaten tragen denselben Namen
`material`, damit das Spiel für jede Variante passende Zutaten und Ausgaben erzeugt.
Unterschiedliche Zutatenmengen, Rückgaben und Herstellungswege bleiben getrennte Vorlagen.
`patches/disabler/paxel-recipes.json` ergänzt bei deaktivierten Materialien die `skipVariants`
aller benannten Materialzutaten. Beim Ändern der Vorlagen müssen Rezeptindizes, Zutatenkeys
und Variantenlisten dieser Patches entsprechend angepasst werden.

## Konfiguration

`Paxel_Vanilla_Config.json` enthält eine eigene `ConfigVersion`, unabhängig von der Mod-Version.
Dateien ohne Versionsnummer gelten als Version 0. Beim Laden werden vorhandene Einstellungen
übernommen, fehlende Einträge und leere (`null`) Abschnitte mit Standardwerten ergänzt und die
aktuelle Konfiguration unter demselben Dateinamen gespeichert. Diese bereinigte Konfiguration
wird sofort verwendet. Auch Dateien mit aktueller Versionsnummer werden auf diese Weise ergänzt.

Bei Änderungen am Konfigurationsschema `ConfigClient.CurrentConfigVersion` erhöhen und neue
Einträge mit ihren Standardwerten in `Config.cs` hinzufügen. Eine Konfiguration mit einer höheren
Versionsnummer als von der Mod unterstützt wird nicht überschrieben; das Laden meldet einen Fehler.
