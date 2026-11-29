using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace UEBS2ArmyCap
{
    /// <summary>
    /// Replaces the hardcoded `if (UnitUiList.Count > 17) return;` in
    /// BattleMenu.AddArmy with the configured cap and keeps the scrollable
    /// army list in sync whenever rows are added or removed.
    /// </summary>
    [HarmonyPatch(typeof(BattleMenu), nameof(BattleMenu.AddArmy))]
    internal static class AddArmyPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            int maxCheck = Plugin.MaxArmies.Value - 1;
            int replaced = 0;
            foreach (CodeInstruction ci in instructions)
            {
                if ((ci.opcode == OpCodes.Ldc_I4_S && (sbyte)ci.operand == 17) ||
                    (ci.opcode == OpCodes.Ldc_I4 && (int)ci.operand == 17))
                {
                    ci.opcode = OpCodes.Ldc_I4;
                    ci.operand = maxCheck;
                    replaced++;
                }
                yield return ci;
            }
            Plugin.Log.LogInfo($"AddArmy cap patched (18 -> {maxCheck + 1}), {replaced} constant(s) replaced.");
        }

        private static void Postfix(BattleMenu __instance)
        {
            ArmyListUi.OnRowsChanged(__instance);
        }
    }

    [HarmonyPatch(typeof(BattleMenu), nameof(BattleMenu.RemoveArmy))]
    internal static class RemoveArmyPatch
    {
        private static void Postfix(BattleMenu __instance)
        {
            ArmyListUi.OnRowsChanged(__instance);
        }
    }

    /// <summary>Builds the scrollable army list once the battle setup menu has started.</summary>
    [HarmonyPatch(typeof(BattleMenu), "Start")]
    internal static class StartPatch
    {
        private static void Postfix(BattleMenu __instance)
        {
            ArmyListUi.Setup(__instance);
        }
    }

    /// <summary>
    /// Loading a battle saved with more armies than the current MaxArmies would
    /// index past the end of UnitUiList; swallow that and keep going.
    /// </summary>
    [HarmonyPatch(typeof(BattleMenu), "LoadBattle")]
    internal static class LoadBattlePatch
    {
        private static Exception Finalizer(Exception __exception)
        {
            if (__exception != null)
                Plugin.Log.LogWarning(
                    "LoadBattle failed - the saved battle probably has more armies than the current " +
                    $"MaxArmies ({Plugin.MaxArmies.Value}). Armies that fit were kept.\n{__exception}");
            return null;
        }
    }

    /// <summary>
    /// Alphabetical unit/category lists. Runs before the game rebuilds the
    /// dropdown options so options and the lists they index into stay in the
    /// same order; selections are restored by name afterwards.
    /// </summary>
    [HarmonyPatch(typeof(BattleMenu), "RefreshUiList")]
    internal static class RefreshUiListPatch
    {
        private static void Prefix(BattleMenu __instance, out List<UnitListSorting.RowSelection> __state)
        {
            __state = null;
            try
            {
                __state = UnitListSorting.Capture(__instance);
                UnitListSorting.Sort(__instance);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Unit list sorting failed (vanilla order kept):\n" + e);
            }
        }

        private static void Postfix(BattleMenu __instance, List<UnitListSorting.RowSelection> __state)
        {
            try
            {
                UnitListSorting.Restore(__instance, __state);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Restoring unit dropdown selections failed:\n" + e);
            }
        }
    }

    /// <summary>
    /// The map zoom reads the mouse wheel every frame in BattleMenu.Update.
    /// Route those reads through a hook so the wheel scrolls the army list
    /// instead of zooming the map while the pointer is over it.
    /// </summary>
    [HarmonyPatch(typeof(BattleMenu), "Update")]
    internal static class UpdatePatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo target = AccessTools.Method(typeof(Input), nameof(Input.GetAxis), new[] { typeof(string) });
            MethodInfo replacement = AccessTools.Method(typeof(InputHook), nameof(InputHook.GetAxis));
            int replaced = 0;
            foreach (CodeInstruction ci in instructions)
            {
                if (ci.opcode == OpCodes.Call && ci.operand is MethodInfo m && m == target)
                {
                    ci.operand = replacement;
                    replaced++;
                }
                yield return ci;
            }
            Plugin.Log.LogInfo($"BattleMenu.Update wheel input hooked ({replaced} call site(s)).");
        }
    }

    public static class InputHook
    {
        public static float GetAxis(string axisName)
        {
            float value = Input.GetAxis(axisName);
            if (value != 0f && axisName == "Mouse ScrollWheel" && ArmyListUi.PointerOverArmyList())
                return 0f;
            return value;
        }
    }
}
