using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace UCHPropLib
{
    /// <summary>Builds a prop's two prefabs (the block itself and its menu entry) from those of a vanilla prop.</summary>
    internal static class PropFactory
    {
        private static Transform container;

        internal static void Build(PropDefinition definition, int index, Placeable template)
        {
            // Children of an inactive object don't wake up, so the copies stay as untouched as real prefabs.
            if (container == null)
            {
                var holder = new GameObject("UCHPropLib prefabs");
                holder.SetActive(false);
                Object.DontDestroyOnLoad(holder);
                container = holder.transform;
            }

            GameObject block = Object.Instantiate(template.gameObject, container);
            PickableBlock pickable = null;
            try
            {
                block.name = definition.Id;
                PropBlock prop = ReplacePlaceable(block, definition.Behaviour);
                prop.PropId = definition.Id;
                prop.Name = definition.Name;
                prop.TwitchShortName = definition.TwitchName;
                prop.BaseRarity = definition.Rarity;
                prop.FilterOverride = new Placeable[0];
                prop.ID = 0;
                foreach (PlaceableMetadata metadata in block.GetComponents<PlaceableMetadata>())
                    metadata.blockSerializeIndex = index;
                if (definition.Sprite != null)
                    prop.ArtSprites = UseSprite(prop.ArtSprites, definition.Sprite);

                pickable = Object.Instantiate(template.PickableBlock, container);
                pickable.name = definition.Id + "_Pick";
                pickable.placeablePrefab = prop;
                pickable.blockSerializeIndex = index;
                Sprite icon = definition.Icon != null ? definition.Icon : definition.Sprite;
                if (icon != null)
                    pickable.ArtSprites = UseSprite(pickable.ArtSprites, icon);
                SetAssetId(pickable.GetComponent<NetworkIdentity>(), definition.Id);
                prop.PickableBlock = pickable;

                definition.ConfigurePrefab?.Invoke(prop);
                definition.Index = index;
                definition.Prefab = prop;
            }
            catch
            {
                Object.DestroyImmediate(block);
                if (pickable != null)
                    Object.DestroyImmediate(pickable.gameObject);
                throw;
            }
        }

        /// <summary>Swaps the template's Placeable for the mod's class, keeping its settings and everything that points to it.</summary>
        private static PropBlock ReplacePlaceable(GameObject block, Type behaviour)
        {
            Placeable old = block.GetComponent<Placeable>();
            var replacement = (PropBlock)block.AddComponent(behaviour);
            foreach (FieldInfo field in SerializedFields(old.GetType()))
            {
                if (field.DeclaringType.IsInstanceOfType(replacement))
                    field.SetValue(replacement, field.GetValue(old));
            }

            foreach (MonoBehaviour component in block.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || component == old)
                    continue;
                foreach (FieldInfo field in SerializedFields(component.GetType()))
                {
                    object value = field.GetValue(component);
                    if (ReferenceEquals(value, old))
                    {
                        if (field.FieldType.IsInstanceOfType(replacement))
                            field.SetValue(component, replacement);
                    }
                    else if (value is IList list && value is IEnumerable<Placeable>)
                    {
                        int position = list.IndexOf(old);
                        if (position >= 0)
                            list[position] = replacement;
                    }
                }
            }
            Object.DestroyImmediate(old);
            return replacement;
        }

        private static IEnumerable<FieldInfo> SerializedFields(Type type)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (; type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(flags))
                {
                    if (!field.IsNotSerialized && !field.IsInitOnly && (field.IsPublic || field.IsDefined(typeof(SerializeField), false)))
                        yield return field;
                }
            }
        }

        /// <summary>Puts the sprite, centred, on the first renderer and removes the template's other artwork.</summary>
        private static SpriteRenderer[] UseSprite(SpriteRenderer[] renderers, Sprite sprite)
        {
            SpriteRenderer main = renderers.First(renderer => renderer != null);
            foreach (SpriteRenderer other in renderers)
            {
                if (other != null && other != main)
                    Object.DestroyImmediate(other);
            }
            main.sprite = sprite;
            main.drawMode = SpriteDrawMode.Simple;
            main.flipX = main.flipY = false;
            main.color = Color.white;
            main.transform.localPosition = Vector3.zero;
            main.transform.localRotation = Quaternion.identity;
            main.transform.localScale = Vector3.one;
            return new[] { main };
        }

        /// <summary>The network spawns menu entries by asset id, so a copy needs one of its own that is equal for all players.</summary>
        private static void SetAssetId(NetworkIdentity identity, string id)
        {
            NetworkHash128 hash = NetworkHash128.Parse(BitConverter.ToString(PropLibrary.Hash("UCHPropLib:" + id)).Replace("-", "").ToLowerInvariant());
            AccessTools.Field(typeof(NetworkIdentity), "m_AssetId").SetValue(identity, hash);
        }
    }
}
