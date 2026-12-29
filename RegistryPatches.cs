using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace UCHPropLib
{
    /// <summary>Appends the props to the game's prop list before anything reads it. Party box and network follow from that list.</summary>
    [HarmonyPatch(typeof(PlaceableMetadataList), "Awake")]
    internal static class RegistryPatch
    {
        /// <summary>Number of props the game has without mods. Mod props have this index or a higher one.</summary>
        internal static int VanillaCount { get; private set; } = int.MaxValue;

        private static void Prefix(PlaceableMetadataList __instance)
        {
            if (PropLibrary.IsBuilt || PlaceableMetadataList.Instance != null)
                return;

            var blocks = new List<GameObject>(__instance.allBlockPrefabs);
            VanillaCount = blocks.Count;
            Dictionary<string, Placeable> byName = blocks.Concat(__instance.extraBlocks)
                .Select(block => block.GetComponent<Placeable>())
                .ToDictionary(placeable => placeable.Name);

            foreach (PropDefinition definition in PropLibrary.Props.ToArray())
            {
                try
                {
                    definition.Name = definition.Name ?? definition.Id;
                    definition.TwitchName = definition.TwitchName ?? definition.Id.Substring(definition.Id.LastIndexOf('.') + 1);
                    if (byName.ContainsKey(definition.Name))
                        throw new ArgumentException($"the name \"{definition.Name}\" is already taken");
                    if (!byName.TryGetValue(definition.Template, out Placeable template))
                        throw new ArgumentException($"there is no prop \"{definition.Template}\" to use as a template");

                    PropFactory.Build(definition, blocks.Count, template);
                    blocks.Add(definition.Prefab.gameObject);
                    byName.Add(definition.Name, definition.Prefab);
                    Plugin.Log.LogInfo($"Added prop \"{definition.Id}\" as number {definition.Index}.");
                }
                catch (Exception e)
                {
                    PropLibrary.Remove(definition);
                    Plugin.Log.LogError($"Could not add prop \"{definition.Id}\": {e}");
                }
            }
            __instance.allBlockPrefabs = blocks.ToArray();
            PropLibrary.IsBuilt = true;
        }
    }

    /// <summary>
    /// The game controllers don't use the live list but the prefab it was made from, which has to know the props too.
    /// It is brought up to date the first time anything looks at it.
    /// </summary>
    [HarmonyPatch]
    internal static class ListCopyPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.PropertyGetter(typeof(PlaceableMetadataList), nameof(PlaceableMetadataList.CachedBlockMap));
            yield return AccessTools.PropertyGetter(typeof(PlaceableMetadataList), nameof(PlaceableMetadataList.NameToIndexMap));
            yield return AccessTools.Method(typeof(PlaceableMetadataList), nameof(PlaceableMetadataList.AllBlockListLength));
        }

        internal static void Prefix(PlaceableMetadataList __instance)
        {
            PlaceableMetadataList live = PlaceableMetadataList.Instance;
            if (live != null && __instance != live && __instance.allBlockPrefabs.Length == RegistryPatch.VanillaCount)
                __instance.allBlockPrefabs = live.allBlockPrefabs;
        }
    }

    /// <summary>The party box reads the list directly.</summary>
    [HarmonyPatch(typeof(PartyBox), "Awake")]
    internal static class PartyBoxPatch
    {
        private static void Prefix()
        {
            PlaceableMetadataList list = LobbyManager.instance?.CurrentGameController?.MetaList;
            if (list != null)
                ListCopyPatch.Prefix(list);
        }
    }

    /// <summary>What a prop spawned during a run doesn't outlive it.</summary>
    [HarmonyPatch]
    internal static class RunEndPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Placeable), nameof(Placeable.ToPlayMode));
            yield return AccessTools.Method(typeof(Placeable), "ToPlaceMode");
            yield return AccessTools.Method(typeof(Placeable), "ToSuddenDeath");
        }

        private static void Postfix(Placeable __instance)
        {
            if (!(__instance is MultipiecePart))
                ModProp.Of(__instance)?.ClearSpawned();
        }
    }

    /// <summary>
    /// The built-in rulesets list a frequency for every prop. A ruleset that turns a prop's template off also turns off
    /// the prop, so that a "no traps" ruleset keeps its meaning.
    /// </summary>
    [HarmonyPatch(typeof(GameSettings), "buildItemFilter")]
    internal static class RulesetPatch
    {
        private static void Prefix()
        {
            GameSettings settings = GameSettings.GetInstance();
            foreach (GameRulePreset ruleset in settings.RulePresets.Append(settings.DefaultRuleset).Distinct())
            {
                if (ruleset == null || ruleset.Blocks == null || ruleset.Blocks.Length >= PlaceableMetadataList.Instance.allBlockPrefabs.Length)
                    continue;

                var blocks = new List<GameRulePreset.BlockData>(ruleset.Blocks);
                while (blocks.Count < PlaceableMetadataList.Instance.allBlockPrefabs.Length)
                {
                    Placeable placeable = PlaceableMetadataList.Instance.allBlockPrefabs[blocks.Count].GetComponent<Placeable>();
                    var data = new GameRulePreset.BlockData(placeable);
                    ModProp prop = ModProp.Of(placeable);
                    if (prop != null && ruleset.Blocks.Any(block => block.BlockPlaceable != null
                            && block.BlockPlaceable.Name == prop.Definition.Template && !block.Enabled))
                        data.Frequency = 0;
                    blocks.Add(data);
                }
                ruleset.Blocks = blocks.ToArray();
            }
        }
    }

    /// <summary>
    /// Players with different props can't play together: they would see different blocks. Lobbies are only listed and
    /// joinable for players with the same matchmaking key, so the props become part of it.
    /// </summary>
    [HarmonyPatch(typeof(GameSettings), nameof(GameSettings.MatchmakingNumber), MethodType.Getter)]
    internal static class MatchmakingPatch
    {
        private static void Postfix(ref string __result)
        {
            if (PropLibrary.Props.Count > 0)
                __result += "_props-" + PropLibrary.Fingerprint;
        }
    }
}
