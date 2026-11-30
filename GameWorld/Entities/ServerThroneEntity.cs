
using System.Numerics;
using Shared.GameData.Entities.Classes;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace GameWorld.Entities;

public class ServerThroneEntity : EntityBase
{
    
    public ServerThroneEntity(ushort entityId, Vector3 spawnPos, MatchTeam team, HeroId unit, byte rotation = 0)
            : base (entityId, spawnPos, team, unit, rotation)
    {
            
    }

}