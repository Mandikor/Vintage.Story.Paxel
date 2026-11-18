# Paxel Vanilla TODO

Work through the following items in order. Focus on completing and explaining existing features before adding new mechanics.

## 1. Add a survival crafting recipe for the mold frame

- [ ] Choose the recipe layout and quantities. Iron plates and rivets are proposed ingredients; the exact recipe is still to be decided.
- [ ] Craft only an empty iron frame and retain the metal variant structure for future additions.
- [ ] Check handbook discoverability and verify the recipe in survival mode.

## 2. Complete the in-game handbook documentation

- [ ] Explain automatic tool selection, mining patterns, and material restrictions.
- [ ] Explain mold insertion, pouring, cast collection, Ctrl-removal, and automatic compaction.
- [ ] Explain single-use versus reusable molds, heat damage, rain cooling, and thermal shock.
- [ ] Use English as the reference and update the supported translations without changing localization keys or placeholders.
- [ ] Check the instructions and links in the in-game handbook.

## 3. Improve status information and interaction feedback

- [ ] Show the selected mining mode in the Paxel item tooltip, including a correct fallback for unsupported saved modes.
- [ ] Prioritize the targeted mold in the frame information display, showing its color, fill quantity, temperature, and casting state.
- [ ] Give a short, localized explanation when removal is blocked by remaining metal or when a cast has not cooled sufficiently.
- [ ] Keep interaction hints consistent with the actual action requirements and avoid repeated messages while a button is held.
- [ ] Verify empty, partially filled, hot, hardened, and full-frame states in game.

## 4. Complete multiplayer and xSkills validation

Complete these checks before implementing further gameplay features. Fix any failures as they are discovered.

- [ ] Test two players using Paxels of the same material with different mining modes and target materials.
- [ ] Verify server-controlled settings, previews, permissions, drops, XP, durability, and neighbor updates in multiplayer.
- [ ] Test simultaneous pouring, insertion, cast collection, and mold removal at the same frame; check for duplicated or lost items and metal.
- [ ] Test interrupted pours, reconnects, chunk reloads, and world save/load with mixed-color molds and unfinished casts.
- [ ] Test xSkills momentum, mining-speed bonuses, and durability bonuses with the actual fork mods.
- [ ] Unlock the native xSkills area and vein-miner abilities and confirm they remain suppressed for Paxels while vanilla tools retain them.
- [ ] Update the README validation status with the actual results.

## 5. Optional: temporary single-block override

This is a proposal, not yet an agreed implementation.

- [ ] Decide whether the feature is still useful after the preceding improvements.
- [ ] Choose a modifier or configurable key binding that avoids existing interaction conflicts.
- [ ] While held, use single-block mining and a matching preview without changing the saved mode; releasing the key restores the selected pattern.
- [ ] Verify client/server agreement and interactions with tree felling and xSkills.

## Working constraints

- Preserve existing gameplay and item codes unless a change is explicitly agreed.
- Do not edit the user-maintained shape files without explicit authorization.
- Keep documentation and commit messages in English.
- Run checks relevant to each change and record gameplay validation separately from automated checks.
