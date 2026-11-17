# paxelvanilla

## xSkills Fork / xLib Fork

Die Kompatibilität wird automatisch aktiviert, wenn `xskillsfork` oder `xlibfork` geladen ist.
Ohne diese Mods werden keine Kompatibilitätspatches installiert. Es gibt keine zusätzliche
harte Mod-Abhängigkeit und keine neue Konfigurationsoption.

Die geprüften Integrationspunkte stammen aus
[`DeadSigma/xskills-fork_xlib-fork`](https://github.com/DeadSigma/xskills-fork_xlib-fork/tree/a9a7fa31351c751b955d413e27eb091696f09633/mods/xskills).
Direkte `Tool`-Abfragen für Abbaugeschwindigkeit, Momentum und Haltbarkeitsboni werden bei
Paxeln auf das Material des gerade bearbeiteten Blocks umgeleitet. Das gemeinsame `Tool`-Feld
bleibt unverändert. Der Kontext wird pro Thread geführt, bei verschachtelten Aktionen
wiederhergestellt und auch bei Fehlern aufgeräumt.

Beim Fällen eines Baums wird der originale xSkills-Haltbarkeitshook nach dem Schaden pro
Stammblock aufgerufen, sofern xSkills diesen Hook selbst aktiviert hat. Erfahrungspunkte
und Drops kommen weiterhin ausschließlich aus den bestehenden Blockereignissen; die
Kompatibilität vergibt keine zusätzlichen Erfahrungspunkte. Ersatzwerkzeuge aus der
automatischen Slot-Auffüllung bekommen keine nachträgliche Haltbarkeitsrückerstattung.

Beim Start meldet das Spielprotokoll `Paxel xSkills compatibility enabled` und die Anzahl
angepasster Methoden. Abweichende, nicht unterstützte Integrationspunkte werden als Warnung
gemeldet. Der Baum-Haltbarkeitshook kann beim Start noch ausstehen, da xSkills seine Patches
teilweise erst später installiert; er wird dann beim ersten Stammblock nachgebunden.

Für den Spieltest mit beiden Forks: Stein/Erz, Erde und einen ganzen Baum abbauen und jeweils
den zuständigen Skill, den Momentum-Bonus sowie den Haltbarkeitsverbrauch mit einem
Vanilla-Werkzeug vergleichen. Zusätzlich ohne die Forks und mit zwei Spielern derselben
Paxel-Variante testen. Automatisierte Integrationsprüfungen stehen unter
`tests/CompatibilityChecks`; sie verwenden minimale Testgegenstücke der optionalen Mods
und ersetzen keinen Spieltest mit deren tatsächlichen DLLs.

## Übersetzungen

`paxelvanilla/assets/paxelvanilla/lang/en.json` ist die englische Referenz für alle Sprachdateien.
Alle Übersetzungen enthalten dieselben 71 Schlüssel. Abgedeckt sind die 33 Sprachen aus dem
Sprachmenü der lokal geprüften Spielversion sowie die ebenfalls mitgelieferte rumänische
Sprachdatei. Materialnamen orientieren sich an den Spielübersetzungen; fehlende und fachlich
fehlerhafte Begriffe wurden ergänzt beziehungsweise korrigiert. Werkzeug-, Gussform-, Bauplan-,
Klebestift- und Gussrahmennamen sowie Beschreibungstexte sind lokalisiert.

Neue oder geänderte englische Einträge müssen in allen Sprachdateien nachgezogen werden.
Dabei Schlüssel, Wildcards, Platzhalter und Formatierungstags beibehalten. Die bisherigen
japanischen Itemübersetzungen stammen ursprünglich von Macoto Hino; sie wurden hier
vereinheitlicht und um die fehlenden Texte ergänzt. Die neuen Übersetzungen sind KI-gestützt
und noch nicht für jede Sprache von Muttersprachlern oder im Spiel geprüft.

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
