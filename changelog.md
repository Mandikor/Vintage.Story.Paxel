# Changelog

Alle nennenswerten Änderungen an diesem Mod.

## Unveröffentlicht

- Materialschalter schließen deaktivierte Metalle jetzt auch im Schmiederezept für Paxelköpfe über `skipVariants` aus.
- Abbaumodi nach Paxel-Material beschränkt: Stein (auch Knochengriffe) erhält drei, Kupfer/Bronzen/Gold/Silber fünf und Eisen/Meteoreisen/Stahl sechs Modi. Ungültige oder nicht freigegebene gespeicherte Modi fallen auf Einzelblock zurück; die Einschränkung gilt auch serverseitig.
- Nach dem Musterabbau werden Nachbarupdates für alle tatsächlich veränderten Blockpositionen ausgelöst, damit instabile Nachbarblöcke ihre Stützung nach dem vollständigen Abbau erneut prüfen.
- Schachbrettmuster um eine Zelle versetzt: zwölf Zielblöcke, der anvisierte Block bleibt stehen. Gewachsene Stämme verwenden unabhängig vom gewählten Modus wieder das Baumfällen; benachbarte gewachsene Stämme werden von Flächenmustern ausgenommen. Vorschau und Schachbrett-Icon angepasst.
- Sechs Paxel-Abbaumodi über F mit eigenen SVG-Icons und lokalisierten Namen ergänzt. Flächen bleiben in der angeklickten Ebene; Erzadern verwenden einen konfigurierbaren Kugelradius (Standard 20) und ein Blocklimit (Standard 256). Serverseitiger Abbau, Konfigurationssynchronisierung und abschaltbare Highlight-Vorschau ergänzt. Konfigurationsschema auf Version 2 erhöht; doppelte native xSkills-Flächenmodi werden unterdrückt.
- Optionale Kompatibilität für xSkills Fork und xLib Fork ergänzt. Werkzeugabfragen für Geschwindigkeit, Momentum und Haltbarkeitsboni verwenden bei Paxeln den tatsächlichen Abbaukontext, ohne das gemeinsame `Tool`-Feld zu ändern. Beim Baumfällen wird der originale Haltbarkeitshook pro Stammblock berücksichtigt; Erfahrungspunkte bleiben bei den bestehenden Blockereignissen.
- Abbauanimationen der Paxel werden beim clientseitigen Abbau explizit über den FP-/TP-Animationsmanager gestartet. Laufende Animationen werden nicht bei jedem Abbau-Tick zurückgesetzt; beim Materialwechsel wird die vorherige Animation beendet. Die Auswahl des Animationscodes ist unabhängig vom Zeitpunkt des Mausklicks, die Haltepose bleibt auf den Einsatz beschränkt.
- Sprachabdeckung von vier auf 34 Dateien erweitert, mit Englisch als Referenz. Vorhandene Übersetzungen korrigiert, fehlende Beschreibungen ergänzt und Anzeigenamen für Klebestifte und Gussrahmen hinzugefügt. Alle Sprachen enthalten dieselben 71 Schlüssel und decken alle 405 Item- und Blockvarianten ab.
- Die 16 materialbezogenen Grid-Rezeptdateien sind in `paxel-stone.json` und `paxel-metal.json` zusammengefasst. Je zehn Vorlagen mit benannten Material-Wildcards und `allowedVariants` erzeugen dieselben 85 Herstellungsrezepte. Die 16 Disabler-Dateien sind durch `paxel-recipes.json` ersetzt; die Konfigurationsschalter schließen Materialien über `skipVariants` aus, ohne die anderen Varianten einer Vorlage zu deaktivieren.
- Fertige Paxel verwenden vier gemeinsame Shapes statt 23 materialbezogener Dateien: Stein und Metall, jeweils normal und glänzend. Basis sind die bisherige Flint- und Kupferform. Material-, Griff- und Bindungstexturen bleiben pro Variante erhalten; Obsidian, Gold und Silber behalten ihre Reflexionseffekte. Eisen, Meteoreisen und Stahl verwenden nun ebenfalls die gemeinsame Metallgeometrie, Andesit die gemeinsame Steingeometrie.
- Konfiguration mit eigener Schema-Version versehen. Beim Laden werden vorhandene Werte übernommen und fehlende Einträge sowie leere Abschnitte ergänzt; die gespeicherte, bereinigte Instanz wird sofort verwendet.

## 1.1.0 – 2026-11-15

