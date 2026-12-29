using System.Linq;
using System.Xml;
using HarmonyLib;

namespace UCHPropLib
{
    /// <summary>
    /// The game stores props as list numbers, and a mod prop's number changes when prop mods are added or removed.
    /// Levels and rulesets therefore store the prop's Id, with <see cref="None"/> as the number. The game skips that
    /// number, so the files also work without this library.
    /// </summary>
    internal static class PropXml
    {
        private const string IdAttribute = "modProp";

        /// <summary>The game's own "no such prop".</summary>
        private const int None = -1;

        internal static void WriteIds(XmlDocument document, string numberAttribute)
        {
            foreach (XmlElement block in document.GetElementsByTagName("block").Cast<XmlElement>().ToList())
            {
                if (int.TryParse(block.GetAttribute(numberAttribute), out int number) && number >= RegistryPatch.VanillaCount
                    && PlaceableMetadataList.Instance.GetPlaceableByIndex(number) is PropBlock prop)
                {
                    block.SetAttribute(IdAttribute, prop.PropId);
                    block.SetAttribute(numberAttribute, None.ToString());
                }
            }
        }

        internal static void ResolveIds(XmlDocument document, string numberAttribute)
        {
            if (document == null)
                return;
            foreach (XmlElement block in document.GetElementsByTagName("block").Cast<XmlElement>().ToList())
            {
                bool hasId = block.HasAttribute(IdAttribute);
                if (!hasId && (!int.TryParse(block.GetAttribute(numberAttribute), out int number) || number < RegistryPatch.VanillaCount))
                    continue;

                PropDefinition definition = hasId ? PropLibrary.Find(block.GetAttribute(IdAttribute)) : null;
                block.SetAttribute(numberAttribute, (definition?.Index ?? None).ToString());
            }
        }
    }

    [HarmonyPatch(typeof(QuickSaver), nameof(QuickSaver.GetCurrentXmlSnapshot))]
    internal static class SaveLevelPatch
    {
        private static void Postfix(XmlDocument __result) => PropXml.WriteIds(__result, "blockID");
    }

    [HarmonyPatch(typeof(QuickSaver), nameof(QuickSaver.LoadSnapshotFromXmlDocument))]
    internal static class LoadLevelPatch
    {
        private static void Prefix(XmlDocument doc) => PropXml.ResolveIds(doc, "blockID");
    }

    [HarmonyPatch(typeof(QuickSaver), nameof(QuickSaver.CalculateLevelFullnessFromXML), typeof(XmlDocument), typeof(PlaceableMetadataList))]
    internal static class LevelFullnessPatch
    {
        private static void Prefix(XmlDocument doc) => PropXml.ResolveIds(doc, "blockID");
    }

    [HarmonyPatch(typeof(GameRulePreset), nameof(GameRulePreset.GetRulesetXml))]
    internal static class SaveRulesetPatch
    {
        private static void Postfix(XmlDocument __result) => PropXml.WriteIds(__result, "BlockID");
    }

    [HarmonyPatch(typeof(GameRulePreset), nameof(GameRulePreset.LoadRulesetFromXML))]
    internal static class LoadRulesetPatch
    {
        private static void Prefix(XmlDocument xml) => PropXml.ResolveIds(xml, "BlockID");
    }
}
