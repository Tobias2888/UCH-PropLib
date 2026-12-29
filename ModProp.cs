using System.Collections.Generic;
using UnityEngine;

namespace UCHPropLib
{
    /// <summary>Marks every prop made by this library, whatever its logic is.</summary>
    public sealed class ModProp : MonoBehaviour
    {
        /// <summary>Id of the <see cref="PropDefinition"/> this prop was made from.</summary>
        public string Id;

        private readonly List<GameObject> spawned = new List<GameObject>();

        public PropDefinition Definition => PropLibrary.Find(Id);

        /// <summary>
        /// Whether another mod made this prop part of the background. The mod CustomBlocks does that by raising the
        /// prop's number. A <see cref="PropBlock"/> doesn't act then.
        /// </summary>
        public bool IsDecoration => NumberShift != 0;

        /// <summary>By how much another mod changed this prop's number.</summary>
        internal int NumberShift
        {
            get
            {
                PlaceableMetadata metadata = GetComponent<PlaceableMetadata>();
                PropDefinition definition = Definition;
                return metadata != null && definition != null ? metadata.blockSerializeIndex - definition.Index : 0;
            }
        }

        /// <summary>The marker of a placed prop or prefab, or null if it is a vanilla one.</summary>
        public static ModProp Of(Placeable placeable)
        {
            if (placeable == null)
                return null;
            // Parts of a prop that has several belong to the prop as a whole.
            if (placeable is MultipiecePart part && part.MainBlock != null)
                placeable = part.MainBlock;
            return placeable.GetComponent<ModProp>();
        }

        internal void Track(GameObject thing) => spawned.Add(thing);

        internal void ClearSpawned()
        {
            foreach (GameObject thing in spawned)
            {
                if (thing != null)
                    Destroy(thing);
            }
            spawned.Clear();
        }

        private void OnDestroy() => ClearSpawned();
    }
}
