
using Shared.Packets.PacketContent;
using Shared.Packets.PacketContent.Items;
using Shared.Packets.UDP;

namespace Interfaces;

public interface INetworkBroadcaster
{
    
    void SendToPeer(uint peerId, ref S2C_HandshakeResponsePacket pck);
    void SendToPeer(uint peerId, ref S2C_WorldSnapshotPacket pck);
    void SendToPeer(uint peerId, ref S2C_DamageNumberPacket pck);
    void SendToPeer(uint peerId, ref S2C_GoldUpdatePacket pck);
     public void SendToPeer(uint peerId, ref S2C_InvetorySnapshotPacket pck);
    void SendToAllPeers(ref S2C_WorldSnapshotPacket pck);
    void SendToAllPeers(ref S2C_ChatMessagePacket pck);
    void SendToAllPeers(ref S2C_SpawnProjectilePacket pck);
    bool HasPeers();

}