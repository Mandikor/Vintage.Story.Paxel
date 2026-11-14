# Changelog

Alle nennenswerten Änderungen an diesem Mod.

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
