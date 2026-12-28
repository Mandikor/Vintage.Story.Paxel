# Paxel

A Vintage Story multitool combining a pickaxe, axe, and shovel. The tool type and mining animation change automatically to match the targeted block material.

Paxel uses the mod ID `paxel` and declares Vintage Story 1.22.0 as its game dependency. It supports vanilla tool materials, with optional xSkills Fork and xLib Fork integration. Find its items and molds in the **Paxel** creative inventory tab.

**Starting a new world with Paxel 2.0.0 is strongly recommended.** Compatibility with worlds that used an earlier version of Paxel or Paxel Vanilla is unverified.

The game started successfully in single-player with the rebuilt `paxel_v2.0.3.zip`. CAN Jewelry loaded the gem placement rules from `assets/paxel/compatibility/canjewelry/config/gemvisuals/` and displayed gems correctly on both the standard and shiny metal Paxel models. Multiplayer validation remains pending.

The `paxel_v2.0.4.zip` release package passed its single-player test with KRPG Enchantment 1.5.5. A follow-up test with the published ZIP confirmed that Paxel 2.0.4 loads and works as expected on Vintage Story 1.22.8. Multiplayer testing remains open.

Paxel 2.0.5 is available on [Vintage Story Mod DB](https://mods.vintagestory.at/paxel) and [GitHub Releases](https://github.com/Mandikor/Vintage.Story.Paxel/releases/tag/v2.0.5). The release ZIP passed single-player assembly tests on Vintage Story 1.22.8 with and without Toolsmith 1.2.20. Multiplayer testing remains open.

## Paxel molds

Paxel molds, their casting recipes, clay colors, and the `MoldSingleUse` setting remain part of this mod. The mold frame is now provided by the separate **Mold Frame** mod; Paxel no longer registers a frame block, recipe, renderer, or frame-specific casting adapter. The standalone molds continue to use native game and xSkills casting behavior. The single-player smoke test after removing the frame implementation was confirmed successful.

In-game testing with the separate **Mold Frame** mod confirmed that Paxel molds can be inserted, removed, and filled in the frame, and that cast Paxel heads can be collected from them. With the default settings, fire clay molds can be reused. Other clay molds break when the cast head is collected, and all molds above them slide down whether empty or filled.

## Mining modes and preview

Hold **V** to temporarily mine a single block and hide extra pattern highlights; release it to resume the selected pattern. Change **paxel: Temporary single-block mining (hold)** in the game Controls settings to rebind or unassign the key. The saved mode, F-menu selection, and inventory tooltip remain unchanged. Natural trunks retain normal tree felling. The server tracks the override per player, and normal XP, durability, tool selection, and xSkills rules still apply. Ctrl+V retains the native coordinates action with the default binding. Single-player testing confirmed single-block mining while holding V, rebinding in Controls, the prefixed Controls label, and the guide instructions within the mining modes and preview section. Single-player testing also confirmed restoration of the previously selected mining mode on release, normal tree felling, and correct xSkills XP and bonuses. Single-player testing also confirmed switching from checkerboard to single-block mining while held and restoring checkerboard on release. Multiplayer validation remains pending.

Press **F** to select a mining pattern for each Paxel. Available modes depend on its material:

| Material | Available modes |
| --- | --- |
| Stone, including bone-handle variants | Single block, 1 × 2, 1 × 3 |
| Copper, tin bronze, bismuth bronze, black bronze, gold, silver | Single block, 1 × 2, 1 × 3, 3 × 3, checkerboard |
| Iron, meteoric iron, steel | All six modes, including ore veins |

These restrictions apply both to the selection menu and to server-side mining. Unsupported saved mode values fall back to single-block mode.

The Paxel item tooltip displays the effective mining mode using the same material restrictions and configuration as mining itself. Invalid saved modes or globally disabled mining modes display single-block mode without changing the saved choice. The tooltip label and mode names are localized in all supported languages. In-game testing has confirmed that each Paxel displays its own mode independently, disabling mining modes displays single-block mode, and re-enabling them restores each Paxel’s previously selected mode in its tooltip.

With mining modes disabled, the Paxel exposes no tool-mode selection to the native F-key dialog and hides its F-key interaction hint. Other interaction hints remain available. In-game testing has confirmed that pressing F does not open the dialog and the tooltip displays single-block mode. Single-player testing has also confirmed F-key hint visibility and restoration of the dialog and hint after re-enabling mining modes.

On walls, the two-block mode extends upwards; the three-block mode extends above and below the target. On floors and ceilings, the rows follow the player's viewing direction. Patterns stay in the plane of the selected block face. The 5 × 5 checkerboard removes 12 blocks and leaves the targeted block intact.

Targeting a naturally grown tree trunk uses the normal tree-felling behavior in every mode. Area patterns skip adjacent naturally grown trunks. Placed logs can still be mined using patterns.

Configuration schema version 2 adds the following section:

```json
"MiningModes": {
  "Enabled": true,
  "HighlightEnabled": true,
  "VeinRadius": 20,
  "VeinMaxBlocks": 256
}
```

The server controls mode availability, vein radius, and block limits. Clients receive these settings when joining the world. Players can also disable the preview locally. Radius values are restricted to 1–64 and block limits to 1–4096; invalid values are corrected when loading the configuration.

The vein limit includes the starting block. Vein mining follows connected blocks of the same ore type, including diagonal connections and different ore grades or host rocks, within a sphere centered on the starting block. Non-ore targets are mined individually in vein mode.

Additional targets are only searched in loaded chunks. Protected, reinforced, and insufficiently tiered blocks are skipped. Area patterns also skip block entities and blocks requiring a different tool type. Remaining durability conservatively limits the target count. Breaking or replacing the tool ends the operation. Actual mining and repeated access checks run on the server.

Each block uses the normal item mining hook for drops, XP, and durability. Without durability bonuses, breaking nine blocks costs nine durability points. Neighbor updates run after the complete pattern so unstable blocks can recheck their support. Paxel modes suppress the native xSkills area/vein selector to prevent duplicate mining.

The preview uses the same target calculation and disappears when looking away, changing tools, or leaving the world. Vein previews are recalculated at most twice per second while targeting the same block. Changes to the world, durability, or unsynchronized claims can temporarily cause differences between the preview and actual mining.

Pattern mining takes the normal break time multiplied by the square root of the eligible target count. Four eligible blocks take twice as long as one, and nine take three times as long. During mining, eligible targets show the game's crack overlay in sync with the aimed block's progress. The cracks also appear with the colored preview disabled. In-game testing confirmed the crack display and the longer breaking time.

## Primitive Survival

With Primitive Survival installed, you can find flint, obsidian, and copper Paxels in tree hollows. This feature is enabled by default. To disable it, set `primitivesurvival` to `false` under `LootEnabled` in `Paxel_Config.json`.

An in-game test with Primitive Survival 5.1.4 confirmed that all three variants appeared in tree hollows and displayed correctly.

## CAN Jewelry

With **CAN Jewelry 0.8.4** installed, you can fit sockets and gems at the jewelry workbench. Each socket accepts gems up to tier 3.

| Paxel material | Sockets |
|---|---:|
| Stone (including bone-handled variants) and copper | 0 |
| Tin bronze, bismuth bronze, black bronze, silver, and gold | 1 |
| Iron and meteoric iron | 2 |
| Steel | 3 |

Socketed gems appear on both sides of the Paxel head. A single gem sits in the center. Two gems sit symmetrically on either side of the center. Steel Paxels combine all three positions.

In-game tests confirmed that gems display correctly on both the standard metal model and the shiny gold and silver model in the inventory, in first- and third-person views, and during tool animations.

Paxels accept gems from CAN Jewelry's `mining` group plus amethyst, topaz, and pearl. In-game tests confirmed socketing on all eligible materials. Mining speed and ore yield bonuses worked in both single-block and pattern mining. Ore yield remained correct on the last block when the Paxel broke.

When Temporal Grasp (topaz) triggers, it returns the intact block in place of its usual drops. Tests with Ardyn Leveling and Prosequor confirmed that this worked in both mining modes without duplicate drops, even on tool breakage.

Inserting or removing amethysts preserves the percentage of durability remaining. Repeated swaps caused no self-repair with or without Toolsmith. With Toolsmith, this applies to the head. If the handle or binding breaks, the surviving head keeps its gems and all bonuses work again after reassembly. If the head breaks, CAN Jewelry rolls its configured recovery chance once per gem. The recovery test returned each of the three gems exactly once.

## Toolsmith

With Toolsmith 1.2.20, use a Paxel head, a handle, and a binding to assemble a Paxel in hand or at the Toolsmith workbench. Toolsmith's optional grid crafting uses those same parts when `EnableGridRecipesForToolCrafting` is enabled. Existing recipes for making Paxel heads remain available. Without Toolsmith, use the standard Paxel assembly recipes.

In-game tests with a copper Paxel confirmed that sharpening affects mining speed and that the head, handle, and binding wear down during single-block and pattern mining. When a component broke during pattern mining or tree felling, the action stopped and Toolsmith returned the surviving parts.

For existing Paxels crafted outside Toolsmith, Paxel corrects the stored head if Toolsmith identified it as a hoe head or pickaxe head. In-game tests confirmed that stone and metal Paxels return the matching Paxel head when it survives a component break.

With Toolsmith active, xSkills Fork and Null Skills can refund only the durability the head lost on the current block or trunk. If the head took no damage, it gains no durability. Separate in-game tests with xSkills Fork 1.1.16 and Null Skills 0.4.12 confirmed that neither setup caused self-repair.

## KRPG Enchantment

Paxels accept **Efficient**, **Fortunate**, and **Durable** with KRPG Enchantment 1.5.5 installed. Efficient I speeds up single-block and pattern mining. Fortunate uses the effective tool type for each target, including ore and digging blocks and the final block when the Paxel breaks. Durable reduces wear during single-block mining, pattern mining, and tree felling. With Toolsmith installed, Durable adjusts the incoming wear before Toolsmith calculates component damage.

Fortunate and CAN Jewelry's Temporal Grasp passed gameplay tests with Ardyn Leveling and Prosequor. No duplicate drops occurred in either mining mode, including on tool breakage.

Both six-mod leveling setups described below passed gameplay tests with KRPG Enchantment, CAN Jewelry, and Toolsmith active together. One setup used xSkills Fork and the other used Null Skills. Neither produced duplicate drops or unintended tool self-repair.

## xSkills Fork / xLib Fork

Compatibility activates automatically when `xskillsfork` or `xlibfork` is loaded. Without these mods, no compatibility patches are installed. There is no additional hard mod dependency or compatibility configuration switch.

The inspected integration points come from [`DeadSigma/xskills-fork_xlib-fork`](https://github.com/DeadSigma/xskills-fork_xlib-fork/tree/a9a7fa31351c751b955d413e27eb091696f09633/mods/xskills).

Direct `Tool` reads for mining speed, momentum, and durability bonuses use the currently processed block material for Paxels. The shared `Tool` field remains unchanged. Context is thread-local, restored after nested actions, and cleaned up even after exceptions.

Tree felling invokes the original xSkills durability hook after damaging the tool for each log, provided xSkills has activated that hook. XP and drops still come exclusively from existing block events; compatibility does not award additional XP. Automatically refilled replacement tools do not receive durability refunds for the broken tool.

At startup, the log reports `Paxel xSkills compatibility enabled` and the number of patched methods. Unsupported integration methods produce warnings. The tree durability hook may initially be pending because xSkills installs some patches later; it is bound when processing a log after the native hook becomes active.

### Validation status

Single-player testing has confirmed the mining patterns, preview, icons, material restrictions, tree-felling fallback, neighbor updates and falling unstable blocks, material-specific XP assignment, and durability consumption.

Single-player gameplay testing has confirmed xSkills mining-speed and durability bonuses, momentum, and suppression of the native Tunneler and Veinminer abilities for Paxels. The corresponding abilities were also confirmed to remain available for vanilla pickaxes while staying suppressed for Paxels. Multiplayer testing remains outstanding.

Standalone Paxel molds use the native xSkills casting path. Casting XP and reduced metal requirements from Smelter were confirmed in single-player gameplay before extraction; there is no frame casting patch left in this mod.

Automated checks are maintained in the local development workspace and are not included in this repository. They use minimal compiled stand-ins for the optional mods and do not replace testing with the actual fork DLLs. For further testing, compare stone/ore, soil, and whole-tree mining with vanilla tools, and test two players using the same Paxel material.

## Leveling mod compatibility

These integrations activate when the corresponding mod is loaded.

A joint in-game test with **Ardyn Leveling 1.0.85** and **Prosequor 1.2.0-rc.3** confirmed one XP award per eligible block per mod in single-block and pattern mining. Tree felling worked through tool breakage. Mining speed, tool wear, yield bonuses, and casting XP worked as expected with both mods active. Casting tests covered standalone Paxel molds and molds in **Mold Frame**.

Ardyn awarded digging XP for natural forest floor, packed dirt, and dry packed dirt. Saved vein and area modes triggered no additional mining, either immediately or after a delay.

| Mod | Paxel support | Confirmed in-game |
| --- | --- | --- |
| Level UP 3.1.1 | Uses Level UP's configured XP for each block removed by pattern mining and awards its tree-felling bonus once per successful fell. Level UP's native hooks apply mining-speed and ore-yield bonuses. | XP for single-block mining, pattern mining, and tree felling. Mining-speed and ore-yield bonuses in both single-block and pattern mining. |
| Seraph Leveling 1.24.1 | Reports eligible stone and ore blocks removed by pattern mining through Seraph's progression rules. Progress is tracked per player and Paxel item code. Vintage Story applies Seraph's mining-speed bonus when the targeted block is stone or ore. | Mining progress credited to the Paxel variant used. Mining-speed bonus in both single-block and pattern mining. |
| Journeyman Skills 1.9.1 | Reports removed pattern blocks to Journeyman's progression rules. Paxel controls target selection while mining. Tree felling reports the number of eligible logs actually removed. Speed and tool wear perks follow the effective tool type. | One XP award per eligible removed pattern block, including the block that breaks the Paxel. Secondary mining patterns stayed inactive. Woodcutting XP, mining speed, and tool wear. |
| Ardyn Leveling 1.0.81 and 1.0.85 | Uses Ardyn's rules for naturally occurring diggable blocks and for natural logs and foliage removed during tree felling. Rock mining uses Ardyn's native hook. Speed and wear talents use the Paxel's effective tool type for the target block, including axe wear during tree felling. | Digging, tree-felling, and rock-mining XP, plus mining speed and tool wear. |
| Prosequor 1.1.7 and 1.2.0-rc.3 | Supplies Prosequor's XP rules with the tool type used for each removed block, including the axe context for felled trunks. | One XP award per eligible rock, ore, or digging block in single-block and pattern mining, including the block that breaks the Paxel. Forestry XP and speed, tool wear, and yield bonuses were also confirmed. |
| Null Skills 0.4.12 | Uses Null Skills' native block XP, blocks its extra vein and tunnel mining for Paxel, and supplies the effective tool type for speed bonuses. Applies the forestry wear bonus before deducting durability during tree felling. | XP once per eligible block in single-block mining, pattern mining, and tree felling, including the final block or trunk on tool break. Tool-specific speed, wear, and yield bonuses were also verified. |

With Journeyman Skills, Paxel applies woodcutting and digging yield bonuses to each eligible block. Logs and foliage receive their respective bonuses during tree felling. In a mixed digging pattern, each block receives the bonus its own material qualifies for. In-game testing confirmed both cases.

Level UP awards smithing XP when a finished Paxel head is taken from a reusable mold or obtained by breaking a single-use mold. Paxel uses Level UP's configured reward, with a default of 10 XP per head when no rule matches. Mold Frame handles framed casts and takes precedence when its standalone collection hook is active. In-game testing confirmed one XP award per cast in all three setups.

In-game testing confirmed that Seraph Leveling counts each eligible removed block once in checkerboard and ore-vein mining. The block that breaks the Paxel still counts toward the original Paxel variant.

Paxel controls which blocks its mining modes target. Ardyn uses its internal single-block mode for each Paxel target, even when the item stack carries a saved Ardyn mode. In-game testing confirmed that the saved mode does not trigger a second pattern.

In-game testing with Ardyn Leveling 1.0.81 confirmed that casting talents work with both standalone Paxel molds and Paxel molds in **Mold Frame**. Ardyn awarded casting XP once per completed cast in both setups.

The combined gameplay test used xSkills Fork 1.1.16, Level UP 3.1.1, Seraph Leveling 1.24.1, and Ardyn Leveling 1.0.81 together. Each mod awarded XP once for its eligible actions. Tool wear and casting metal consumption behaved as expected with all four mods active.

A follow-up gameplay test added Journeyman Skills 1.9.1 to that setup. With all five mods active, each mod awarded XP once per eligible action, mining removed only the Paxel pattern's targets, and tool wear behaved as expected.

Prosequor awards metalworking XP when the cast hardens. In-game testing confirmed this for standalone Paxel molds and Paxel molds in **Mold Frame**, where the separate mod handles the award. Tree-felling tests also confirmed that the number of trunks felled when the Paxel breaks is limited by its remaining durability.

Null Skills awards metalworking XP and applies its Smelter bonus during pouring. Both were verified once per amount of metal transferred into standalone Paxel molds and Paxel molds in **Mold Frame**. The separate Mold Frame mod handles its embedded molds.

Two six-mod setups passed gameplay testing. One used **xSkills Fork** and the other used **Null Skills**. Both used Level UP, Seraph Leveling, Ardyn Leveling, Journeyman Skills, and Prosequor. In the Null Skills setup, each mod awarded XP once per eligible action.

Both setups also passed in-game tests with **CAN Jewelry 0.8.4 and Toolsmith 1.2.20** active together. All bonuses worked as expected in each setup, with no duplicate drops or self-repair.

Single-player tests with **Toolsmith 1.2.20** added to each setup confirmed that Paxel mining speed and tool wear worked as expected in both combinations.

**Keep xSkills Fork and XLib Fork disabled when using Null Skills 0.4.12.** Loading it alongside xSkills Fork 1.1.16 and XLib Fork 1.0.44 caused duplicate entity behavior registrations (`Affected` and `disassemblable`) during startup.

## Translations

`paxel/assets/paxel/lang/en.json` is the English reference. All 34 language files contain the same 82 keys, covering the 33 languages listed in the inspected game version's language menu plus the bundled Romanian locale.

The Paxel Guide is a standalone page in the handbook guide category. It explains tool selection, material restrictions, mining patterns, preview and durability limits, tree felling, ore veins, crafting, and casting. It links to concrete Paxel, head, raw mold, single-use mold, and reusable mold entries. Those entries provide short descriptions and a link back to the guide.

VTML tags render tool-mode selection and the configurable temporary single-block key as native input symbols. Automated checks validate localized markup, item page links, and material-dependent handbook sections.

Material names follow the game's translations where appropriate; missing or technically incorrect terms have been supplied or corrected. Tool, mold, schematic, glue-stick, and mining-mode names are localized, along with description text.

New or modified English entries must be reflected in every locale. Preserve keys, wildcards, placeholders, and formatting tags. The original Japanese item translations were contributed by Macoto Hino and have been standardized and completed here. New translations are AI-assisted and have not all been reviewed by native speakers or tested in-game.

## Recipe files

Paxel and Paxel-head grid recipes are grouped in `recipes/grid/paxel-stone.json` and `recipes/grid/paxel-metal.json`. Each file contains seven templates, using named material wildcards and `allowedVariants`.

Stone recipes share their material variants, including peridotite, across three wooden-handle and three bone-handle assembly templates plus one head template. All stone Paxel assembly recipes require two ropes. Wooden and bone handles retain their different ingredients and returned items.

Related tool ingredients share the name `material`, allowing the game to generate matching ingredients and outputs for each variant. Copper uses the same three assembly templates as the bronze alloys, gold, and silver. Iron, meteoric iron, and steel retain their separate recipes unchanged. The shared Paxel-head recipe covers all nine metals. Different quantities, returned items, and crafting layouts remain separate templates.

`patches/disabler/paxel-recipes.json` adds disabled materials to the `skipVariants` lists of all named material ingredients. When changing templates, update the patches' recipe indices, ingredient keys, and variant lists accordingly.

`patches/disabler/paxel-smithing.json` applies the same metal switches to the Paxel-head smithing recipe by adding disabled metals to its ingredient's `skipVariants` list.

## Configuration

`Paxel_Config.json` has its own `ConfigVersion`, independent of the mod version. Files without a version number are treated as version 0.

Schema version 3 adds the top-level option `"MoldSingleUse": true`. With the default `true`, ordinary Paxel molds are consumed when releasing a completed cast. Set it to `false` to make all Paxel molds reusable. Fire clay molds are always retained when collecting a head, regardless of this setting. Rain cooling and possible thermal-shock breakage remain unchanged for every mold type.

The setting is applied when the world starts; restart the world or server after changing it. The server patches the mold block attributes, which the game synchronizes to clients. Tooltips and handbook entries use these effective attributes. Existing configuration files gain the new default while keeping their previous settings. Single-player testing has confirmed correct switching and display for both values, head collection, mold retention, and behavior with existing saved molds. Dedicated multiplayer synchronization checks remain pending.

Loading preserves existing settings, fills missing entries and null sections with defaults, and saves the normalized configuration under the same filename. The normalized instance is used immediately. Files already carrying the current version are normalized as well.

When changing the configuration schema, increment `ConfigClient.CurrentConfigVersion` and add defaults in `Config.cs` or the relevant settings class. Files carrying a newer schema version than the mod supports are not overwritten; loading reports an error.

## Repository contents

This repository contains the mod assets and source code under `paxel/`, its icon and metadata, and `LICENSE.txt`, `README.md`, `TODO.md`, and `CHANGELOG.md`.

Build projects, scripts, editor settings, automated tests, and development tooling are maintained locally and are intentionally excluded from this repository.
