using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UCHPropLib
{
    /// <summary>What props commonly need. Everything works for any kind of prop.</summary>
    public static class PropTools
    {
        /// <summary>
        /// Delivers a message to this prop in every player's game, the sender's included. Messages go through the host, so
        /// all players receive them in the same order.
        /// </summary>
        public static void Send(this Placeable prop, byte kind, int value = 0, Vector2 position = default, string text = null)
        {
            PropNetwork.Send(prop.ID, new PropMessage(kind, value, position, text));
        }

        /// <summary>True for exactly one player: the one to decide things that must be the same for everyone.</summary>
        public static bool IsHost => LobbyManager.instance != null && LobbyManager.instance.IsHost;

        /// <summary>Characters that are currently running and can be hurt.</summary>
        public static IEnumerable<Character> LivingCharacters()
        {
            GameControl game = LobbyManager.instance != null ? LobbyManager.instance.CurrentGameController : null;
            if (game == null)
                return Enumerable.Empty<Character>();
            return game.CurrentPlayerQueue.Where(player => player != null && IsAlive(player.CharacterInstance))
                .Select(player => player.CharacterInstance).ToList();
        }

        public static bool IsAlive(Character character)
        {
            if (character == null || !character.Enabled || character.Dying || character.Success)
                return false;
            if (character.isZombie)
                return !character.zombieLocallyDead;
            return !character.Dead && !character.LocallyDead && !character.isGhost;
        }

        /// <summary>The living character closest to a point, or null if none is within the distance.</summary>
        public static Character Nearest(Vector2 point, float maxDistance = float.PositiveInfinity)
        {
            Character nearest = null;
            foreach (Character character in LivingCharacters())
            {
                float distance = Vector2.Distance(point, Center(character));
                if (distance > maxDistance)
                    continue;
                maxDistance = distance;
                nearest = character;
            }
            return nearest;
        }

        /// <summary>The living character with this <c>networkNumber</c>, or null. Use the number to name a character in a message.</summary>
        public static Character FindCharacter(int networkNumber)
        {
            return LivingCharacters().FirstOrDefault(character => character.networkNumber == networkNumber);
        }

        /// <summary>The middle of a character's body. Its position is at the hips.</summary>
        public static Vector2 Center(Character character)
        {
            return character.transform.position + Vector3.up * (0.3f * character.transform.localScale.y);
        }

        /// <summary>
        /// Kills a character and credits the player who placed the prop. Every player's game only decides about its own
        /// characters, so call this in all of them, e.g. from a message.
        /// </summary>
        public static void Kill(this Placeable prop, Character character)
        {
            character.KillCharacter(prop.KillType, deathFreezeOn: true, prop.placedByPlayerNumber);
        }

        /// <summary>Kills everyone whose body centre is within the radius. See <see cref="Kill"/>.</summary>
        public static void KillWithin(this Placeable prop, Vector2 point, float radius)
        {
            foreach (Character character in LivingCharacters())
            {
                if (Vector2.Distance(point, Center(character)) <= radius)
                    prop.Kill(character);
            }
        }

        /// <summary>
        /// Throws a character, like the game's cannon does. Like <see cref="Kill"/> it only affects this game's own characters.
        /// They can't be thrown again until the cooldown (in seconds) is over. Returns whether the character was thrown.
        /// </summary>
        public static bool Push(Character character, Vector2 velocity, float cooldown = 0.2f)
        {
            return character.hasAuthority && character.AddImpulse(velocity, cooldown);
        }

        /// <summary>Plays one of the game's own sound events, e.g. "SFX_Pieces_Minibomb_Explode", at the prop.</summary>
        public static void PlaySound(this Placeable prop, string eventName)
        {
            AkSoundEngine.PostEvent(eventName, prop.gameObject);
        }

        public static void ShakeCamera()
        {
            LobbyManager.instance?.GetCurrentZoomCamera()?.shakeCamera();
        }

        /// <summary>
        /// Creates an object that belongs to the current run, e.g. a shot or an effect. It disappears when the run ends or
        /// the prop is destroyed. It only exists in this player's game: to have it in all of them, call this from a message.
        /// </summary>
        public static GameObject Spawn(this Placeable prop, string name, Vector2 position, Sprite sprite = null, string sortingLayer = "MovingBlocks")
        {
            var thing = new GameObject(name);
            thing.transform.position = position;
            if (sprite != null)
            {
                SpriteRenderer art = thing.AddComponent<SpriteRenderer>();
                art.sprite = sprite;
                art.sortingLayerName = sortingLayer;
            }
            ModProp.Of(prop)?.Track(thing);
            return thing;
        }

        /// <summary>All props of one kind that are placed in the level.</summary>
        public static IEnumerable<Placeable> FindPlaced(string id)
        {
            return Placeable.AllPlaceables.Where(placeable => placeable != null && placeable.Placed && !placeable.MarkedForDestruction
                && !(placeable is MultipiecePart) && ModProp.Of(placeable)?.Id == id).ToList();
        }
    }
}
