# Changelog

All notable changes to this mod.

## 2.0.5

- Simplified Paxel assembly with Toolsmith 1.2.20 to a Paxel head, a handle, and a binding. Assemble the parts in hand, at the Toolsmith workbench, or in the crafting grid when Toolsmith's optional grid crafting is enabled. Paxel head recipes remain available, and the original assembly recipes remain available without Toolsmith.
- Fixed stone Paxel assembly with a bone handle. In-hand, workbench, and grid assembly now produce the bone variant where available. Fixed competing grid recipes that could select the wrong variant.
- Fixed the rendering of unbound Paxel heads with stick and bone handles. Aligned crafted Toolsmith handles and grips with metal Paxel heads.
- Updated the Paxel mod icon.
- Verified the release ZIP in single-player on Vintage Story 1.22.8 with and without Toolsmith 1.2.20.
- Published `paxel_v2.0.5.zip` with English release notes on [GitHub](https://github.com/Mandikor/Vintage.Story.Paxel/releases/tag/v2.0.5) and [Vintage Story Mod DB](https://mods.vintagestory.at/paxel).

## 2.0.4

- Added optional KRPG Enchantment 1.5.5 support. Fortunate uses the effective Paxel tool type for each target, and Durable reduces incoming wear before Toolsmith calculates component damage. Gameplay tests confirmed Efficient I and Fortunate in single-block and pattern mining, and Durable in both mining modes and during tree felling.
- Tested KRPG Enchantment with CAN Jewelry, Toolsmith, and both six-mod leveling setups. Both setups produced no duplicate drops or unintended self-repair.

- Confirmed that the game starts with the `paxel_v2.0.4.zip` release package and that KRPG Enchantment 1.5.5 support works in single-player. Multiplayer testing remains open.
- Verified that Paxel 2.0.4 loads and works as expected in single-player on Vintage Story 1.22.8 using the published release ZIP.
- Published `paxel_v2.0.4.zip` on [Vintage Story Mod DB](https://mods.vintagestory.at/paxel) with English release notes covering the changes since 1.6.1. Added an AI disclosure to the mod page.

## 2.0.3

- Added CAN Jewelry 0.8.4 support for bronze, silver, gold, iron, meteoric iron, and steel Paxels. In-game tests confirmed socket and gem compatibility, mining speed, ore yield, and Temporal Grasp in single-block and pattern mining, including correct drops when the tool broke.
- Added visible gemstones to both the standard and shiny metal Paxel models. In-game tests confirmed correct placement in the inventory, in first- and third-person views, and during tool animations.
- Moved the CAN Jewelry gem placement rules to `assets/paxel/compatibility/canjewelry/config/gemvisuals/`. A single-player test with the rebuilt `paxel_v2.0.3.zip` confirmed that the game started and gems displayed correctly on both models. Multiplayer testing remains open.
- Preserved the percentage of durability remaining when inserting, removing, or swapping amethysts with or without Toolsmith. Repeated swaps caused no self-repair.
- Prevented duplicate gem recovery when a Toolsmith Paxel head breaks. Tests confirmed that gems stayed in surviving heads after handle or binding failure and retained their bonuses after reassembly.
- Tested CAN Jewelry and Toolsmith 1.2.20 together with both six-mod leveling setups, one using xSkills Fork and the other Null Skills. All bonuses worked without duplicate drops or self-repair.

## 2.0.2

- Verified compatibility with Ardyn Leveling 1.0.85 and Prosequor 1.2.0-rc.3 in a joint gameplay test. Saved Ardyn modes triggered no extra mining, either immediately or after a delay. No Paxel code changes were needed.

- Added flint, obsidian, and copper Paxels to Primitive Survival tree hollow loot. An in-game test with Primitive Survival 5.1.4 confirmed that all three variants appeared in tree hollows and displayed correctly after adjusting `inTreeHollowTransform`.

## 2.0.1

- Fixed head recovery for existing Paxels crafted outside Toolsmith. In-game tests confirmed that Toolsmith 1.2.20 returns the matching Paxel head for both stone and metal tools.
- Limited durability refunds to the wear Toolsmith applied to the Paxel head on each block or trunk. Separate gameplay tests with xSkills Fork 1.1.16 and Null Skills 0.4.12 confirmed correct durability calculations without self-repair.
- Verified mining speed and tool wear in single-player tests with Toolsmith 1.2.20 and both six-mod leveling setups. Each setup combined Level UP, Seraph Leveling, Ardyn Leveling, Journeyman Skills, and Prosequor with either xSkills Fork or Null Skills.

## 2.0.0

**Starting a new world with Paxel 2.0.0 is strongly recommended.** Compatibility with worlds that used an earlier version of Paxel or Paxel Vanilla is unverified.

- Verified that a new single-player world starts successfully with the `paxel_v2.0.0.zip` release package.
- Verified Toolsmith 1.2.20 compatibility in-game with a copper Paxel. Workbench assembly preserved mining modes, sharpening affected mining speed, and the head, handle, and binding wore down during use. Breaking a component stopped both pattern mining and tree felling and returned the surviving parts.
- Added optional Journeyman Skills 1.9.1 support for pattern mining. In-game testing confirmed one XP award per eligible removed block, including the block that breaks the Paxel. Journeyman's secondary mining patterns stay inactive during Paxel mining.
- Added Journeyman Skills woodcutting XP based on the number of eligible logs removed by Paxel tree felling. In-game testing confirmed the woodcutting XP award.
- Applied Journeyman Skills speed and tool wear perks according to the Paxel's effective tool type. In-game testing confirmed both effects.
- Applied Journeyman Skills woodcutting and digging yield bonuses per eligible block. In-game testing confirmed the expected yield when felling trees and digging mixed-material patterns.

- Added optional Level UP 3.1.1 support for XP per block removed by pattern mining and for the tree-felling bonus. In-game testing confirmed XP for single-block mining, pattern mining, and tree felling.
- Added Level UP smithing XP for casts taken from standalone Paxel molds by right-clicking or breaking the mold. In-game testing confirmed one award per cast with single-use molds, reusable molds, and molds in Mold Frame.
- Verified Level UP mining-speed and ore-yield bonuses in single-block and pattern mining.
- Added optional Seraph Leveling 1.24.1 support for pattern mining. In-game testing confirmed that mining progress was credited to the Paxel variant used.
- Verified Seraph Leveling's mining-speed bonus in single-block and pattern mining.
- Verified that Seraph Leveling counts each removed block once in checkerboard and ore-vein mining, including the block that breaks the Paxel.
- Added optional Ardyn Leveling 1.0.81 support for digging and tree felling. In-game testing confirmed digging, tree-felling, and rock-mining XP.
- Passed the effective Paxel tool type to Ardyn's mining-speed and tool-wear hooks and supplied its axe wear context during tree felling. In-game testing confirmed the speed and wear effects.
- Forced Ardyn's internal mining mode to single-block for Paxel. In-game testing confirmed that a saved Ardyn mode no longer triggers a second mining pattern.
- Verified Ardyn's casting talents and one XP award per cast with both standalone and framed Paxel molds.
- Verified xSkills Fork, Level UP, Seraph Leveling, and Ardyn Leveling together in-game. Each mod awarded XP once for its eligible actions, and tool wear and metal consumption behaved as expected.
- Verified the same setup with Journeyman Skills also active. Each of the five mods awarded XP once per eligible action, Paxel kept control of mining patterns, and tool wear behaved as expected.
- Added optional Prosequor 1.1.7 support. In-game testing confirmed one XP award per eligible rock, ore, or digging block removed in single-block and pattern mining, including the block that breaks the Paxel. Tree felling awarded forestry XP, and the number of trunks felled on tool break matched the remaining durability.
- Verified Prosequor's speed, tool wear, and yield bonuses in-game. Metalworking XP was awarded when casts hardened in standalone Paxel molds and in the separate Mold Frame mod.
- Verified Paxel in-game with all six leveling mods active together: xSkills Fork, Level UP, Seraph Leveling, Ardyn Leveling, Journeyman Skills, and Prosequor.
- Added optional Null Skills 0.4.12 support. Gameplay tests confirmed one XP award per eligible block or trunk, including the last one on tool break, and no extra mining from Null Skills' vein or tunnel modes.
- Verified tool-specific mining speed, wear, and yield bonuses with Null Skills. Its forestry wear bonus can save the last durability point. Verified metalworking XP and the Smelter bonus once per amount of metal poured into standalone Paxel molds or Paxel molds in Mold Frame.
- Verified a second six-mod setup with Null Skills, Level UP, Seraph Leveling, Ardyn Leveling, Journeyman Skills, and Prosequor. Each mod awarded XP once per eligible action. Keep xSkills Fork 1.1.16 and XLib Fork 1.0.44 disabled in this setup because their shared entity behavior registrations conflict with Null Skills during startup.

- Relaunched Paxel with support limited to vanilla Vintage Story tools and materials for now.
- Changed the mod ID and asset domain to `paxel` and named the creative inventory tab **Paxel** in all 34 locales.
- Added the native block-breaking crack overlay to eligible pattern targets during mining.
- Scaled pattern mining time by the square root of the eligible target count. Four targets take twice as long as a single block.
- Reduced the Paxel loot chances in cracked tool vessels and the copper tool randomizer.
- Renamed the main item class to `ItemPaxel` and added English documentation comments to the mod source.

- Removed the mold frame block, recipe, shape, renderers, handbook container hook, frame translations, and frame-only xSkills casting bridge after extraction into the standalone Mold Frame mod. Paxel molds, casting recipes, reuse settings, and mining compatibility remain in Paxel.

- Added a configurable held-key override for temporary single-block mining (default V), with matching preview, per-player server synchronization, localized interaction hints, and guide instructions in all 34 languages. Releasing the key restores the selected pattern without changing saved item modes. Natural tree felling and existing xSkills integration are preserved.

- Reduced stone Paxel grid recipes from ten templates to seven by merging the separate peridotite recipes into the shared material variants. Stone Paxel assembly now requires two ropes instead of four. Updated material-disable patches while preserving handle ingredients, returned items, and crafting layouts.

- Reduced metal Paxel grid recipes from ten templates to seven by using the bronze assembly recipes for copper as well. Iron, meteoric iron, and steel recipes remain unchanged. Updated material-disable patch indices and coverage for the consolidated templates.

- Material switches now also exclude disabled metals from the Paxel head smithing recipe through `skipVariants`.
- Restricted mining modes by Paxel material: stone, including bone handles, has three modes; copper, bronze alloys, gold, and silver have five; iron, meteoric iron, and steel have six. Invalid or unavailable saved modes fall back to single-block mining. Restrictions are also enforced on the server.
- Neighbor updates are triggered for every block position actually changed by pattern mining, allowing unstable neighboring blocks to check their support again after the entire pattern has been mined.
- Shifted the checkerboard pattern by one cell: it targets twelve blocks and leaves the selected block intact. Natural trunks use normal tree felling regardless of the selected mode, and neighboring natural trunks are excluded from area patterns. Updated the preview and checkerboard icon.
- Added six Paxel mining modes accessible with F, each with its own SVG icon and localized name. Area patterns remain in the selected block-face plane; ore veins use a configurable spherical radius (default 20) and block limit (default 256). Added server-side mining, configuration synchronization, and an optional highlight preview. Increased the configuration schema to version 2 and suppressed duplicate native xSkills area modes.
- Added optional compatibility with xSkills Fork and xLib Fork. Tool queries for mining speed, momentum, and durability bonuses use the actual Paxel mining context without changing the shared `Tool` field. Tree felling invokes the original durability hook for each log block; XP remains handled by existing block events.
- Paxel mining animations are explicitly started through the first- and third-person animation managers during client-side mining. Running animations are not restarted every mining tick, and the previous animation stops when the material changes. Animation selection is independent of when the mouse button was pressed, and the tool-specific holding pose is limited to active use.
- Expanded language coverage from four to 34 files, using English as the reference. Corrected existing translations, added missing descriptions, and supplied display names for glue sticks and mold frames. At this stage, all languages contained the same 71 keys and covered all 405 item and block variants.
- Consolidated the 16 material-specific grid recipe files into `paxel-stone.json` and `paxel-metal.json`. Ten templates in each file use named material wildcards and `allowedVariants` to generate the same 85 crafting recipes. Replaced the 16 disabler files with `paxel-recipes.json`; configuration switches exclude materials through `skipVariants` without disabling the other variants of a template.
- Finished Paxels use four shared shapes instead of 23 material-specific files: stone and metal, each with a normal and a shiny version, based on the previous flint and copper shapes. Material, handle, and binding textures remain specific to each variant; obsidian, gold, and silver retain their reflection effects. Iron, meteoric iron, and steel now also use the shared metal geometry, while andesite uses the shared stone geometry.
- Added a configuration schema version. Loading preserves existing values and fills missing entries and empty sections with defaults; the saved, normalized instance is used immediately.

## 1.1.0 – 2026-11-15

### Changed

- **One Paxel instead of three:** Consolidated the previous `paxel-{material}-mp`, `paxel-{material}-ma`, and `paxel-{material}-ms` variants into a single `paxel-{material}` item.
- **Automatic tool behavior:** The tool type (pickaxe, axe, or shovel) now follows the material of the selected block. Manual tool-type switching with F has been removed.
- **Dynamic animation:** Attack and use animations automatically match the material of the block being mined. Simply targeting a block retains the neutral pickaxe animation.
- **Dynamic holding pose:** The Paxel is held like a pickaxe, axe, or shovel only while mining. Its pose no longer changes with every targeted block while walking around.
- **Tree felling:** Felling entire trees is now triggered by block material (`Wood`/`Leaves`) instead of the former axe mode.

### Removed

- Item variants with the `-mp`, `-ma`, and `-ms` suffixes, along with their tool-mode text and translations.
- Axe and shovel ready/idle animations (`axeready`, `shovelready`, `shovelidle`). They are no longer used because the holding pose changes only when mining.

### Fixed

- **Bone and meteoric iron variant properties:** The `*ByType` keys were ordered so that more general entries overwrote `bone-flint`, `bone-obsidian`, `bone-andesite`, and similar variants, as well as `meteoriciron`. More specific entries now come first.

## 1.0.1 – 2026-11-14

### Fixed

- **Third-person attack animation:** Axe mode used the nonexistent `axehit` animation. The mod now uses the animations defined in the item type (`pickaxe`, `axechop`, `shoveldig`).
- **Tree felling:** Custom duplicate definitions of `ICustomTreeFellingBehavior` and `EnumTreeFellingBehavior` hid the vanilla types, causing the behavior of vanilla blocks such as bamboo and fruit tree branches to be ignored. Removed the duplicates so the vanilla types are used.
- **Disabling stone Paxel recipes:** Disabling a stone Paxel left its corresponding `paxelhead` recipe active because the seventh patch was missing. The disabler patches for andesite, basalt, chert, flint, granite, obsidian, and peridotite now cover all seven recipes.
- **Configuration merging:** A missing entry in an existing configuration file could cause an exception that reset the entire configuration to defaults. Missing entries now retain their default values while existing values are preserved.
- **`gluedstick` cooking recipe:** Removed because it referenced the nonexistent `glued-stick-hot` item.
- **`paxelhead-old` smithing recipe:** Removed because it produced a nonexistent item (`paxelhead-old-{metal}`) and conflicted with the regular `paxelhead` recipe.

### Cleanup

- Removed decompiler artifacts from `SetToolMode`: replaced `DefaultInterpolatedStringHandler` with normal string interpolation, introduced descriptive variable names, and consolidated mode branches.
- Removed the unused, write-only `toolMode` item attribute.
- Renamed the `schematic-glider` texture key to `schematic-paxel` in the shape and item type.
- Moved unused source files (`ItemPaxel`, `ItemPaxelTier1`–`ItemPaxelTier4`, `ItemSchematicPaxel`, `BlockMoldFrame`) to the local, untracked `unused/` directory.
