# Paxel TODO

The mold frame has been extracted into the standalone Mold Frame mod. Frame development and frame-specific validation are tracked in that project. Paxel retains its tools, heads, molds, recipes, configuration, mining modes, and mining compatibility.

## Completed Paxel features

- [x] Relaunch as Paxel 2.0.0 with the `paxel` mod ID and asset domain, and use **Paxel** for the creative inventory tab in all 34 locales.
- [x] Provide automatic pickaxe, axe, and shovel selection with first- and third-person mining animations.
- [x] Provide material-restricted mining modes, matching previews, neighbor updates, natural tree felling, and server-controlled limits.
- [x] Confirm in-game that all eligible targets display the block-breaking crack overlay during pattern mining.
- [x] Scale pattern mining time by the square root of the eligible target count and confirm the longer mining time in-game.
- [x] Show each Paxel's selected mining mode in its tooltip; disabled modes suppress the F-key dialog without losing the saved selection.
- [x] Provide configurable temporary single-block mining, default V, with restoration of the saved pattern on release and localized controls/guide instructions.
- [x] Confirm temporary single-block mining, rebinding, checkerboard restoration, normal tree felling, and xSkills XP and bonuses in single-player gameplay.
- [x] Publish the Paxel Guide and concise item/mold descriptions in all 34 locales, using native VTML hotkeys and working item links.
- [x] Consolidate stone and metal grid recipes into seven templates each; stone assembly requires two ropes. Verify all changed recipes in single-player gameplay.
- [x] Apply material switches to grid and smithing recipes. Verify all 128 stone and 512 metal switch combinations automatically.
- [x] Preserve existing configuration values, migrate missing entries, and apply the normalized configuration immediately.
- [x] Provide MoldSingleUse for Paxel molds; fire clay molds remain reusable on cast collection while retaining thermal-shock behavior.
- [x] Confirm both reuse settings, descriptions, cast collection, and existing standalone molds in single-player gameplay.
- [x] Confirm native xSkills casting XP and Smelter behavior for standalone Paxel molds in single-player gameplay.
- [x] Confirm xSkills mining-speed, durability, and Momentum bonuses; suppress native Tunneler/Veinminer for Paxels while retaining them on vanilla pickaxes.

## Leveling integrations

### Joint gameplay test with Ardyn Leveling 1.0.85 and Prosequor 1.2.0-rc.3

- [x] Verify one XP award per eligible block per mod in single-block and pattern mining, and test tree felling through tool breakage.
- [x] Check mining speed, tool wear, yield bonuses, and casting XP with standalone Paxel molds and Mold Frame.
- [x] Confirm Ardyn digging XP for natural forest floor, packed dirt, and dry packed dirt.
- [x] Verify that saved Ardyn vein and area modes trigger no immediate or delayed second mining pattern.

### Earlier integration tests

- [x] Level UP 3.1.1 — Add pattern XP and the tree-felling bonus. Confirm single-block, pattern, and tree-felling XP in-game.
- [x] Level UP 3.1.1 — Confirm one smithing XP award per cast in-game with standalone single-use and reusable Paxel molds and with Paxel molds in Mold Frame.
- [x] Level UP 3.1.1 — Confirm mining-speed and ore-yield bonuses in-game for both single-block and pattern mining.
- [x] Seraph Leveling 1.24.1 — Report eligible pattern blocks to Seraph. Confirm in-game that progress is credited to the Paxel variant used.
- [x] Seraph Leveling 1.24.1 — Confirm the mining-speed bonus in-game for both single-block and pattern mining.
- [x] Seraph Leveling 1.24.1 — Confirm in-game that checkerboard and ore-vein mining count each eligible removed block once, including the block that breaks the Paxel.
- [x] Ardyn Leveling 1.0.81 — Add digging and tree-felling XP. Confirm digging, tree-felling, and native rock-mining XP in-game.
- [x] Ardyn Leveling 1.0.81 — Use the effective Paxel tool type for speed and wear and supply Ardyn's axe wear context during tree felling. Confirm mining speed and tool wear in-game.
- [x] Ardyn Leveling 1.0.81 — Force Ardyn's internal single-block mode for Paxel and confirm in-game that a saved Ardyn mode does not trigger a second pattern.
- [x] Ardyn Leveling 1.0.81 — Confirm casting talents and one XP award per completed cast in-game with both standalone Paxel molds and molds in Mold Frame.
- [x] Test xSkills Fork, Level UP, Seraph Leveling, and Ardyn Leveling together with Paxel. Confirm one XP award per mod for eligible actions and verify tool wear and casting metal consumption.

