using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace UCHPropLib
{
    public static class SpriteLoader
    {
        /// <summary>The resolution of the game's own artwork: 64 pixels are one grid square.</summary>
        public const float GamePixelsPerUnit = 64f;

        /// <summary>Loads a PNG that is embedded in the calling mod, by the end of its resource name, e.g. "mine.png".</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static Sprite FromResource(string fileName, float pixelsPerUnit = GamePixelsPerUnit)
        {
            return FromPng(ReadResource(Assembly.GetCallingAssembly(), fileName), fileName, pixelsPerUnit);
        }

        /// <summary>
        /// Loads the frames of an animation from one embedded PNG, a grid of equally large images. They are returned row by
        /// row, starting at the top left. Play them with <see cref="SpriteAnimation"/>.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static Sprite[] SheetFromResource(string fileName, int columns, int rows, float pixelsPerUnit = GamePixelsPerUnit)
        {
            Texture2D texture = LoadTexture(ReadResource(Assembly.GetCallingAssembly(), fileName), fileName);
            float width = (float)texture.width / columns, height = (float)texture.height / rows;
            var frames = new Sprite[columns * rows];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Create(texture, new Rect(i % columns * width, (rows - 1 - i / columns) * height, width, height), $"{fileName} {i}", pixelsPerUnit);
            return frames;
        }

        public static Sprite FromPng(byte[] png, string name, float pixelsPerUnit = GamePixelsPerUnit)
        {
            Texture2D texture = LoadTexture(png, name);
            return Create(texture, new Rect(0f, 0f, texture.width, texture.height), name, pixelsPerUnit);
        }

        private static byte[] ReadResource(Assembly assembly, string fileName)
        {
            string resource = Array.Find(assembly.GetManifestResourceNames(), name => name == fileName || name.EndsWith("." + fileName, StringComparison.Ordinal))
                ?? throw new FileNotFoundException($"{assembly.GetName().Name} has no embedded resource \"{fileName}\".");
            using (Stream stream = assembly.GetManifestResourceStream(resource))
            using (var buffer = new MemoryStream())
            {
                stream.CopyTo(buffer);
                return buffer.ToArray();
            }
        }

        private static Texture2D LoadTexture(byte[] png, string name)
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
            return texture;
        }

        private static Sprite Create(Texture2D texture, Rect area, string name, float pixelsPerUnit)
        {
            var sprite = Sprite.Create(texture, area, new Vector2(0.5f, 0.5f), pixelsPerUnit);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
