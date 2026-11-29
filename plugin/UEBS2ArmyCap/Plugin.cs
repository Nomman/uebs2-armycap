using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace UEBS2ArmyCap
{
    /// <summary>
    /// Raises the battle-setup army cap in UEBS2 (vanilla: 18) and makes the
    /// battle-setup UI cope with the extra armies: the army rows become
    /// scrollable and the unit-selection dropdown popups get taller.
    /// </summary>
    [BepInPlugin(GUID, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "uebs2.armycap";
        public const string Name = "UEBS2 Army Cap";
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;

        /// <summary>Maximum armies per battle (vanilla 18). Clamped to a minimum of 18.</summary>
        internal static ConfigEntry<int> MaxArmies;

        /// <summary>Height of the unit-selection dropdown popups in px (vanilla 150). 0 = leave unchanged.</summary>
        internal static ConfigEntry<float> DropdownPopupHeight;

        /// <summary>Mouse-wheel speed inside the dropdown popups (vanilla 1, which is 1 px per notch). 0 = leave unchanged.</summary>
        internal static ConfigEntry<float> DropdownScrollSensitivity;

        /// <summary>Sort the Category and Unit dropdown entries alphabetically.</summary>
        internal static ConfigEntry<bool> AlphabeticalUnitLists;

        /// <summary>Mouse-wheel speed for scrolling the army list.</summary>
        internal static ConfigEntry<float> ScrollSensitivity;

        private void Awake()
        {
            Log = Logger;

            MaxArmies = Config.Bind("General", "MaxArmies", 36,
                "Maximum number of armies that can be added to a battle (vanilla: 18). " +
                "Values below 18 are ignored. Lowering this below the army count of a saved " +
                "battle makes that battle load partially.");
            if (MaxArmies.Value < 18)
                MaxArmies.Value = 18;

            DropdownPopupHeight = Config.Bind("UI", "DropdownPopupHeight", 400f,
                "Height in pixels of the opened dropdown lists in the battle setup (vanilla: 150). " +
                "Shows more entries at once. 0 = keep vanilla height.");
            DropdownScrollSensitivity = Config.Bind("UI", "DropdownScrollSensitivity", 40f,
                "Mouse wheel speed inside the opened dropdown lists, in pixels per wheel notch " +
                "(vanilla: 1, which is barely visible). 0 = keep vanilla speed.");
            AlphabeticalUnitLists = Config.Bind("UI", "AlphabeticalUnitLists", true,
                "Sort the Category and Unit dropdown entries alphabetically.");
            ScrollSensitivity = Config.Bind("UI", "ScrollSensitivity", 50f,
                "Mouse wheel speed when scrolling the army list (vanilla scroll rects use 1).");

            var harmony = new Harmony(GUID);
            // Apply each patch class separately: a failure in one must never
            // silently disable the others (PatchAll aborts on the first throw).
            foreach (Type type in AccessTools.GetTypesFromAssembly(Assembly.GetExecutingAssembly()))
            {
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                }
                catch (Exception e)
                {
                    Log.LogError($"Failed to apply patches in {type.Name} (all other patches still active):\n{e}");
                }
            }

            Log.LogInfo($"{Name} v{Version} loaded - army cap raised to {MaxArmies.Value}.");
        }
    }
}
