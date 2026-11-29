using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace UEBS2ArmyCap
{
    /// <summary>
    /// Locale-proof float &lt;-&gt; text conversion.
    ///
    /// The game mixes current-culture formatting (string.Concat(float) writes
    /// "1,5" on e.g. Swedish Windows) with InputField character validation for
    /// DecimalNumber fields, which only accepts digits and one '.' - so the
    /// comma is silently stripped and "1.5" becomes "15" after a save/load
    /// round trip. float.Parse is equally culture-sensitive and misreads
    /// "5.6" on such systems. Everything now formats with '.' and parses
    /// both '.' and ','.
    /// </summary>
    internal static class TextUtil
    {
        public static string FmtSingle(float v)
        {
            return v.ToString("0.######", CultureInfo.InvariantCulture);
        }

        public static float ParseSingle(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return 0f;
            string t = text.Trim();
            if (float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                return v;
            t = t.Replace(',', '.');
            if (float.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
                return v;
            Plugin.Log.LogWarning($"Could not parse '{text}' as a number, using 0.");
            return 0f;
        }
    }

    /// <summary>
    /// Rewrites float &lt;-&gt; text conversions inside BattleMenu to use
    /// TextUtil:
    ///   box System.Single + string.Concat(object) -> TextUtil.FmtSingle(float)
    ///   float.Parse(string)                        -> TextUtil.ParseSingle(string)
    /// int conversions are left untouched.
    /// </summary>
    [HarmonyPatch]
    internal static class FloatTextPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            return new[]
            {
                AccessTools.Method(typeof(BattleMenu), "LoadBattle"),               // Space/Rank restored from save
                AccessTools.Method(typeof(BattleMenu), "InitUnitStats"),            // custom unit editor fill
                AccessTools.Method(typeof(BattleMenu), "InitCustomUnitStats"),      // custom unit editor fill
                AccessTools.Method(typeof(BattleMenu), nameof(BattleMenu.CheckInputValues)),
                AccessTools.Method(typeof(BattleMenu), nameof(BattleMenu.SaveCustomUnit)), // float.Parse(MoveSpeed.text)
                AccessTools.Method(typeof(BattleMenu), nameof(BattleMenu.AddArmy)),
                AccessTools.Method(typeof(BattleMenu), "Update"),
                AccessTools.Method(typeof(MinMaxValues), "LockInput"),             // clamp rewrite on end-of-edit
            };
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
        {
            var codes = new List<CodeInstruction>(instructions);
            MethodInfo fmt = AccessTools.Method(typeof(TextUtil), nameof(TextUtil.FmtSingle));
            MethodInfo parseSingle = AccessTools.Method(typeof(TextUtil), nameof(TextUtil.ParseSingle));
            int fmtCount = 0;
            int parseCount = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                CodeInstruction ci = codes[i];

                if (ci.opcode == OpCodes.Box && ci.operand is Type boxed && boxed.FullName == "System.Single"
                    && i + 1 < codes.Count
                    && IsStringConcatObject(codes[i + 1]))
                {
                    ci.opcode = OpCodes.Call;
                    ci.operand = fmt;
                    codes.RemoveAt(i + 1);
                    fmtCount++;
                    continue;
                }

                if (ci.opcode == OpCodes.Call && ci.operand is MethodInfo m && IsFloatParseString(m))
                {
                    ci.operand = parseSingle;
                    parseCount++;
                }
            }

            Plugin.Log.LogInfo(
                $"Locale-proof float text in {original.DeclaringType?.Name}.{original.Name}: " +
                $"{fmtCount} format, {parseCount} parse site(s).");
            return codes;
        }

        private static bool IsStringConcatObject(CodeInstruction ci)
        {
            return ci.opcode == OpCodes.Call
                && ci.operand is MethodInfo m
                && m.DeclaringType == typeof(string)
                && m.Name == nameof(string.Concat)
                && m.GetParameters().Length == 1
                && m.GetParameters()[0].ParameterType == typeof(object);
        }

        private static bool IsFloatParseString(MethodInfo m)
        {
            return m.DeclaringType == typeof(float)
                && m.Name == nameof(float.Parse)
                && m.GetParameters().Length == 1
                && m.GetParameters()[0].ParameterType == typeof(string);
        }
    }

    // NOTE: MinMaxValues.LockInput is handled by FloatTextPatch above - its
    // float.Parse/string.Concat calls are replaced with the locale-proof
    // versions while the vanilla min/max clamping stays intact.
}
