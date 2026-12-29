using System;
using System.Linq;
using HarmonyLib;
using UnityEngine.Networking;

namespace UCHPropLib
{
    /// <summary>Client to host to everyone, like the game's own prop messages.</summary>
    [HarmonyPatch(typeof(LobbyManager), nameof(LobbyManager.Connect))]
    internal static class PropNetwork
    {
        private const short MessageType = 21840;

        private sealed class Packet : MessageBase
        {
            public int PlaceableId;
            public PropMessage Message;

            public override void Serialize(NetworkWriter writer)
            {
                writer.Write(PlaceableId);
                writer.Write(Message.Kind);
                writer.Write(Message.Value);
                writer.Write(Message.Position);
                writer.Write(Message.Text);
            }

            public override void Deserialize(NetworkReader reader)
            {
                PlaceableId = reader.ReadInt32();
                Message = new PropMessage(reader.ReadByte(), reader.ReadInt32(), reader.ReadVector2(), reader.ReadString());
            }
        }

        private static void Postfix(LobbyManager __instance)
        {
            NetworkServer.RegisterHandler(MessageType, Relay);
            __instance.client?.RegisterHandler(MessageType, Receive);
        }

        internal static void Send(int placeableId, PropMessage message)
        {
            NetworkClient client = LobbyManager.instance != null ? LobbyManager.instance.client : null;
            if (client != null && client.isConnected)
                client.Send(MessageType, new Packet { PlaceableId = placeableId, Message = message });
        }

        private static void Relay(NetworkMessage raw)
        {
            NetworkServer.SendToAll(MessageType, raw.ReadMessage<Packet>());
        }

        private static void Receive(NetworkMessage raw)
        {
            Packet packet = raw.ReadMessage<Packet>();
            Placeable prop = Placeable.AllPlaceables.FirstOrDefault(placeable =>
                placeable is IPropReceiver && placeable.ID == packet.PlaceableId && !placeable.MarkedForDestruction);
            try
            {
                (prop as IPropReceiver)?.OnMessage(packet.Message);
            }
            catch (Exception e)
            {
                // An exception that leaves a message handler disconnects the player.
                Plugin.Log.LogError($"\"{ModProp.Of(prop)?.Id}\" failed to handle a message: {e}");
            }
        }
    }
}