- [x] Journeyman Skills 1.9.1 — Confirm one XP award per eligible removed pattern block, including the block that breaks the Paxel, and verify that Journeyman's secondary patterns stay inactive.
- [x] Journeyman Skills 1.9.1 — Use the number of eligible logs removed for the tree-felling XP award and confirm woodcutting XP in-game.
- [x] Journeyman Skills 1.9.1 — Apply speed and wear perks for the effective Paxel tool type and verify both effects in-game.
- [x] Journeyman Skills 1.9.1 — Verify in-game that woodcutting and digging yield bonuses are applied per eligible block during tree felling and mixed-material digging.
- [x] Test Journeyman Skills together with xSkills Fork, Level UP, Seraph Leveling, and Ardyn Leveling. Confirm one XP award per mod for eligible actions, no secondary mining patterns, and expected tool wear.
- [x] Prosequor 1.1.7 — Confirm one XP award per eligible rock, ore, or digging block in single-block and pattern mining, including the block that breaks the Paxel.
- [x] Prosequor 1.1.7 — Confirm forestry XP during tree felling and verify that remaining durability limits the number of trunks felled when the Paxel breaks.
- [x] Prosequor 1.1.7 — Confirm speed, tool wear, and yield bonuses in-game.
- [x] Prosequor 1.1.7 — Confirm metalworking XP when casts harden in standalone Paxel molds and in Paxel molds in Mold Frame.
- [x] Test Paxel with all six leveling mods active together: xSkills Fork, Level UP, Seraph Leveling, Ardyn Leveling, Journeyman Skills, and Prosequor.
- [x] Null Skills 0.4.12 — Confirm one XP award per eligible block or trunk in single-block mining, pattern mining, and tree felling, including the last target on tool break. Verify that vein and tunnel modes trigger no extra mining.
- [x] Null Skills 0.4.12 — Confirm tool-specific speed, wear, and yield bonuses. Verify that the forestry wear bonus can save the last durability point.
- [x] Null Skills 0.4.12 — Confirm metalworking XP and the Smelter bonus once per amount of metal poured into standalone Paxel molds or Paxel molds in Mold Frame.
- [x] Test Null Skills with Level UP, Seraph Leveling, Ardyn Leveling, Journeyman Skills, and Prosequor. Confirm one XP award per mod per eligible action.
- [x] Verify the startup conflict when Null Skills 0.4.12 loads alongside xSkills Fork 1.1.16 and XLib Fork 1.0.44. The two forks share entity behavior registrations. Keep xSkills Fork and XLib Fork disabled in the Null Skills setup.

## Primitive Survival 5.1.4 compatibility

- [x] Add flint, obsidian, and copper Paxels to tree hollow loot and enable the integration by default.
- [x] Confirm in-game that all three variants appear in tree hollows and display correctly after adjusting `inTreeHollowTransform`.

## Toolsmith 1.2.20 compatibility

- [x] Assemble a copper Paxel at the Toolsmith workbench and confirm that its mining modes work.
- [x] Confirm that sharpening affects mining speed and that the head, handle, and binding wear down during single-block and pattern mining.
- [x] Verify that breaking a component stops both pattern mining and tree felling and returns the surviving parts.
- [x] Confirm in-game that existing stone and metal Paxels crafted outside Toolsmith return the correct surviving Paxel head.
- [x] Test Toolsmith with xSkills Fork 1.1.16 in-game. Confirm correct head wear and no self-repair from durability refunds.
- [x] Test Toolsmith with Null Skills 0.4.12 in-game. Confirm correct head wear and no self-repair from durability refunds.
- [x] Confirm mining speed and tool wear in single-player tests with Toolsmith and the six-mod setup using xSkills Fork.
- [x] Confirm mining speed and tool wear in single-player tests with Toolsmith and the six-mod setup using Null Skills.

## CAN Jewelry 0.8.4 compatibility

- [x] Verify socket counts and gem insertion on every supported metal Paxel from bronze through steel.
- [x] Position gems on both sides of the Paxel head for one-, two-, and three-socket layouts.
- [x] Verify gem placement in-game on both metal models (`paxel-metal` and `paxel-metal-shiny`) in the inventory, in first- and third-person views, and during tool animations.
- [x] Confirm mining speed and ore yield bonuses in single-block and pattern mining, including correct ore drops on tool breakage.
- [x] Verify that swapping amethysts repeatedly preserves the percentage of durability remaining without self-repair, both with and without Toolsmith.
- [x] Confirm that each of three gems was recovered exactly once when the Toolsmith head broke.
- [x] Break the handle and binding separately. Confirm that the surviving head retains its gems and all bonuses work after reassembly.
- [x] Test Temporal Grasp with Ardyn Leveling and Prosequor in single-block and pattern mining. Confirm no duplicate drops, including on tool breakage.

