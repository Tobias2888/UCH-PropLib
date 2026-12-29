using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace UCHPropLib
{
    public static class SpriteLoader
    {
        /// <summary>The resolution of the game's own artwork: 64 pixels are one grid square.</summary>
        public const float GamePixelsPerUnit = 64f;

        /// <summary>Loads a PNG that is embedded in the calling mod, by the end of its resource name, e.g. "mine.png".</summary>
        public static Sprite FromResource(string fileName, float pixelsPerUnit = GamePixelsPerUnit)
        {
            Assembly assembly = Assembly.GetCallingAssembly();
            string resource = Array.Find(assembly.GetManifestResourceNames(), name => name == fileName || name.EndsWith("." + fileName, StringComparison.Ordinal))
                ?? throw new FileNotFoundException($"{assembly.GetName().Name} has no embedded resource \"{fileName}\".");
            using (Stream stream = assembly.GetManifestResourceStream(resource))
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                return FromPng(buffer.ToArray(), fileName, pixelsPerUnit);
            }
        }

        public static Sprite FromPng(byte[] png, string name, float pixelsPerUnit = GamePixelsPerUnit)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: true)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            if (!texture.LoadImage(png))
                throw new InvalidDataException($"\"{name}\" is not a readable PNG.");
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
