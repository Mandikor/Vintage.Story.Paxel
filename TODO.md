# Paxel Vanilla TODO

Work through the following items in order. Focus on completing and explaining existing features before adding new mechanics.

## 1. Add a survival crafting recipe for the mold frame

- [x] Define a 3 × 3 recipe: hammer/saw/chisel in the top row, plank/nails and strips/plank in the middle row, and two rods/plate/two rods in the bottom row. Use iron metal parts, any wood planks, and any tool material; each tool costs 20 durability.
- [x] Craft only an empty iron frame and retain the metal variant structure for future additions.
- [x] Check handbook discoverability and verify the recipe in survival mode. Both were confirmed in game.

## 2. Complete the in-game handbook documentation

Completed: the Paxel Guide, concise item descriptions, mold distinctions, readability, and bidirectional links have been confirmed in game. Next: improve status information and interaction feedback (section 3).

- [x] Explain automatic tool selection, mining patterns, and material restrictions in a standalone Paxel Guide.
- [x] Add concise descriptions for the Paxel, Paxel heads, raw molds, single-use molds, reusable molds, and mold frame, with links back to the guide.
- [x] Explain mold insertion, pouring, cast collection, Ctrl-removal, and automatic compaction.
- [x] Explain single-use versus reusable molds, heat damage, rain cooling, and thermal shock.
- [x] Add the approved mold-frame text to the English reference and all 34 language files, with native VTML input symbols.
- [x] Verify the mold-frame description and VTML input symbols in the in-game handbook.
- [x] Translate the guide and item descriptions into all 34 supported locales, using English as the reference and preserving localization keys and placeholders.
- [x] Check the instructions and links in the in-game handbook. All links, mold descriptions, and readability were confirmed in game.

## 3. Improve status information and interaction feedback

- [x] Show the selected mining mode in the Paxel item tooltip, including a correct fallback for unsupported saved modes and labels in all 34 locales.
- [x] Verify the mode tooltip in game. Each Paxel was confirmed to display its own selected mode independently.
- [x] Verify the single-block tooltip fallback in game with mining modes disabled in the configuration. Single-block mode was displayed correctly.
- [x] Verify that re-enabling mining modes restores each Paxel’s previously selected mode in its tooltip.
- [x] Disable the native F-key mode dialog and its interaction hint when mining modes are disabled, preserving other hints and the saved mode.
- [x] Verify in game that disabling mining modes prevents the F-key dialog. The single-block tooltip was also confirmed.
- [x] Verify F-key hint visibility and restoration of the dialog and hint after re-enabling mining modes in game. Confirmed in single-player testing.
- [x] Use the native partial-selection outline for the targeted mold and prioritize its localized slot, color, fill quantity, temperature, and casting state in the information display. Keep the full overview when targeting the frame base.
- [x] Give a short explanation in all 34 locales when removal is blocked by remaining metal, a cast has not hardened, a mold is incomplete, or the frame is full. Limit feedback to one message per frame every two seconds.
- [x] Verify blocked-action messages in game. All messages and the feedback limit while holding the right mouse button were confirmed.
- [x] Keep interaction hints consistent with the actual action requirements and limit repeated messages while a button is held. State-dependent hints and held-button feedback were confirmed in game.
- [x] Verify the targeted outline and information display in game, the frame-base overview with one through four molds, and updates after molds slide down.
- [x] Verify the focused information for empty, partially filled, hot, and hardened molds. Confirmed in single-player testing.

## 4. Complete multiplayer and xSkills validation

Complete these checks before implementing further gameplay features. Fix any failures as they are discovered.

- [ ] Test two players using Paxels of the same material with different mining modes and target materials.
- [ ] Verify server-controlled settings, previews, permissions, drops, XP, durability, and neighbor updates in multiplayer.
- [ ] Test simultaneous pouring, insertion, cast collection, and mold removal at the same frame; check for duplicated or lost items and metal.
- [x] Verify world save/load with partially filled molds. Contents were preserved and filling could continue with the same metal in single-player testing.
- [ ] Test interrupted pours, multiplayer reconnects, and chunk reloads with mixed-color molds and unfinished casts.
- [x] Verify xSkills mining-speed and durability bonuses with the actual fork mods. Both were confirmed in single-player gameplay.
- [ ] Verify xSkills momentum separately in gameplay.
- [x] Add xSkills casting compatibility for the mold frame by invoking the native casting hook for each mold's actual fill delta on the server. Preserve XP modifiers, Smelter rules, and last-pour overflow refunds without duplicating the standalone mold path.
- [x] Verify casting XP gains and the Smelter bonus for framed Paxel molds in single-player gameplay. Both were confirmed.
- [ ] Complete targeted casting checks for standalone molds, partial pours, multiple molds, last-pour refunds, and multiplayer.
- [ ] Unlock the native xSkills Tunneler and Veinminer abilities and confirm they remain suppressed for Paxels while vanilla tools retain them. Gameplay verification remains pending.
- [ ] Update the README validation status with the actual results.

## 5. Optional: temporary single-block override

This is a proposal, not yet an agreed implementation.

- [ ] Decide whether the feature is still useful after the preceding improvements.
- [ ] Choose a modifier or configurable key binding that avoids existing interaction conflicts.
- [ ] While held, use single-block mining and a matching preview without changing the saved mode; releasing the key restores the selected pattern.
- [ ] Verify client/server agreement and interactions with tree felling and xSkills.

## Mold reuse configuration

- [x] Add `MoldSingleUse` (default `true`) with migration to configuration schema 3.
- [x] Apply the setting to standalone Paxel molds and framed molds; fire clay molds always remain reusable when collecting heads.
- [x] Preserve existing rain cooling and thermal-shock rules, including for fire clay.
- [x] Update configuration-sensitive tooltips, handbook entries, and guide notes in all 34 locales.
- [x] Verify both settings in game. Correct switching and display were confirmed for `true` and `false`.
- [x] Verify head collection and mold retention inside and outside the frame, including existing saved molds. Confirmed in single-player testing.
- [ ] Verify mold reuse settings and retention agree between the multiplayer server and clients.

## Working constraints

- Preserve existing gameplay and item codes unless a change is explicitly agreed.
- Do not edit the user-maintained shape files without explicit authorization.
- Keep documentation and commit messages in English.
- Run checks relevant to each change and record gameplay validation separately from automated checks.
