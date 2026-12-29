using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace UCHPropLib
{
    /// <summary>
    /// Free play inventory: puts each prop on the page of its template, in the biggest gap that is left there. If
    /// the inventory doesn't have the template, it takes the first page with a prop of the same category.
    /// </summary>
    [HarmonyPatch(typeof(InventoryPage), "Awake")]
    internal static class InventoryPatch
    {
        private static void Prefix(InventoryPage __instance)
        {
            if (__instance.pageType == InventoryPage.PageTypes.TabletInterface)
                return;

            List<PickableBlock> entries = __instance.GetComponentsInChildren<PickableBlock>(true)
                .Where(entry => entry.gameObject.activeSelf && entry.placeablePrefab != null)
                .ToList();
            if (entries.Count == 0)
                return;

            // Headings and page numbers sit outside the part of the page that is meant for blocks.
            Rect area = Around(entries.Select(entry => BoundsIn(entries[0].transform.parent, entry)).ToList());
            foreach (PropDefinition definition in PropLibrary.Props)
            {
                if (definition.Prefab == null)
                    continue;
                PickableBlock template = entries.Find(entry => entry.placeablePrefab.Name == definition.Template);
                if (template == null && !InInventory(__instance, definition.Template))
                    template = FirstOfCategory(__instance, definition.Prefab.Category);
                if (template == null || !entries.Contains(template))
                    continue;
                try
                {
                    Transform parent = template.transform.parent;
                    PickableBlock entry = Object.Instantiate(definition.Prefab.PickableBlock, parent);
                    entry.transform.localRotation = Quaternion.identity;
                    entry.transform.localScale = Vector3.one;
                    entry.transform.localPosition = Vector3.zero;
                    List<Rect> taken = entries.Select(other => BoundsIn(parent, other))
                        .Concat(__instance.GetComponentsInChildren<Text>().Select(text => BoundsIn(parent, text)))
                        .ToList();
                    Vector2 spot = BiggestGap(taken, area, BoundsIn(parent, entry));
                    entry.transform.localPosition = new Vector3(spot.x, spot.y, template.transform.localPosition.z);
                    entries.Add(entry);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Could not add \"{definition.Id}\" to the inventory: {e}");
                }
            }
        }

        private static IEnumerable<PickableBlock> AllEntries(InventoryPage page)
        {
            InventoryBook book = page.GetComponentInParent<InventoryBook>();
            return (book != null ? book.GetComponentsInChildren<InventoryPage>(true) : new[] { page })
                .Where(other => other.pageType != InventoryPage.PageTypes.TabletInterface)
                .SelectMany(other => other.GetComponentsInChildren<PickableBlock>(true))
                .Where(entry => entry.placeablePrefab != null && entry.gameObject.activeSelf && ModProp.Of(entry.placeablePrefab) == null);
        }

        private static bool InInventory(InventoryPage page, string name) => AllEntries(page).Any(entry => entry.placeablePrefab.Name == name);

        private static PickableBlock FirstOfCategory(InventoryPage page, Placeable.PieceCategory category)
        {
            return AllEntries(page).FirstOrDefault(entry => entry.placeablePrefab.Category == category) ?? AllEntries(page).FirstOrDefault();
        }

        /// <summary>The position inside <paramref name="area"/> at which <paramref name="item"/> keeps most distance from everything.</summary>
        private static Vector2 BiggestGap(List<Rect> taken, Rect area, Rect item)
        {
            const float step = 0.25f;
            Vector2 best = area.center;
            float bestDistance = float.NegativeInfinity;
            for (float x = area.xMin - item.xMin; x + item.xMax <= area.xMax; x += step)
            {
                for (float y = area.yMin - item.yMin; y + item.yMax <= area.yMax; y += step)
                {
                    float distance = taken.Min(rect => Distance(rect, Rect.MinMaxRect(x + item.xMin, y + item.yMin, x + item.xMax, y + item.yMax)));
                    if (distance > bestDistance)
                    {
                        bestDistance = distance;
                        best = new Vector2(x, y);
                    }
                }
            }
            return best;
        }

        /// <summary>Distance between two rectangles, negative if they overlap.</summary>
        private static float Distance(Rect a, Rect b)
        {
            float x = Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax);
            float y = Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax);
            return x > 0f && y > 0f ? Mathf.Sqrt(x * x + y * y) : Mathf.Max(x, y);
        }

        // Collider2D.bounds is empty until physics has seen the collider, so this works from the shapes themselves.
        private static Rect BoundsIn(Transform space, PickableBlock entry)
        {
            var points = new List<Vector2>();
            foreach (Collider2D collider in entry.PickColliders)
            {
                if (collider == null)
                    continue;
                IEnumerable<Vector2> shape;
                switch (collider)
                {
                    case BoxCollider2D box:
                        shape = Corners(box.size / 2f);
                        break;
                    case CircleCollider2D circle:
                        shape = Corners(Vector2.one * circle.radius);
                        break;
                    case CapsuleCollider2D capsule:
                        shape = Corners(capsule.size / 2f);
                        break;
                    case PolygonCollider2D polygon:
                        shape = polygon.points;
                        break;
                    default:
                        shape = Corners(Vector2.one * 0.5f);
                        break;
                }
                points.AddRange(shape.Select(point => (Vector2)space.InverseTransformPoint(collider.transform.TransformPoint(point + collider.offset))));
            }
            if (points.Count == 0)
                points.AddRange(Corners(Vector2.one * 0.5f).Select(point => (Vector2)space.InverseTransformPoint(entry.transform.TransformPoint(point))));
            return Around(points);
        }

        private static Rect BoundsIn(Transform space, Text text)
        {
            var corners = new Vector3[4];
            text.rectTransform.GetWorldCorners(corners);
            return Around(corners.Select(corner => (Vector2)space.InverseTransformPoint(corner)).ToList());
        }

        private static Rect Around(List<Vector2> points)
        {
            return Rect.MinMaxRect(points.Min(p => p.x), points.Min(p => p.y), points.Max(p => p.x), points.Max(p => p.y));
        }

        private static Rect Around(List<Rect> rects)
        {
            return Rect.MinMaxRect(rects.Min(r => r.xMin), rects.Min(r => r.yMin), rects.Max(r => r.xMax), rects.Max(r => r.yMax));
        }

        private static Vector2[] Corners(Vector2 half)
        {
            return new[] { new Vector2(-half.x, -half.y), new Vector2(half.x, -half.y), new Vector2(half.x, half.y), new Vector2(-half.x, half.y) };
        }
    }

    /// <summary>Block list on the treehouse tablet, where the host sets how often each prop appears.</summary>
    [HarmonyPatch(typeof(TabletBlockList), nameof(TabletBlockList.Initialize))]
    internal static class TabletPatch
    {
        private static void Prefix(TabletBlockList __instance)
        {
            Tablet tablet = __instance.GetComponentInParent<Tablet>();
            var tiles = new List<TabletBlock>(__instance.tabletBlocks);
            foreach (PropDefinition definition in PropLibrary.Props)
            {
                if (definition.Prefab == null || tiles.Any(tile => tile.pickableBlockPrefab == definition.Prefab.PickableBlock))
                    continue;

                TabletBlock source = tiles.Find(tile => tile.pickableBlockPrefab.placeablePrefab.Name == definition.Template) ?? tiles[0];
                TabletBlock added = Object.Instantiate(source, source.transform.parent);
                added.name = definition.Id;
                added.InitializeSprites(definition.Prefab.PickableBlock, tablet.PickableBlockSpriteMaterial);
                // It removes the clickable areas, and with them any artwork that sits on one.
                added.ArtSprites = added.ArtSprites.Where(art => art != null).ToArray();

                var position = (RectTransform)added.transform;
                int column = tiles.Count / __instance.gridHeight;
                int row = tiles.Count % __instance.gridHeight;
                position.anchoredPosition = new Vector2(
                    __instance.gridSpacing + column * (__instance.gridSquareW + __instance.gridSpacing),
                    -__instance.gridSpacing - row * (__instance.gridSquareH + __instance.gridSpacing));
                tiles.Add(added);
            }
            if (tiles.Count == __instance.tabletBlocks.Length)
                return;
            __instance.tabletBlocks = tiles.ToArray();
            __instance.GenerateColumnInfo();
        }
    }

    /// <summary>Twitch voting only offers props that have a translated name, so mod props use their own in every language.</summary>
    [HarmonyPatch(typeof(TwitchTermMapper), nameof(TwitchTermMapper.RebuildAllTerms))]
    internal static class TwitchPatch
    {
        private static void Postfix()
        {
            foreach (List<string> names in TwitchTermMapper.AllLanguageShortNames.Values)
            {
                foreach (PropDefinition definition in PropLibrary.Props)
                {
                    if (definition.Index >= 0 && definition.Index < names.Count)
                        names[definition.Index] = definition.TwitchName;
                }
            }
        }
    }
}
