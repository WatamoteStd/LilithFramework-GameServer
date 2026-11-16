
using Shared.GameData.Entities.Classes;
using Shared.Packets.PacketContent;

namespace GameWorld.Commands;

public class PeerSnapshot
{
    
    public uint PeerId;
    public EntityBase Entity;
    public S2C_WorldSnapshotPacket Packet;
    public byte WriteIndex;

}