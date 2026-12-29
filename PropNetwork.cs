using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace UCHPropLib
{
    internal sealed class PropMessage : MessageBase
    {
        public int PlaceableId;
        public byte Kind;
        public int Value;
        public Vector2 Position;

        public override void Serialize(NetworkWriter writer)
        {
            writer.Write(PlaceableId);
            writer.Write(Kind);
            writer.Write(Value);
            writer.Write(Position);
        }

        public override void Deserialize(NetworkReader reader)
        {
            PlaceableId = reader.ReadInt32();
            Kind = reader.ReadByte();
            Value = reader.ReadInt32();
            Position = reader.ReadVector2();
        }
    }

    /// <summary>Client to host to everyone, like the game's own prop messages.</summary>
    [HarmonyPatch(typeof(LobbyManager), nameof(LobbyManager.Connect))]
    internal static class PropNetwork
    {
        private const short MessageType = 21840;

        private static void Postfix(LobbyManager __instance)
        {
            NetworkServer.RegisterHandler(MessageType, Relay);
            __instance.client?.RegisterHandler(MessageType, Receive);
        }

        internal static void Send(PropMessage message)
        {
            NetworkClient client = LobbyManager.instance != null ? LobbyManager.instance.client : null;
            if (client != null && client.isConnected)
                client.Send(MessageType, message);
        }

        private static void Relay(NetworkMessage raw)
        {
            NetworkServer.SendToAll(MessageType, raw.ReadMessage<PropMessage>());
        }

        private static void Receive(NetworkMessage raw)
        {
            PropMessage message = raw.ReadMessage<PropMessage>();
            foreach (Placeable placeable in Placeable.AllPlaceables)
            {
                if (placeable is PropBlock prop && prop.ID == message.PlaceableId && !prop.MarkedForDestruction)
                {
                    prop.OnMessage(message.Kind, message.Value, message.Position);
                    return;
                }
            }
        }
    }
}
