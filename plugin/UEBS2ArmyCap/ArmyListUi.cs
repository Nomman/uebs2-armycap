using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UEBS2ArmyCap
{
    /// <summary>
    /// Turns the army rows in the battle-setup menu into a scrollable list so
    /// more than 18 armies fit on screen, and enlarges the dropdown popups.
    ///
    /// Layout notes (from the game's own BattleMenu.AddArmy):
    ///   - every army row is a clone of the previous one, placed
    ///     sizeDelta.y * 0.49 lower, directly under their shared parent;
    ///   - the first 18 rows exactly fill the space between the column
    ///     headers and the widgets below the list.
    /// We wrap the rows into a RectMask2D viewport + ScrollRect that covers
    /// exactly that original 18-row area, so the vanilla look is preserved
    /// while extra rows become reachable by scrolling.
    /// </summary>
    internal static class ArmyListUi
    {
        private const float VanillaVisibleRows = 18f;
        private const float BottomPadding = 6f;

        private static BattleMenu menu;
        private static RectTransform viewport;
        private static RectTransform content;
        private static float pitch;
        private static float widgetHeight;
        private static float widgetTop;
        private static float centerX;
        private static bool ready;

        public static void Setup(BattleMenu bm)
        {
            try
            {
                SetupInternal(bm);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Army list UI setup failed, staying vanilla:\n" + e);
            }
        }

        private static void SetupInternal(BattleMenu bm)
        {
            menu = bm;
            if (bm.UnitUiList == null || bm.UnitUiList.Count == 0)
            {
                Plugin.Log.LogWarning("No army rows found, staying vanilla.");
                return;
            }

            RectTransform rowRt = (RectTransform)bm.UnitUiList[0].transform;
            Transform parent = rowRt.parent;

            // Row pitch used by the game when cloning rows (see BattleMenu.AddArmy).
            pitch = rowRt.sizeDelta.y * 0.49f;

            // Measure the visible widgets of a row (the inactive dropdown
            // templates are nested below the row's direct children and are
            // excluded, as is any inactive child).
            bool first = true;
            Bounds bounds = default;
            foreach (Transform child in rowRt)
            {
                if (!child.gameObject.activeSelf)
                    continue;
                RectTransform crt = child as RectTransform;
                if (crt == null)
                    continue;
                Vector3[] corners = new Vector3[4];
                crt.GetWorldCorners(corners);
                foreach (Vector3 c in corners)
                {
                    Vector3 local = rowRt.InverseTransformPoint(c);
                    if (first)
                    {
                        bounds = new Bounds(local, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        bounds.Encapsulate(local);
                    }
                }
            }
            if (first)
            {
                Plugin.Log.LogWarning("Army row has no visible widgets, staying vanilla.");
                return;
            }
            widgetHeight = bounds.size.y;
            widgetTop = bounds.max.y;
            centerX = (bounds.min.x + bounds.max.x) * 0.5f;

            // The area the vanilla 18 rows occupy.
            float regionHeight = pitch * (VanillaVisibleRows - 1f) + widgetHeight;

            // Viewport: same anchor frame as the rows themselves.
            var vGo = new GameObject("ArmyListViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            viewport = vGo.GetComponent<RectTransform>();
            viewport.SetParent(parent, false);
            viewport.anchorMin = rowRt.anchorMin;
            viewport.anchorMax = rowRt.anchorMax;
            viewport.pivot = new Vector2(0.5f, 0.5f);
            viewport.anchoredPosition = rowRt.anchoredPosition +
                new Vector2((bounds.min.x + bounds.max.x) * 0.5f, bounds.max.y - regionHeight * 0.5f);
            viewport.sizeDelta = new Vector2(bounds.size.x + 4f, regionHeight);

            Image viewportImage = vGo.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0f);
            viewportImage.raycastTarget = true; // wheel + drag over empty row areas

            // Content: top edge glued to the viewport top; rows keep their
            // vanilla positions, extra rows extend it downward.
            var cGo = new GameObject("ArmyListContent", typeof(RectTransform));
            content = cGo.GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.anchorMin = new Vector2(0.5f, 1f);
            content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(viewport.sizeDelta.x, regionHeight);

            // Scrollbar along the right edge.
            var sbGo = new GameObject("ArmyListScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            RectTransform sbRt = sbGo.GetComponent<RectTransform>();
            sbRt.SetParent(viewport, false);
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.anchoredPosition = Vector2.zero;
            sbRt.sizeDelta = new Vector2(16f, 0f);
            Image sbBg = sbGo.GetComponent<Image>();
            sbBg.color = new Color(0f, 0f, 0f, 0.35f);

            var hGo = new GameObject("Handle", typeof(RectTransform), typeof(Image));
            RectTransform hRt = hGo.GetComponent<RectTransform>();
            hRt.SetParent(sbRt, false);
            hRt.anchorMin = Vector2.zero;
            hRt.anchorMax = Vector2.one;
            hRt.offsetMin = new Vector2(3f, 3f);
            hRt.offsetMax = new Vector2(-3f, -3f);
            Image hImg = hGo.GetComponent<Image>();
            hImg.color = new Color(1f, 1f, 1f, 0.55f);

            Scrollbar scrollbar = sbGo.GetComponent<Scrollbar>();
            scrollbar.handleRect = hRt;
            scrollbar.targetGraphic = hImg;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            ScrollRect scrollRect = vGo.GetComponent<ScrollRect>();
            scrollRect.content = content;
            scrollRect.viewport = viewport;
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = Plugin.ScrollSensitivity.Value;
            scrollRect.verticalScrollbar = scrollbar;
            scrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            scrollRect.verticalScrollbarSpacing = 3f;

            // Move every existing row into the scroll content, keeping its
            // on-screen position. AddArmy clones rows under the previous row's
            // parent from here on, so future rows land in the content too.
            foreach (ParentUnitMenu row in bm.UnitUiList)
            {
                if (row != null && row.transform.parent != content)
                    row.transform.SetParent(content, true);
            }

            DropdownTweaks.Apply();

            ready = true;
            Sync();
            Plugin.Log.LogInfo(
                $"Army list scroll UI ready: {bm.UnitUiList.Count} row(s), pitch {pitch:0.#}, " +
                $"visible area {viewport.sizeDelta.x:0.#}x{viewport.sizeDelta.y:0.#}.");
        }

        public static void OnRowsChanged(BattleMenu bm)
        {
            if (!ready || bm == null || bm.UnitUiList == null)
                return;
            try
            {
                foreach (ParentUnitMenu row in bm.UnitUiList)
                {
                    if (row != null && row.transform.parent != content)
                        row.transform.SetParent(content, true);
                }
                Sync();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError("Army list sync failed:\n" + e);
            }
        }

        private static void Sync()
        {
            int count = menu.UnitUiList.Count;
            float height = widgetHeight + pitch * Mathf.Max(0, count - 1) + BottomPadding;
            content.sizeDelta = new Vector2(content.sizeDelta.x, height);
            LayoutRows();

            // Keep the scroll position valid when the list shrinks.
            float overflow = Mathf.Max(0f, height - viewport.sizeDelta.y);
            Vector2 pos = content.anchoredPosition;
            pos.y = Mathf.Clamp(pos.y, 0f, overflow);
            content.anchoredPosition = pos;
        }

        /// <summary>
        /// Places every row at a fixed offset below the content's top edge.
        /// Rows must not be anchored to the content center: Sync() resizes the
        /// content whenever armies are added or removed, which moves the center
        /// and would drag every row up or down with it. The game positions rows
        /// by localPosition (one pitch apart), so this normalizes them without
        /// fighting BattleMenu.AddArmy/RemoveArmy.
        /// </summary>
        private static void LayoutRows()
        {
            IList<ParentUnitMenu> list = menu.UnitUiList;
            for (int i = 0; i < list.Count; i++)
            {
                RectTransform rt = (RectTransform)list[i].transform;
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(-centerX, -widgetTop - pitch * i);
            }
        }

        /// <summary>True while the mouse pointer is over the army list or an open dropdown popup.</summary>
        public static bool PointerOverArmyList()
        {
            if (!ready || viewport == null)
                return false;

            Canvas canvas = viewport.GetComponentInParent<Canvas>();
            Camera cam = canvas != null ? canvas.rootCanvas.worldCamera : null; // null for overlay canvases
            if (RectTransformUtility.RectangleContainsScreenPoint(viewport, Input.mousePosition, cam))
                return true;

            // Dropdown popups render outside the viewport; don't zoom the map
            // while scrolling one of them either.
            EventSystem es = EventSystem.current;
            if (es == null)
                return false;
            var results = new List<RaycastResult>();
            es.RaycastAll(new PointerEventData(es) { position = Input.mousePosition }, results);
            foreach (RaycastResult r in results)
            {
                Transform t = r.gameObject.transform;
                while (t != null)
                {
                    // "Dropdown List" is the opened popup; "Blocker" is the
                    // full-screen click catcher that only exists while a
                    // dropdown is open.
                    if (t.name == "Dropdown List" || t.name == "Blocker")
                        return true;
                    t = t.parent;
                }
            }
            return false;
        }
    }
}