### Geändert

- **Ein Paxel statt drei:** Die bisherigen Varianten `paxel-{material}-mp`, `paxel-{material}-ma` und `paxel-{material}-ms` wurden zu einem einzigen Item `paxel-{material}` zusammengeführt.
- **Automatisches Werkzeugverhalten:** Der Werkzeugtyp (Spitzhacke, Axt oder Schaufel) richtet sich jetzt nach dem Material des anvisierten Blocks. Die Modus-Umschaltung per `F`-Taste entfällt.
- **Dynamische Animation:** Angriffs- und Benutzungsanimation wechseln automatisch passend zum Material des Blocks, der gerade abgebaut wird. Beim bloßen Anvisieren bleibt die neutrale (Spitzhacken-)Animation aktiv.
- **Dynamische Halteposition:** Der Paxel wird nur während des Abbaus wie Spitzhacke, Axt oder Schaufel gehalten. Beim Herumlaufen wechselt die Pose nicht mehr mit jedem anvisierten Block.
- **Baumfällen:** Das Fällen ganzer Bäume wird jetzt durch das Blockmaterial (`Wood`/`Leaves`) ausgelöst statt durch den früheren Axt-Modus.

### Entfernt

- Die Itemvarianten mit den Suffixen `-mp`, `-ma` und `-ms` sowie die zugehörigen Toolmode-Texte und Übersetzungen.
- Die Bereitschafts- und Leerlaufanimationen von Axt und Schaufel (`axeready`, `shovelready`, `shovelidle`). Da die Pose erst beim Abbauen wechselt, kommen sie nicht mehr zum Einsatz.

### Behoben

- **Werte für Knochen- und Meteoreisen-Varianten:** Die `*ByType`-Schlüssel waren so sortiert, dass `bone-flint`, `bone-obsidian`, `bone-andesite` usw. sowie `meteoriciron` von den allgemeineren Einträgen überschrieben wurden. Die spezifischeren Einträge stehen jetzt zuerst.

## 1.0.1 – 2026-11-14

### Behoben

- **Third-Person-Angriffsanimation:** Im Axt-Modus wurde die nicht existierende Animation `axehit` verwendet. Die Mod nutzt jetzt die im Itemtype definierten Animationen (`pickaxe`, `axechop`, `shoveldig`).
- **Baumpfählen:** Eigene, duplizierte Definitionen von `ICustomTreeFellingBehavior` und `EnumTreeFellingBehavior` haben die Vanilla-Typen verdeckt. Dadurch wurde das Verhalten von Vanilla-Blöcken (z. B. Bambus, Fruchtbaum-Äste) ignoriert. Die Duplikate wurden entfernt, sodass die Vanilla-Typen verwendet werden.
- **Stein-Paxel-Rezepte deaktivieren:** Beim Deaktivieren eines Stein-Paxels blieb das zugehörige `paxelhead`-Rezept aktiv, da der siebte Patch fehlte. Die Disabler-Patches für Andesit, Basalt, Chert, Flint, Granit, Obsidian und Peridotit decken jetzt alle sieben Rezepte ab.
- **Config-Merge:** Fehlte in einer bestehenden Konfigurationsdatei ein Eintrag, konnte eine Exception die komplette Config auf die Standardwerte zurücksetzen. Fehlende Einträge behalten jetzt ihren Standardwert, vorhandene Werte werden weiterhin übernommen.
- **Kochrezept `gluedstick`:** Entfernt, da es auf das nicht existierende Item `glued-stick-hot` verwies.
- **Schmiederezept `paxelhead-old`:** Entfernt, da es ein nicht existierendes Item (`paxelhead-old-{metal}`) erzeugte und mit dem regulären `paxelhead`-Rezept kollidierte.

### Aufgeräumt

- `SetToolMode` von Decompiler-Artefakten befreit (normale String-Interpolation statt `DefaultInterpolatedStringHandler`, sprechende Variablennamen, zusammengefasste Modus-Zweige).
- Nicht mehr benötigtes, ausschließlich geschriebenes Item-Attribut `toolMode` entfernt.
- Texture-Key `schematic-glider` in `schematic-paxel` umbenannt (Shape und Itemtype).
- Ungenutzte Quelldateien (`ItemPaxel`, `ItemPaxelTier1`–`ItemPaxelTier4`, `ItemSchematicPaxel`, `BlockMoldFrame`) in den lokalen, nicht versionierten Ordner `unused/` verschoben.
