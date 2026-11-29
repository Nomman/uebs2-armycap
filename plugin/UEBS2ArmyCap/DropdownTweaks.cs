using UnityEngine;
using UnityEngine.UI;

namespace UEBS2ArmyCap
{
    /// <summary>
    /// Tweaks for the dropdown popups in the battle setup:
    ///   - a taller opened list (more entries visible at once);
    ///   - a usable mouse-wheel speed. uGUI's ScrollRect moves the content by
    ///     scrollDelta * scrollSensitivity and scrollDelta is +-1 per wheel
    ///     notch, so the vanilla sensitivity of 1 = 1 pixel per notch.
    /// Both changes are made on each Dropdown's template, which is cloned to
    /// build the opened list, so rows cloned later inherit them too.
    /// </summary>
    internal static class DropdownTweaks
    {
        public static void Apply()
        {
            float height = Plugin.DropdownPopupHeight.Value;
            float sensitivity = Plugin.DropdownScrollSensitivity.Value;
            int changed = 0;
            foreach (Dropdown dd in Resources.FindObjectsOfTypeAll<Dropdown>())
            {
                if (dd == null || !dd.gameObject.scene.IsValid())
                    continue;
                RectTransform template = dd.template;
                if (template == null)
                    continue;
                if (height > 0f)
                    template.sizeDelta = new Vector2(template.sizeDelta.x, height);
                ScrollRect sr = template.GetComponent<ScrollRect>();
                if (sr != null && sensitivity > 0f)
                    sr.scrollSensitivity = sensitivity;
                changed++;
            }
            Plugin.Log.LogInfo(
                $"Dropdown popups tuned on {changed} dropdown(s): height {(height > 0f ? height + "px" : "vanilla")}, " +
                $"wheel sensitivity {(sensitivity > 0f ? sensitivity + "px/notch" : "vanilla")}.");
        }
    }
}
