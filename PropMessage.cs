using UnityEngine;

namespace UCHPropLib
{
    /// <summary>Something a prop tells its copies in the other players' games.</summary>
    public readonly struct PropMessage
    {
        /// <summary>What the message is about. The meaning is up to your prop.</summary>
        public readonly byte Kind;
        public readonly int Value;
        public readonly Vector2 Position;

        /// <summary>Anything that doesn't fit the other fields. Never null.</summary>
        public readonly string Text;

        public PropMessage(byte kind, int value = 0, Vector2 position = default, string text = null)
        {
            Kind = kind;
            Value = value;
            Position = position;
            Text = text ?? "";
        }
    }

    /// <summary>
    /// For props that receive messages without being a <see cref="PropBlock"/>, e.g. <c>class MySaw : LinearSaw, IPropReceiver</c>.
    /// Send them with <see cref="PropTools.Send(Placeable, byte, int, Vector2, string)"/>.
    /// </summary>
    public interface IPropReceiver
    {
        /// <summary>May arrive after the run it belongs to has ended.</summary>
        void OnMessage(PropMessage message);
    }

    /// <summary>For props with settings of their own that should be saved in levels, e.g. a direction or a timer.</summary>
    public interface IPropData
    {
        /// <summary>Called when the level is saved. Null or empty saves nothing.</summary>
        string SaveData();

        /// <summary>Called with the saved text after the level was loaded and the prop was placed.</summary>
        void LoadData(string data);
    }
}
