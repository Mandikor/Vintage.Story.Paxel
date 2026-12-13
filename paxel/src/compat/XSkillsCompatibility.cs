using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using paxel.src.item;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

#nullable enable

namespace paxel.src.compat
{
    // Optional bridge: no compile-time dependency on either xSkills or xLib.
    /// <summary>Integrates Paxel mining with optional xSkills and xLib Fork tool effects.</summary>
    internal static class XSkillsCompatibility
    {
        private const string HarmonyId = "paxel.compat.xskills";
        private static readonly object Gate = new();
        private static readonly FieldInfo ToolField = AccessTools.Field(typeof(CollectibleObject), nameof(CollectibleObject.Tool));
        private static readonly MethodInfo Resolver = AccessTools.Method(typeof(XSkillsCompatibility), nameof(ReadTool));
        private static Harmony? harmony;
        private static int users;
        private static volatile bool enabled;
        private static Action<CollectibleObject, Block, IWorldAccessor, Entity, ItemSlot>? treeDurability;

        [ThreadStatic]
        private static ToolContext? current;

        /// <summary>Installs the compatibility patches for the first caller and shares them with subsequent callers.</summary>
        public static bool Acquire(ICoreAPI api)
        {
            bool xSkills = api.ModLoader.IsModEnabled("xlibfork") || api.ModLoader.IsModEnabled("xskillsfork");
            bool nullSkills = api.ModLoader.IsModEnabled("nullskills");
            if (!xSkills && !nullSkills) return false;

            lock (Gate)
            {
                if (users > 0)
                {
                    users++;
                    return true;
                }

                harmony = new Harmony(HarmonyId);
                try
                {
                    if (xSkills) Install(harmony, api.Logger);
                    if (nullSkills) InstallPatternGuard(harmony, api.Logger, "NullSkills.Skills.PickaxeBehavior", "Null Skills");
                    enabled = xSkills;
                    users = 1;
                    return true;
                }
                catch (Exception exception)
                {
                    harmony.UnpatchAll(HarmonyId);
                    harmony = null;
                    treeDurability = null;
                    api.Logger.Warning("Paxel skill fork compatibility could not be enabled: {0}", exception.Message);
                    return false;
                }
            }
        }

        /// <summary>Releases a caller's patch reference and removes the patches when the last caller exits.</summary>
        public static void Release()
        {
            lock (Gate)
            {
                if (users == 0 || --users > 0) return;
                enabled = false;
                harmony?.UnpatchAll(HarmonyId);
                harmony = null;
                treeDurability = null;
                current = null;
            }
        }

        /// <summary>Resolves a compatibility type by name from the assemblies already loaded.</summary>
        private static Type? FindType(string name)
        {
            // GetType(name) avoids enumerating unrelated types with optional dependencies.
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type? type = assembly.GetType(name, false);
                if (type != null) return type;
            }
            return null;
        }

        /// <summary>Patches tool lookups, block-breaking context, and native pattern selection where supported.</summary>
        private static void Install(Harmony patcher, ILogger logger)
        {
            int patched = 0;
            foreach (var target in new[]
            {
                ("XLib.XEffects.BlockOnGettingBrokenPatch", "Prefix"),
                ("XLib.XEffects.XLibToolBehavior", "GetMiningSpeed"),
                ("XSkills.CollectingBehavior", "OnBlockBroken"),
                ("XSkills.XSkillsToolBehavior", "OnDamageItem")
            })
            {
                Type? type = FindType(target.Item1);
                if (type == null) continue;
                MethodInfo? method = AccessTools.DeclaredMethod(type, target.Item2);
                if (method == null)
                {
                    logger.Warning("Paxel xSkills compatibility: unsupported method {0}.{1}.", target.Item1, target.Item2);
                    continue;
                }

                try
                {
                    patcher.Patch(method, transpiler: new HarmonyMethod(typeof(XSkillsCompatibility), nameof(ReplaceToolReads)));
                    patched++;
                }
                catch (Exception exception)
                {
                    patcher.Unpatch(method, HarmonyPatchType.Transpiler, HarmonyId);
                    logger.Warning("Paxel xSkills compatibility skipped {0}.{1}: {2}", target.Item1, target.Item2, exception.Message);
                }
            }

            // Enter before xLib's normal-priority speed prefix; restore even on exceptions.
            MethodInfo breaking = AccessTools.Method(typeof(Block), nameof(Block.OnGettingBroken));
            patcher.Patch(breaking,
                prefix: new HarmonyMethod(typeof(XSkillsCompatibility), nameof(BeforeBlockBreaking)) { priority = Priority.First },
                finalizer: new HarmonyMethod(typeof(XSkillsCompatibility), nameof(AfterBlockBreaking)));

            BindTreeDurability();
            InstallPatternGuard(patcher, logger, "XSkills.PickaxeBehavior", "xSkills");
            logger.Notification("Paxel xSkills compatibility enabled: {0} tool readers patched; tree durability hook: {1}.",
                patched, treeDurability != null ? "active" : "pending or unavailable");
        }

