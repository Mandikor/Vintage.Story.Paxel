using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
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
        private static bool toolsmith;
        private static Action<CollectibleObject, Block, IWorldAccessor, Entity, ItemSlot>? treeDurability;
        private static ConstructorInfo? nullSkillsToolConstructor;
        private static readonly ConditionalWeakTable<CollectibleObject, CollectibleBehavior> NullSkillsTools = new();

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
                    if (nullSkills) InstallNullSkills(harmony, api.Logger);
                    toolsmith = api.ModLoader.IsModEnabled("toolsmith");
                    if (toolsmith)
                    {
                        if (xSkills) GuardRefund(harmony, api.Logger, "XSkills.CollectibleObjectPatch");
                        if (nullSkills) GuardRefund(harmony, api.Logger, "NullSkills.Skills.CollectibleObjectPatch");
                    }
                    // Enter before the forks' speed prefixes and restore even on exceptions.
                    MethodInfo breaking = AccessTools.Method(typeof(Block), nameof(Block.OnGettingBroken));
                    harmony.Patch(breaking,
                        prefix: new HarmonyMethod(typeof(XSkillsCompatibility), nameof(BeforeBlockBreaking)) { priority = Priority.First },
                        finalizer: new HarmonyMethod(typeof(XSkillsCompatibility), nameof(AfterBlockBreaking)));
                    enabled = true;
                    users = 1;
                    return true;
                }
                catch (Exception exception)
                {
                    harmony.UnpatchAll(HarmonyId);
                    harmony = null;
                    treeDurability = null;
                    nullSkillsToolConstructor = null;
                    NullSkillsTools.Clear();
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
                toolsmith = false;
                harmony?.UnpatchAll(HarmonyId);
                harmony = null;
                treeDurability = null;
                nullSkillsToolConstructor = null;
                NullSkillsTools.Clear();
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
                if (PatchToolReader(patcher, logger, FindType(target.Item1), target.Item2)) patched++;
            }

            BindTreeDurability();
            InstallPatternGuard(patcher, logger, "XSkills.PickaxeBehavior", "xSkills");
            logger.Notification("Paxel xSkills compatibility enabled: {0} tool readers patched; tree durability hook: {1}.",
                patched, treeDurability != null ? "active" : "pending or unavailable");
        }

        /// <summary>Connects Null Skills' speed and wear logic to Paxel's current target tool.</summary>
        private static void InstallNullSkills(Harmony patcher, ILogger logger)
        {
            InstallPatternGuard(patcher, logger, "NullSkills.Skills.PickaxeBehavior", "Null Skills");
            PatchToolReader(patcher, logger, FindType("NullSkills.Lib.Effects.BlockOnGettingBrokenPatch"), "Prefix");
            PatchToolReader(patcher, logger, FindType("NullSkills.Lib.Effects.LibToolBehavior"), "OnGetMiningSpeed");
            PatchToolReader(patcher, logger, FindType("NullSkills.Skills.CollectingBehavior"), "OnBlockBroken");

            var toolBehavior = FindType("NullSkills.Skills.SkillsToolBehavior");
            if (PatchToolReader(patcher, logger, toolBehavior, "OnDamageItem"))
                nullSkillsToolConstructor = toolBehavior?.GetConstructor(new[] { typeof(CollectibleObject) });
            if (nullSkillsToolConstructor == null)
                logger.Warning("Paxel Null Skills tree wear integration unavailable.");
        }

        /// <summary>Replaces direct tool field reads in one optional mod hook.</summary>
        private static bool PatchToolReader(Harmony patcher, ILogger logger, Type? type, string name)
        {
            if (type == null) return false;
            MethodInfo? method = AccessTools.DeclaredMethod(type, name);
            if (method == null)
            {
                logger.Warning("Paxel skill fork compatibility: unsupported method {0}.{1}.", type.FullName, name);
                return false;
            }

            try
            {
                patcher.Patch(method, transpiler: new HarmonyMethod(typeof(XSkillsCompatibility), nameof(ReplaceToolReads)));
                return true;
            }
            catch (Exception exception)
            {
                patcher.Unpatch(method, HarmonyPatchType.Transpiler, HarmonyId);
                logger.Warning("Paxel skill fork compatibility skipped {0}.{1}: {2}", type.FullName, name, exception.Message);
                return false;
            }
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

        /// <summary>Resolves the block wear refund overload shared by both skill forks.</summary>
        private static MethodInfo? RefundMethod(string typeName) =>
            FindType(typeName)?.GetMethod("Postfix", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(CollectibleObject), typeof(Block), typeof(IWorldAccessor), typeof(Entity), typeof(ItemSlot) }, null);

        /// <summary>Guards the fork's refund before it can write an unearned durability point.</summary>
        private static void GuardRefund(Harmony patcher, ILogger logger, string typeName)
        {
            var refund = RefundMethod(typeName);
            if (refund == null)
            {
                logger.Warning("Paxel Toolsmith refund hook unavailable for {0}.", typeName);
                return;
            }
            patcher.Patch(refund, prefix: new HarmonyMethod(typeof(XSkillsCompatibility), nameof(AllowRefund)));
        }

        /// <summary>Only the original Paxel can recover a point lost on this target.</summary>
        private static bool AllowRefund(CollectibleObject __0, ItemSlot __4)
        {
            var context = current;
            if (context?.OriginalStack == null || !ReferenceEquals(context.Collectible, __0) ||
                !ReferenceEquals(context.Slot, __4)) return true;
            return ReferenceEquals(context.OriginalStack, __4.Itemstack) &&
                __0.GetRemainingDurability(context.OriginalStack) < context.HeadBefore;
        }

        /// <summary>Finds the xSkills tree durability hook after its patch becomes active.</summary>
        private static void BindTreeDurability()
        {
            MethodInfo? durability = RefundMethod("XSkills.CollectibleObjectPatch");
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
            var context = ForTarget(slot?.Itemstack?.Collectible, block, world, pos);
            if (toolsmith && context != null && slot?.Itemstack is { } stack)
            {
                context.Slot = slot;
                context.OriginalStack = stack;
                context.HeadBefore = context.Collectible.GetRemainingDurability(stack);
            }
            return context;
        }

        /// <summary>Supplies the effective tool type for a direct mining-speed query.</summary>
        internal static ToolContext? ForTarget(CollectibleObject? collectible, Block? block, IWorldAccessor? world, BlockPos? pos)
        {
            if (!enabled || collectible is not ItemPaxel paxel || block == null) return null;
            EnumBlockMaterial material = world != null && pos != null
                ? block.GetBlockMaterial(world.BlockAccessor, pos)
                : block.BlockMaterial;
            return new ToolContext(paxel, ItemPaxel.ToolForMaterial(material));
        }

        /// <summary>Uses Null Skills' native wear calculation before a felled trunk can break the tool.</summary>
        internal static int TreeDamageAmount(CollectibleObject collectible, IWorldAccessor world, Entity worker, ItemSlot slot)
        {
            var constructor = nullSkillsToolConstructor;
            if (world.Side != EnumAppSide.Server || constructor == null ||
                collectible.CollectibleBehaviors.Any(behavior => constructor.DeclaringType!.IsInstanceOfType(behavior)))
                return 1;

            var tool = NullSkillsTools.GetValue(collectible,
                item => (CollectibleBehavior)constructor.Invoke(new object[] { item }));
            int amount = 1;
            var handling = EnumHandling.PassThrough;
            tool.OnDamageItem(world, worker, slot, ref amount, ref handling);
            return amount;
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
            internal ItemSlot? Slot;
            internal ItemStack? OriginalStack;
            internal int HeadBefore;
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
