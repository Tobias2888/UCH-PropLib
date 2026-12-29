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
                Placeable prop = SetBehaviour(block, definition.Behaviour);
                bool ownLogic = prop is PropBlock;
                block.AddComponent<ModProp>().Id = definition.Id;
                prop.Name = definition.Name;
                prop.TwitchShortName = definition.TwitchName;
                if (definition.Rarity != PropDefinition.TemplateRarity)
                    prop.BaseRarity = definition.Rarity;
                prop.FilterOverride = new Placeable[0];
                prop.ID = 0;
                // Some templates are normally part of a level, which stores them differently. Bombs are gone once placed.
                prop.IsSaveable |= !(prop is Bomb);
                foreach (PlaceableMetadata metadata in block.GetComponentsInChildren<PlaceableMetadata>(true))
                {
                    metadata.blockSerializeIndex = index;
                    metadata.isLevelGeometry = false;
                }
                if (definition.Sprite != null)
                    prop.ArtSprites = ownLogic ? UseOnlySprite(prop.transform, prop.ArtSprites, definition.Sprite) : UseSprite(prop, definition.Sprite);

                pickable = Object.Instantiate(template.PickableBlock, container);
                pickable.name = definition.Id + "_Pick";
                pickable.placeablePrefab = prop;
                pickable.blockSerializeIndex = index;
                Sprite icon = definition.Icon != null ? definition.Icon : definition.Sprite;
                if (icon != null)
                {
                    pickable.ArtSprites = UseOnlySprite(pickable.ArtHolderTransform, pickable.ArtSprites, icon);
                    // The template's animations would put its own artwork back.
                    if (pickable.animator != null)
                        pickable.animator.runtimeAnimatorController = null;
                }
                SetAssetId(pickable.GetComponent<NetworkIdentity>(), definition.Id);
                prop.PickableBlock = pickable;

                definition.Configure?.Invoke(prop);
                if (ownLogic)
                    definition.ConfigurePrefab?.Invoke((PropBlock)prop);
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

        /// <summary>
        /// Gives the block the mod's class in place of the template's, keeping its settings and everything that points to
        /// it. Without a class of the mod's own the template's stays as it is.
        /// </summary>
        private static Placeable SetBehaviour(GameObject block, Type behaviour)
        {
            Placeable old = block.GetComponent<Placeable>();
            if (behaviour == null)
                return old;
            bool ownLogic = typeof(PropBlock).IsAssignableFrom(behaviour);
            if (!ownLogic && !old.GetType().IsAssignableFrom(behaviour))
                throw new ArgumentException($"its Behaviour {behaviour.Name} has to be a subclass of {nameof(PropBlock)} or of the template's class {old.GetType().Name}");
            if (ownLogic && old is MultipieceBlock)
                throw new ArgumentException($"\"{old.Name}\" consists of several parts that only work together with its own logic. Use another template, or derive the Behaviour from {old.GetType().Name}");

            var replacement = (Placeable)block.AddComponent(behaviour);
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
            if (ownLogic)
                RemoveHelpers(block, old, replacement);
            Object.DestroyImmediate(old);

            // Templates without logic of their own don't call Act.
            if (replacement is PropBlock prop && prop.ActUpdateMode == ActiveBlock.ActMode.NEVER)
                prop.ActUpdateMode = ActiveBlock.ActMode.FIXED;
            return replacement;
        }

        /// <summary>
        /// Removes the scripts that only serve the template's own logic, such as triggers and receivers of animation
        /// events. They would fail without it.
        /// </summary>
        private static void RemoveHelpers(GameObject block, Placeable old, Placeable replacement)
        {
            foreach (MonoBehaviour helper in block.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (helper == null || helper is Placeable || !Fields(helper.GetType()).Any(field => typeof(Placeable).IsAssignableFrom(field.FieldType)
                        && field.FieldType.IsInstanceOfType(old) && !field.FieldType.IsInstanceOfType(replacement)))
                    continue;
                foreach (Animator animator in helper.GetComponents<Animator>())
                    animator.enabled = false;
                Object.DestroyImmediate(helper);
            }
        }

        private static IEnumerable<FieldInfo> SerializedFields(Type type)
        {
            return Fields(type).Where(field => !field.IsNotSerialized && !field.IsInitOnly && (field.IsPublic || field.IsDefined(typeof(SerializeField), false)));
        }

        private static IEnumerable<FieldInfo> Fields(Type type)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (; type != null && type != typeof(MonoBehaviour); type = type.BaseType)
            {
                foreach (FieldInfo field in type.GetFields(flags))
                    yield return field;
            }
        }

        /// <summary>
        /// Puts the sprite on the first art renderer and blanks the others. They all stay, because the template's logic
        /// and animations use them.
        /// </summary>
        private static SpriteRenderer[] UseSprite(Placeable prop, Sprite sprite)
        {
            SpriteRenderer[] renderers = prop.ArtSprites.Where(renderer => renderer != null).ToArray();
            if (prop is MultipieceBlock block && block.UseSpriteParts)
                throw new ArgumentException($"\"{prop.Name}\" is drawn in parts. Set their sprites in {nameof(PropDefinition.Configure)} (Left, Center, Right, Single) instead of using {nameof(PropDefinition.Sprite)}");
            if (renderers.Length == 0)
                return UseOnlySprite(prop.transform, renderers, sprite);
            foreach (SpriteRenderer renderer in renderers)
                renderer.sprite = renderer == renderers[0] ? sprite : null;
            return prop.ArtSprites;
        }

        /// <summary>Puts the sprite, centred, on the first renderer and removes the template's other artwork.</summary>
        private static SpriteRenderer[] UseOnlySprite(Transform parent, SpriteRenderer[] renderers, Sprite sprite)
        {
            SpriteRenderer main = renderers.FirstOrDefault(renderer => renderer != null);
            if (main == null)
            {
                main = new GameObject("Art").AddComponent<SpriteRenderer>();
                main.transform.SetParent(parent, false);
            }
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
