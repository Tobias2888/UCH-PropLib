using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using HarmonyLib;

namespace UCHPropLib
{
    /// <summary>
    /// The game stores props as list numbers, and a mod prop's number changes when prop mods are added or removed. Saved
    /// files therefore refer to mod props by their Id, in a way that the game ignores if the prop or this library is missing.
    /// </summary>
    internal static class PropXml
    {
        internal const string IdAttribute = "modProp";

        /// <summary>The game's own "no such prop".</summary>
        internal const string None = "-1";

        /// <summary>The Id of the mod prop with this number, or null.</summary>
        internal static string IdOf(XmlElement element, string numberAttribute)
        {
            return int.TryParse(element.GetAttribute(numberAttribute), out int number) && number >= RegistryPatch.VanillaCount
                ? ModProp.Of(PlaceableMetadataList.Instance.GetPlaceableByIndex(number))?.Id
                : null;
        }

        internal static List<XmlElement> Elements(XmlDocument document, string name)
        {
            return document.GetElementsByTagName(name).Cast<XmlElement>().ToList();
        }
    }

    /// <summary>
    /// Levels. Mod props are stored as "modBlock" instead of "block": the plain game skips elements it doesn't know, and
    /// copes with other props that were attached to them.
    /// </summary>
    internal static class LevelXml
    {
        private const string Block = "block", ModBlock = "modBlock";
        private const string ShiftAttribute = "modNumberShift";
        private const string Number = "blockID", DataAttribute = "modData", DestinationAttribute = "teleporterDestinationID";

        internal static void Write(XmlDocument document)
        {
            foreach (XmlElement element in PropXml.Elements(document, Block))
            {
                string id = PropXml.IdOf(element, Number);
                int shift = 0;
                if (id == null)
                {
                    // Not a number the game knows: another mod may have changed that of a mod prop.
                    if (!int.TryParse(element.GetAttribute(Number), out int number) || number < RegistryPatch.VanillaCount
                        || PlaceableMetadataList.Instance.GetPlaceableByIndex(number) != null)
                        continue;
                    PropDefinition definition = ModProp.Of(Find(element))?.Definition;
                    if (definition == null)
                        continue;
                    id = definition.Id;
                    shift = number - definition.Index;
                }

                XmlElement written = Rename(element, ModBlock);
                written.SetAttribute(PropXml.IdAttribute, id);
                written.SetAttribute(Number, PropXml.None);
                if (shift != 0)
                    written.SetAttribute(ShiftAttribute, shift.ToString());

                Placeable placeable = Find(written);
                if (placeable is Teleporter teleporter && teleporter.Destination != null)
                    WriteDestination(document, written, teleporter.Destination.ID);
                if (placeable is IPropData prop)
                {
                    string data = null;
                    Try(id, "save its data", () => data = prop.SaveData());
                    if (!string.IsNullOrEmpty(data))
                        written.SetAttribute(DataAttribute, data);
                }
            }
        }

        /// <summary>A copy of the document in which mod props have the numbers they have in this game.</summary>
        internal static XmlDocument Resolve(XmlDocument document)
        {
            if (document?.DocumentElement == null)
                return document;
            var resolved = (XmlDocument)document.CloneNode(true);
            var missing = new SortedSet<string>();
            // Version 1.0 of this library stored mod props as normal blocks with the additional Id.
            foreach (XmlElement element in PropXml.Elements(resolved, ModBlock).Concat(PropXml.Elements(resolved, Block)))
            {
                string id = element.GetAttribute(PropXml.IdAttribute);
                if (id == "")
                {
                    // Without an Id it is not a prop of this library, but one of another mod that had this number.
                    if (PropXml.IdOf(element, Number) == null)
                        continue;
                    missing.Add("number " + element.GetAttribute(Number));
                    element.ParentNode.RemoveChild(element);
                    continue;
                }
                PropDefinition definition = PropLibrary.Find(id);
                int.TryParse(element.GetAttribute(ShiftAttribute), out int shift);
                // A changed number only means something as long as the mod that changed it is there.
                if (definition == null || definition.Index < 0
                    || shift != 0 && PlaceableMetadataList.Instance.GetPrefabForPlaceableIndex(definition.Index + shift) == null)
                {
                    missing.Add(id);
                    element.ParentNode.RemoveChild(element);
                    continue;
                }
                (element.Name == Block ? element : Rename(element, Block)).SetAttribute(Number, (definition.Index + shift).ToString());
            }
            if (missing.Count > 0)
                Plugin.Log.LogWarning($"This level uses props that are not available: {string.Join(", ", missing)}");
            return resolved;
        }

        /// <summary>The game only reads destinations of its own teleporter, so those of mod teleporters are added.</summary>
        internal static void RestoreDestinations(XmlDocument document, Dictionary<int, QuickSaver.SaveablePiece> pieces)
        {
            foreach (XmlElement element in PropXml.Elements(document, Block))
            {
                if (element.HasAttribute(PropXml.IdAttribute) && int.TryParse(element.GetAttribute(DestinationAttribute), out int destination)
                    && int.TryParse(element.GetAttribute("sceneID"), out int scene) && pieces.TryGetValue(scene, out QuickSaver.SaveablePiece piece))
                    piece.teleporterDestinationID = destination;
            }
        }

