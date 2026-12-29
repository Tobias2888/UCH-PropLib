using System.Collections.Generic;
using UnityEngine;

namespace UCHPropLib
{
    /// <summary>
    /// Base class for props. From the game's <see cref="ActiveBlock"/> you get <c>Act(deltaTime)</c>, called on every
    /// physics step of a run, and <c>Reset()</c>, called whenever the prop has to return to its starting state.
    /// </summary>
    public abstract class PropBlock : ActiveBlock
    {
        /// <summary>Id of the <see cref="PropDefinition"/> this prop was made from.</summary>
        public string PropId;

        public PropDefinition Definition => PropLibrary.Find(PropId);

        /// <summary>
        /// Calls <see cref="OnMessage"/> on this prop for every player in the lobby, the sender included. Messages go
        /// through the host, so all players receive them in the same order.
        /// </summary>
        protected void Send(byte kind, int value = 0, Vector2 position = default)
        {
            PropNetwork.Send(new PropMessage { PlaceableId = ID, Kind = kind, Value = value, Position = position });
        }

        /// <summary>A message sent with <see cref="Send"/>. It may arrive after the run it belongs to has ended.</summary>
        protected internal virtual void OnMessage(byte kind, int value, Vector2 position)
        {
        }

        /// <summary>Characters that are currently running and can be hurt.</summary>
        protected static IEnumerable<Character> LivingCharacters()
        {
            GameControl game = LobbyManager.instance != null ? LobbyManager.instance.CurrentGameController : null;
            if (game == null)
                yield break;
            foreach (GamePlayer player in game.CurrentPlayerQueue)
            {
                if (player != null && IsAlive(player.CharacterInstance))
                    yield return player.CharacterInstance;
            }
        }

        protected static bool IsAlive(Character character)
        {
            if (character == null || !character.Enabled || character.Dying || character.Success)
                return false;
            if (character.isZombie)
                return !character.zombieLocallyDead;
            return !character.Dead && !character.LocallyDead && !character.isGhost;
        }
    }
}
