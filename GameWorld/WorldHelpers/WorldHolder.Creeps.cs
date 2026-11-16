
using System.Numerics;
using GameWorld.Entities;
using GameWorld.Entities.Creeps;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace GameWorld;

public partial class WorldHolder
{
    
    public void SpawnCreepWave()
    {

        for(int i = 0; i < 2; i++)
        {

            Vector3 offset = new Vector3(Random.Shared.NextSingle() * 10f - 1f, 0, Random.Shared.NextSingle() * 10f - 1f);
            
            var midCreepLight = new ServerLineCreepEntity(
            _nextEntityId++,
            MapConstants.LIGHT_MID_WAYPOINTS[0] + offset,
            MatchTeam.Light,
            MapConstants.LIGHT_MID_WAYPOINTS,
            FindClosesEnemy,
            HeroId.MeleeCreepLight
            );

            
            var midCreepDark = new ServerLineCreepEntity(
            _nextEntityId++,
            MapConstants.DARK_MID_WAYPOINTS[0] + offset,
            MatchTeam.Dark,
            MapConstants.DARK_MID_WAYPOINTS,
            FindClosesEnemy,
            HeroId.MeleeCreepDark
            );

            
            RegisterEntity(midCreepDark, midCreepLight);
            
        }
        
        

    }


}