Both combined tests used CAN Jewelry 0.8.4, Toolsmith 1.2.20, Level UP, Seraph Leveling, Ardyn Leveling, Journeyman Skills, and Prosequor.

- [x] Add xSkills Fork as the sixth leveling mod. Verify all bonuses with no duplicate drops or self-repair.
- [x] Add Null Skills as the sixth leveling mod. Verify all bonuses with no duplicate drops or self-repair.

## KRPG Enchantment 1.5.5 compatibility

- [x] Verify that Paxels can be enchanted and that Efficient I speeds up single-block and pattern mining.
- [x] Confirm that Fortunate uses the effective tool type for ore and digging blocks in both mining modes, including the block that breaks the Paxel.
- [x] Verify Durable during single-block mining, pattern mining, and tree felling with and without Toolsmith.
- [x] Test Fortunate and Temporal Grasp with Ardyn Leveling and Prosequor. Confirm no duplicate drops in either mining mode, including on tool breakage.

Both combined tests used KRPG Enchantment, CAN Jewelry, Toolsmith, Level UP, Seraph Leveling, Ardyn Leveling, Journeyman Skills, and Prosequor.

- [x] Test the setup with xSkills Fork as the sixth leveling mod. Confirm expected wear without duplicate drops or self-repair.
- [x] Test the setup with Null Skills as the sixth leveling mod. Confirm expected wear without duplicate drops or self-repair.

## Frame extraction

- [x] Back up the original Paxel implementation on the GitHub branch dev-backup.
- [x] Remove frame block/entity registration, source files, recipe, and frame-only shape.
- [x] Remove the frame handbook container hook and the frame-only xSkills casting adapter; retain mining compatibility and native standalone casting.
- [x] Remove frame language keys, guide sections, and links in all 34 locales.
- [x] Remove frame-only local tests and retain standalone Paxel mold/configuration checks. The reduced suite passes 399 automated checks after extraction.
- [x] Complete a single-player smoke test after removing the frame implementation. The post-extraction gameplay test was confirmed successful.
- [x] Verify in-game that Paxel molds can be inserted into and removed from the separate Mold Frame, filled, and used to cast Paxel heads. With the default settings, fire clay molds remain reusable and other molds break when the cast head is collected. Empty and filled molds above the consumed mold slide down.

## Release package validation

- [x] Verify that a new single-player world starts successfully with the `paxel_v2.0.0.zip` release package.
- [x] Start the game in single-player with the rebuilt `paxel_v2.0.3.zip` and confirm that gems display correctly on both metal Paxel models after moving the CAN Jewelry rules to `assets/paxel/compatibility/canjewelry/config/gemvisuals/`.

- [x] Start the game in single-player with `paxel_v2.0.4.zip` and confirm that KRPG Enchantment 1.5.5 support works as expected.
- [x] Verify that the published `paxel_v2.0.4.zip` loads and works as expected in single-player on Vintage Story 1.22.8.
- [x] Publish `paxel_v2.0.4.zip` with English release notes on [Vintage Story Mod DB](https://mods.vintagestory.at/paxel) and add the AI disclosure to the mod page.
- [x] Test `paxel_v2.0.5.zip` in single-player on Vintage Story 1.22.8. Verify Toolsmith 1.2.20 assembly and rendering, and confirm the original recipes still work without Toolsmith.
- [x] Publish `paxel_v2.0.5.zip` with English release notes on [GitHub](https://github.com/Mandikor/Vintage.Story.Paxel/releases/tag/v2.0.5) and [Vintage Story Mod DB](https://mods.vintagestory.at/paxel).

## Multiplayer validation

- [ ] Test two players using Paxels of the same material with different mining modes and target materials.
- [ ] Verify server-controlled settings, previews, permissions, drops, XP, durability, and neighbor updates.
- [ ] Verify the crack overlay and target-count mining time with simultaneous mining on a server.
- [ ] Verify client/server agreement for the configurable temporary single-block override.
- [ ] Verify standalone Paxel mold reuse settings and casting XP/Smelter behavior with xSkills.

## Working constraints

- Preserve existing Paxel gameplay and item codes unless a change is explicitly agreed.
- Do not edit user-maintained shape files without explicit authorization. The obsolete frame-only shape was removed as part of the authorized extraction.
- Keep documentation and commit messages in English.
- Record automated checks and actual gameplay validation separately.
