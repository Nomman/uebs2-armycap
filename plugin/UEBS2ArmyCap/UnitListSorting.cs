using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace UEBS2ArmyCap
{
    /// <summary>
    /// Keeps the Category and Unit dropdowns in alphabetical order.
    ///
    /// BattleMenu maps a dropdown's value straight onto an index in
    /// AllUnits[..].Armies (see BattleMenu.PrepareSpawnArmies), so sorting the
    /// option lists alone would silently change which unit every row spawns.
    /// Therefore the underlying AllUnits/Armies lists are sorted instead - the
    /// indices stay consistent everywhere - and every row's current selection
    /// is captured by name before the options are rebuilt and restored after,
    /// so no row jumps to a different unit while the game keeps updating the
    /// lists (BattleMenu calls UpdateUnitList/RefreshUiList on every add).
    /// </summary>
    internal static class UnitListSorting
    {
        internal struct RowSelection
        {
            public ParentUnitMenu row;
            public string category;
            public string unit;
        }

        public static List<RowSelection> Capture(BattleMenu bm)
        {
            var result = new List<RowSelection>();
            if (bm.UnitUiList == null)
                return result;
            foreach (ParentUnitMenu row in bm.UnitUiList)
            {
                if (row == null)
                    continue;
                result.Add(new RowSelection
                {
                    row = row,
                    category = OptionText(row.Category),
                    unit = OptionText(row.Unit),
                });
            }
            return result;
        }

        public static void Sort(BattleMenu bm)
        {
            if (!Plugin.AlphabeticalUnitLists.Value)
                return;
            List<BattleMenu.Unit> all = bm.AllUnits;
            if (all == null || all.Count == 0)
                return;

            // Stable sorts: rows keep pointing at the same entries, and
            // rebuilds of the same input always produce the same order.
            List<BattleMenu.Unit> sorted = all
                .OrderBy(u => u.Category ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .ToList();
            all.Clear();
            all.AddRange(sorted);

            foreach (BattleMenu.Unit u in all)
            {
                List<BattleMenu.MapArmy> armies = u.Armies;
                if (armies == null || armies.Count < 2)
                    continue;
                List<BattleMenu.MapArmy> sortedArmies = armies
                    .OrderBy(DisplayName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                armies.Clear();
                armies.AddRange(sortedArmies);
            }
        }

        public static void Restore(BattleMenu bm, List<RowSelection> captured)
        {
            if (!Plugin.AlphabeticalUnitLists.Value || captured == null)
                return;
            foreach (RowSelection sel in captured)
            {
                if (sel.row == null)
                    continue;
                int ci = FindByName(sel.row.Category, sel.category);
                if (ci >= 0 && sel.row.Category.value != ci)
                    sel.row.Category.value = ci; // fires ChangeCategory -> unit reset to 0
                int ui = FindByName(sel.row.Unit, sel.unit);
                if (ui >= 0 && sel.row.Unit.value != ui)
                    sel.row.Unit.value = ui;
            }
        }

        private static string DisplayName(BattleMenu.MapArmy a)
        {
            if (a == null)
                return string.Empty;
            if (a.IsCustom && a.CustomArmy != null && a.CustomArmy.CustomUnitName != null)
                return a.CustomArmy.CustomUnitName;
            if (a.army != null && a.army.BattleUnitSetting != null && a.army.BattleUnitSetting.UnitName != null)
                return a.army.BattleUnitSetting.UnitName;
            return string.Empty;
        }

        private static string OptionText(Dropdown dd)
        {
            if (dd == null || dd.options == null || dd.options.Count == 0)
                return null;
            return dd.options[Mathf.Clamp(dd.value, 0, dd.options.Count - 1)].text;
        }

        private static int FindByName(Dropdown dd, string name)
        {
            if (dd == null || name == null || dd.options == null)
                return -1;
            for (int i = 0; i < dd.options.Count; i++)
            {
                if (string.Equals(dd.options[i].text, name, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }
    }
}
