
using System.Numerics;
using GameWorld.Entities;
using GameWorld.Entities.Creeps;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace GameWorld;

public partial class WorldHolder
{
    
    /// <summary>
    /// Two melee creeps per lane per team, all three lanes. The body is the same
    /// code the mid-only version had, just called once per lane.
    /// </summary>
    public void SpawnCreepWave()
    {

        for(int i = 0; i < 2; i++)
        {

            Vector3 offset = new Vector3(Random.Shared.NextSingle() * 10f - 1f, 0, Random.Shared.NextSingle() * 10f - 1f);
            Vector3 offset2 = new Vector3(Random.Shared.NextSingle() * 10f - 1f, 0, Random.Shared.NextSingle() * 10f - 1f);

            SpawnCreepPair(MapConstants.LIGHT_TOP_WAYPOINTS, MapConstants.DARK_TOP_WAYPOINTS, offset, offset2);
            SpawnCreepPair(MapConstants.LIGHT_MID_WAYPOINTS, MapConstants.DARK_MID_WAYPOINTS, offset, offset2);
            SpawnCreepPair(MapConstants.LIGHT_BOTTOM_WAYPOINTS, MapConstants.DARK_BOTTOM_WAYPOINTS, offset, offset2);

        }

    }

    private void SpawnCreepPair(Vector3[] lightPath, Vector3[] darkPath, Vector3 lightOffset, Vector3 darkOffset)
    {

        var lightCreep = new ServerLineCreepEntity(
        _nextEntityId++,
        lightPath[0] + lightOffset,
        MatchTeam.Light,
        lightPath,
        FindClosesEnemy,
        HeroId.MeleeCreepLight
        );


        var darkCreep = new ServerLineCreepEntity(
        _nextEntityId++,
        darkPath[0] + darkOffset,
        MatchTeam.Dark,
        darkPath,
        FindClosesEnemy,
        HeroId.MeleeCreepDark
        );


        RegisterEntity(darkCreep, lightCreep);

        darkCreep.OnDie += (killer) =>
        {
            UnregisterEntity(darkCreep);
            GiveKillReward(killer, darkCreep.GoldReward, darkCreep.EntityId);
        };
        lightCreep.OnDie += (killer) =>
        {
            UnregisterEntity(lightCreep);
            GiveKillReward(killer, lightCreep.GoldReward, lightCreep.EntityId);
        };

    }

}
