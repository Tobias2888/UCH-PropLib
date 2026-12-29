using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

namespace UCHPropLib
{
    /// <summary>Where trap and block mods register their props.</summary>
    public static class PropLibrary
    {
        private static readonly SortedDictionary<string, PropDefinition> registered =
            new SortedDictionary<string, PropDefinition>(StringComparer.Ordinal);

        private static string fingerprint;

        /// <summary>All props, in the order they have in the game. That order doesn't depend on plugin load order.</summary>
        public static IReadOnlyCollection<PropDefinition> Props => registered.Values;

        /// <summary>True once the game has loaded its props. Nothing can be registered after that.</summary>
        public static bool IsBuilt { get; internal set; }

        /// <summary>Adds a prop to the game. Call it from your plugin's Awake.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static void Register(PropDefinition definition)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            if (string.IsNullOrWhiteSpace(definition.Id))
                throw new ArgumentException("A prop needs an Id.");
            if (string.IsNullOrWhiteSpace(definition.Template))
                throw new ArgumentException($"Prop \"{definition.Id}\" needs a Template.");
            if (definition.Behaviour != null && (definition.Behaviour.IsAbstract || !typeof(Placeable).IsAssignableFrom(definition.Behaviour)))
                throw new ArgumentException($"The Behaviour of prop \"{definition.Id}\" must be a non-abstract subclass of {nameof(PropBlock)} or of its template's class.");
            if (definition.ConfigurePrefab != null && (definition.Behaviour == null || !typeof(PropBlock).IsAssignableFrom(definition.Behaviour)))
                throw new ArgumentException($"Prop \"{definition.Id}\" is not a {nameof(PropBlock)}: use {nameof(PropDefinition.Configure)} instead of {nameof(PropDefinition.ConfigurePrefab)}.");
            if (IsBuilt)
                throw new InvalidOperationException($"Prop \"{definition.Id}\" was registered too late. Register props in your plugin's Awake.");
            if (registered.ContainsKey(definition.Id))
                throw new ArgumentException($"A prop with the Id \"{definition.Id}\" is already registered.");

            definition.Owner = Assembly.GetCallingAssembly();
            registered.Add(definition.Id, definition);
        }

        /// <summary>The prop with this Id, or null.</summary>
        public static PropDefinition Find(string id)
        {
            return id != null && registered.TryGetValue(id, out PropDefinition definition) ? definition : null;
        }

        /// <summary>Drops a prop that could not be built, so that it never counts as part of the game.</summary>
        internal static void Remove(PropDefinition definition)
        {
            registered.Remove(definition.Id);
        }

        /// <summary>Identical for two players exactly when they have the same props, mod versions and shared settings.</summary>
        internal static string Fingerprint
        {
            get
            {
                if (fingerprint == null || !IsBuilt)
                {
                    string all = Plugin.Version + "|" + string.Join("|", registered.Values.Select(prop =>
                        prop.Id + "@" + prop.Owner.GetName().Version + ":" + prop.LobbyKey));
                    fingerprint = BitConverter.ToString(Hash(all), 0, 4).Replace("-", "").ToLowerInvariant();
                }
                return fingerprint;
            }
        }

        internal static byte[] Hash(string text)
        {
            using (MD5 md5 = MD5.Create())
                return md5.ComputeHash(Encoding.UTF8.GetBytes(text));
        }
    }
}