        /// <summary>Blocks a skill fork's optional extra mining modes while leaving its block XP hooks active.</summary>
        private static void InstallPatternGuard(Harmony patcher, ILogger logger, string typeName, string modName)
        {
            Type? pickaxeBehavior = FindType(typeName);
            MethodInfo? nativeMode = pickaxeBehavior == null ? null : AccessTools.DeclaredMethod(pickaxeBehavior, "GetToolModeItem");
            if (nativeMode == null)
            {
                logger.Warning("Paxel {0} pattern guard unavailable: {1}.GetToolModeItem was not found.", modName, typeName);
                return;
            }

            try
            {
                patcher.Patch(nativeMode, prefix: new HarmonyMethod(typeof(XSkillsCompatibility), nameof(AllowNativePattern)));
                logger.Notification("Paxel {0} pattern guard enabled.", modName);
            }
            catch (Exception exception)
            {
                patcher.Unpatch(nativeMode, HarmonyPatchType.Prefix, HarmonyId);
                logger.Warning("Paxel {0} pattern guard unavailable: {1}", modName, exception.Message);
            }
        }

        /// <summary>Finds the xSkills tree durability hook after its patch becomes active.</summary>
        private static void BindTreeDurability()
        {
            Type? collectiblePatch = FindType("XSkills.CollectibleObjectPatch");
            MethodInfo? durability = collectiblePatch?.GetMethod("Postfix", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(CollectibleObject), typeof(Block), typeof(IWorldAccessor), typeof(Entity), typeof(ItemSlot) }, null);
            MethodInfo brokenWith = AccessTools.Method(typeof(CollectibleObject), nameof(CollectibleObject.OnBlockBrokenWith));
            if (durability != null && Harmony.GetPatchInfo(brokenWith)?.Postfixes.Any(p => p.PatchMethod == durability) == true)
            {
                treeDurability = (Action<CollectibleObject, Block, IWorldAccessor, Entity, ItemSlot>)
                    durability.CreateDelegate(typeof(Action<CollectibleObject, Block, IWorldAccessor, Entity, ItemSlot>));
            }
        }

        /// <summary>Rewrites tool field reads to use the contextual tool resolver, including reads by address.</summary>
        private static IEnumerable<CodeInstruction> ReplaceToolReads(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
        {
            LocalBuilder? tool = null;
            int replaced = 0;
            foreach (CodeInstruction instruction in instructions)
            {
                if (!Equals(instruction.operand, ToolField) ||
                    (instruction.opcode != OpCodes.Ldfld && instruction.opcode != OpCodes.Ldflda))
                {
                    yield return instruction;
                    continue;
                }

                replaced++;
                // Nullable<T>.Value/HasValue can use the address of the original field.
                // Give those calls a local copy of the contextual value instead.
                bool address = instruction.opcode == OpCodes.Ldflda;
                yield return new CodeInstruction(OpCodes.Call, Resolver).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
                if (address)
                {
                    tool ??= generator.DeclareLocal(typeof(EnumTool?));
                    yield return new CodeInstruction(OpCodes.Stloc, tool);
                    yield return new CodeInstruction(OpCodes.Ldloca, tool);
                }
            }
            if (replaced == 0) throw new InvalidOperationException("No supported Tool field reads found.");
        }

        /// <summary>Returns the scoped tool type when it applies to the collectible being queried.</summary>
        private static EnumTool? ReadTool(CollectibleObject collectible)
        {
            return current != null && ReferenceEquals(current.Collectible, collectible)
                ? current.Tool
                : collectible.Tool;
        }

        /// <summary>Suppresses skill fork pattern selection for Paxels to avoid duplicate area mining.</summary>
        private static bool AllowNativePattern(ItemSlot slot, ref SkillItem? __result)
        {
            if (slot?.Itemstack?.Collectible is not ItemPaxel) return true;
            __result = null;
            return false;
        }

        /// <summary>Creates a scoped tool context for an eligible Paxel and target block.</summary>
        public static ToolContext? ForBlock(ItemSlot? slot, Block? block, IWorldAccessor? world, BlockPos? pos)
        {
            if (!enabled || slot?.Itemstack?.Collectible is not ItemPaxel paxel || block == null) return null;
            EnumBlockMaterial material = world != null && pos != null
                ? block.GetBlockMaterial(world.BlockAccessor, pos)
                : block.BlockMaterial;
            return new ToolContext(paxel, ItemPaxel.ToolForMaterial(material));
        }

        /// <summary>Sets up the contextual tool selection before the game's block-breaking hooks run.</summary>
        private static void BeforeBlockBreaking(Block __instance, IPlayer player, BlockSelection blockSel, ItemSlot itemslot,
            out ToolContext? __state)
        {
            __state = ForBlock(itemslot, __instance, player?.Entity?.World, blockSel?.Position);
        }

        /// <summary>Restores the previous tool context and preserves any exception from the original call.</summary>
        private static Exception? AfterBlockBreaking(Exception? __exception, ToolContext? __state)
        {
            __state?.Dispose();
            return __exception;
        }

        /// <summary>Applies the xSkills durability hook to the original Paxel stack after tree damage.</summary>
        public static void AfterTreeDamage(CollectibleObject collectible, Block block, IWorldAccessor world,
            Entity byEntity, ItemSlot slot, ItemStack damagedStack)
        {
            if (!enabled || !ReferenceEquals(slot.Itemstack, damagedStack)) return;
            // xSkills may install its server patches or receive its client skill
            // configuration after our startup phase. Bind only once its hook is active.
            if (treeDurability == null) BindTreeDurability();
            // Do not refund durability onto an automatically refilled replacement tool.
            treeDurability?.Invoke(collectible, block, world, byEntity, slot);
        }

        /// <summary>Tracks a temporary tool type for a collectible and supports nested scopes on the same thread.</summary>
        internal sealed class ToolContext : IDisposable
        {
            internal readonly CollectibleObject Collectible;
            internal readonly EnumTool Tool;
            private readonly ToolContext? previous;
            private bool disposed;

            /// <summary>Pushes the requested tool type and remembers the previous thread-local context.</summary>
            internal ToolContext(CollectibleObject collectible, EnumTool tool)
            {
                Collectible = collectible;
                Tool = tool;
                previous = current;
                current = this;
            }

            /// <summary>Restores the previous context when this scope is still active.</summary>
            public void Dispose()
            {
                if (disposed) return;
                current = previous;
                disposed = true;
            }
        }
    }

    /// <summary>Manages the lifetime of the compatibility bridge on the client and server.</summary>
    public sealed class XSkillsCompatibilitySystem : ModSystem
    {
        private bool acquired;

        // xSkills Fork initializes at 0.25; keep Core's early config startup unchanged.
        /// <summary>Schedules this system after xSkills Fork initialization.</summary>
        public override double ExecuteOrder() => 0.3;

        /// <summary>Acquires a client reference to the shared compatibility bridge.</summary>
        public override void StartClientSide(ICoreClientAPI api) => acquired = XSkillsCompatibility.Acquire(api);

        /// <summary>Acquires a server reference to the shared compatibility bridge.</summary>
        public override void StartServerSide(ICoreServerAPI api) => acquired = XSkillsCompatibility.Acquire(api);

        /// <summary>Releases the bridge reference acquired by this system.</summary>
        public override void Dispose()
        {
            if (acquired)
            {
                XSkillsCompatibility.Release();
                acquired = false;
            }
            base.Dispose();
        }
    }
}
