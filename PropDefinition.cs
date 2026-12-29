using System;
using UnityEngine;

namespace UCHPropLib
{
    /// <summary>Describes one new prop. Pass it to <see cref="PropLibrary.Register"/> from your plugin's Awake.</summary>
    public sealed class PropDefinition
    {
        /// <summary>Unique and permanent, e.g. "tobias.followmine". Saved levels and rulesets refer to the prop by it.</summary>
        public string Id;

        /// <summary>The game's internal name for the prop; must not clash with another one. Defaults to <see cref="Id"/>.</summary>
        public string Name;

        /// <summary>
        /// Name of the vanilla prop to copy (<c>Placeable.Name</c>, e.g. "Spikey Ball" or "Block"). It supplies the
        /// colliders, footprint, placement rules, menu entries and every setting you don't change.
        /// </summary>
        public string Template;

        /// <summary>The prop's logic: a non-abstract subclass of <see cref="PropBlock"/>.</summary>
        public Type Behaviour;

        /// <summary>Artwork in the level. Null keeps the template's.</summary>
        public Sprite Sprite;

        /// <summary>Artwork in the party box, inventory and tablet. Defaults to <see cref="Sprite"/>.</summary>
        public Sprite Icon;

        /// <summary>How often the party box offers the prop by default.</summary>
        public Placeable.Rarity Rarity = Placeable.Rarity.Normal;

        /// <summary>The name chat uses to vote for the prop. Defaults to the part of <see cref="Id"/> after the last dot.</summary>
        public string TwitchName;

        /// <summary>Optional last step: adjust the prefab. It is inactive, and Awake has not run on it.</summary>
        public Action<PropBlock> ConfigurePrefab;

        /// <summary>The prop's index in the game's prop list, or -1 until the game has loaded it.</summary>
        public int Index { get; internal set; } = -1;

        /// <summary>The finished prefab, or null until the game has loaded it.</summary>
        public PropBlock Prefab { get; internal set; }
    }
}