        internal static void RestoreData(XmlDocument document, Dictionary<int, QuickSaver.SaveablePiece> pieces)
        {
            foreach (XmlElement element in PropXml.Elements(document, Block))
            {
                if (element.HasAttribute(DataAttribute) && int.TryParse(element.GetAttribute("sceneID"), out int scene)
                    && pieces.TryGetValue(scene, out QuickSaver.SaveablePiece piece) && piece.placeable is IPropData prop)
                    Try(element.GetAttribute(PropXml.IdAttribute), "load its data", () => prop.LoadData(element.GetAttribute(DataAttribute)));
            }
        }

        private static void WriteDestination(XmlDocument document, XmlElement teleporter, int destination)
        {
            XmlElement target = document.DocumentElement.ChildNodes.OfType<XmlElement>()
                .FirstOrDefault(element => element.HasAttribute("sceneID") && element.GetAttribute("placeableID") == destination.ToString());
            if (target != null)
                teleporter.SetAttribute(DestinationAttribute, target.GetAttribute("sceneID"));
        }

        private static Placeable Find(XmlElement element)
        {
            return int.TryParse(element.GetAttribute("placeableID"), out int id)
                ? Placeable.AllPlaceables.FirstOrDefault(placeable => placeable != null && placeable.ID == id && !placeable.MarkedForDestruction)
                : null;
        }

        private static XmlElement Rename(XmlElement element, string name)
        {
            XmlElement renamed = element.OwnerDocument.CreateElement(name);
            foreach (XmlAttribute attribute in element.Attributes)
                renamed.SetAttribute(attribute.Name, attribute.Value);
            element.ParentNode.ReplaceChild(renamed, element);
            return renamed;
        }

        /// <summary>A mistake in one prop must not cost the player the whole level.</summary>
        private static void Try(string id, string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"\"{id}\" failed to {what}: {e}");
            }
        }
    }

    [HarmonyPatch(typeof(QuickSaver), nameof(QuickSaver.GetCurrentXmlSnapshot))]
    internal static class SaveLevelPatch
    {
        private static void Postfix(XmlDocument __result) => LevelXml.Write(__result);
    }

    [HarmonyPatch(typeof(QuickSaver), nameof(QuickSaver.LoadSnapshotFromXmlDocument))]
    internal static class LoadLevelPatch
    {
        /// <summary>The level that is being loaded right now, or null.</summary>
        internal static XmlDocument Current { get; private set; }

        private static void Prefix(ref XmlDocument doc) => Current = doc = LevelXml.Resolve(doc);

        private static void Finalizer() => Current = null;
    }

    [HarmonyPatch(typeof(QuickSaver), "RestoreSaveables")]
    internal static class RestoreLevelPatch
    {
        private static void Prefix(Dictionary<int, QuickSaver.SaveablePiece> saveables)
        {
            if (LoadLevelPatch.Current != null)
                LevelXml.RestoreDestinations(LoadLevelPatch.Current, saveables);
        }

        private static void Postfix(Dictionary<int, QuickSaver.SaveablePiece> saveables)
        {
            if (LoadLevelPatch.Current != null)
                LevelXml.RestoreData(LoadLevelPatch.Current, saveables);
        }
    }

    [HarmonyPatch(typeof(QuickSaver), nameof(QuickSaver.CalculateLevelFullnessFromXML), typeof(XmlDocument), typeof(PlaceableMetadataList))]
    internal static class LevelFullnessPatch
    {
        private static void Prefix(ref XmlDocument doc) => doc = LevelXml.Resolve(doc);
    }

    /// <summary>Rulesets. The plain game ignores the number -1 in them.</summary>
    [HarmonyPatch(typeof(GameRulePreset), nameof(GameRulePreset.GetRulesetXml))]
    internal static class SaveRulesetPatch
    {
        internal const string Number = "BlockID";

        private static void Postfix(XmlDocument __result)
        {
            foreach (XmlElement element in PropXml.Elements(__result, "block"))
            {
                string id = PropXml.IdOf(element, Number);
                if (id == null)
                    continue;
                element.SetAttribute(PropXml.IdAttribute, id);
                element.SetAttribute(Number, PropXml.None);
            }
        }
    }

    [HarmonyPatch(typeof(GameRulePreset), nameof(GameRulePreset.LoadRulesetFromXML))]
    internal static class LoadRulesetPatch
    {
        private static void Prefix(ref XmlDocument xml)
        {
            if (xml == null)
                return;
            xml = (XmlDocument)xml.CloneNode(true);
            foreach (XmlElement element in PropXml.Elements(xml, "block"))
            {
                if (!element.HasAttribute(PropXml.IdAttribute))
                {
                    // A block of another mod that had this number when the ruleset was saved.
                    if (PropXml.IdOf(element, SaveRulesetPatch.Number) != null)
                        element.SetAttribute(SaveRulesetPatch.Number, PropXml.None);
                    continue;
                }
                PropDefinition definition = PropLibrary.Find(element.GetAttribute(PropXml.IdAttribute));
                element.SetAttribute(SaveRulesetPatch.Number, definition != null ? definition.Index.ToString() : PropXml.None);
            }
        }
    }
}
