using System.Collections.Generic;
using UnityEngine;

namespace UCHPropLib
{
    /// <summary>
    /// Base class for props with logic entirely of their own. From the game's <see cref="ActiveBlock"/> you get
    /// <c>Act(deltaTime)</c>, called on every physics step of a run, and <c>Reset()</c>, called whenever the prop has to
    /// return to its starting state. <see cref="PropTools"/> has the common building blocks.
    /// </summary>
    public abstract class PropBlock : ActiveBlock, IPropReceiver
    {
        /// <summary>Id of the <see cref="PropDefinition"/> this prop was made from.</summary>
        public string PropId => ModProp.Of(this).Id;

        public PropDefinition Definition => PropLibrary.Find(PropId);

        /// <summary>Calls <see cref="OnMessage(PropMessage)"/> on this prop for every player, see <see cref="PropTools.Send"/>.</summary>
        protected void Send(byte kind, int value = 0, Vector2 position = default)
        {
            PropTools.Send(this, kind, value, position);
        }

        /// <summary>A message sent with Send. It may arrive after the run it belongs to has ended.</summary>
        public virtual void OnMessage(PropMessage message)
        {
            OnMessage(message.Kind, message.Value, message.Position);
        }

        /// <summary>The short form of <see cref="OnMessage(PropMessage)"/>, for messages without text.</summary>
        protected internal virtual void OnMessage(byte kind, int value, Vector2 position)
        {
        }

        /// <summary>Characters that are currently running and can be hurt.</summary>
        protected static IEnumerable<Character> LivingCharacters() => PropTools.LivingCharacters();

        protected static bool IsAlive(Character character) => PropTools.IsAlive(character);
    }
}
