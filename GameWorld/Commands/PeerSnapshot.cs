
using Shared.GameData.Entities.Classes;
using Shared.Packets.PacketContent;

namespace GameWorld.Commands;

public class PeerSnapshot
{
    
    public uint PeerId;
    public EntityBase Entity;
    public S2C_WorldSnapshotPacket Packet;
    public byte WriteIndex;

    /// <summary>
    /// Entity id to the tick its baseline was written into a packet for this
    /// peer. Only the difference to the current tick is read, so it answers
    /// "how long ago did we send this peer the numbers for that entity".
    /// </summary>
    public Dictionary<ushort, uint> SentTicks = new();

}