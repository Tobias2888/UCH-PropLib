using System;
using System.Reflection;
using UnityEngine;

namespace UCHPropLib
{
    /// <summary>Describes one new prop. Pass it to <see cref="PropLibrary.Register"/> from your plugin's Awake.</summary>
    public sealed class PropDefinition
    {
        internal const Placeable.Rarity TemplateRarity = (Placeable.Rarity)(-1);

        /// <summary>Unique and permanent, e.g. "tobias.followmine". Saved levels and rulesets refer to the prop by it.</summary>
        public string Id;

        /// <summary>The game's internal name for the prop; must not clash with another one. Defaults to <see cref="Id"/>.</summary>
        public string Name;

        /// <summary>
        /// Name of the vanilla prop to copy (<c>Placeable.Name</c>, e.g. "Spikey Ball" or "Linear Saw"). The new prop starts
        /// as an exact copy of it; everything below is a change to that copy.
        /// </summary>
        public string Template;

        /// <summary>
        /// The prop's logic.
        /// <list type="bullet">
        /// <item>Null: the template's own, unchanged.</item>
        /// <item>A subclass of the template's class, e.g. <c>class FastSaw : LinearSaw</c>: the template's, with your overrides.</item>
        /// <item>A subclass of <see cref="PropBlock"/>: only yours. The template just supplies looks, colliders and placement rules.</item>
        /// </list>
        /// </summary>
        public Type Behaviour;

        /// <summary>
        /// Artwork in the level. Null keeps the template's. On a prop that keeps the template's logic it replaces the first
        /// art sprite and hides the others; animations of the template still run.
        /// </summary>
        public Sprite Sprite;

        /// <summary>Artwork in the party box, inventory and tablet. Defaults to <see cref="Sprite"/>.</summary>
        public Sprite Icon;

        /// <summary>How often the party box offers the prop by default. Defaults to the template's rarity.</summary>
        public Placeable.Rarity Rarity = TemplateRarity;

        /// <summary>The name chat uses to vote for the prop. Defaults to the part of <see cref="Id"/> after the last dot.</summary>
        public string TwitchName;

        /// <summary>
        /// Settings of your mod that all players must have in common, e.g. a speed from your config file. Players only meet
        /// in a lobby if this text is the same for both.
        /// </summary>
        public string LobbyKey;

        /// <summary>
        /// Optional last step: adjust the finished prefab, e.g. its public fields, its size or its children. The prefab is
        /// inactive, and Awake has not run on it.
        /// </summary>
        public Action<Placeable> Configure;

        /// <summary>The same as <see cref="Configure"/>, for props whose <see cref="Behaviour"/> is a <see cref="PropBlock"/>.</summary>
        public Action<PropBlock> ConfigurePrefab;

        /// <summary>The prop's index in the game's prop list, or -1 until the game has loaded it.</summary>
        public int Index { get; internal set; } = -1;

        /// <summary>The finished prefab, or null until the game has loaded it.</summary>
        public Placeable Prefab { get; internal set; }

        /// <summary>The mod that registered the prop.</summary>
        internal Assembly Owner;
    }
}
