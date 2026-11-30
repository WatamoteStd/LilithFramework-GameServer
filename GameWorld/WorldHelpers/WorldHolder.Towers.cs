
using System.Numerics;
using Entities;
using GameWorld.Entities;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace GameWorld;

public partial class WorldHolder
{

    /// <summary>
    /// Three towers per lane per team: mid uses the hand placed positions, the
    /// side lanes use the ones derived from the lane waypoints in MapConstants.
    /// </summary>
    public void SpawnTowers()
    {

        SpawnTowerLine(MatchTeam.Light,
            MapConstants.LIGHT_TOP_T1_POS, MapConstants.LIGHT_TOP_T2_POS, MapConstants.LIGHT_TOP_T3_POS);
        SpawnTowerLine(MatchTeam.Light,
            MapConstants.LIGHT_MID_T1_POS, MapConstants.LIGHT_MID_T2_POS, MapConstants.LIGHT_MID_T3_POS);
        SpawnTowerLine(MatchTeam.Light,
            MapConstants.LIGHT_BOTTOM_T1_POS, MapConstants.LIGHT_BOTTOM_T2_POS, MapConstants.LIGHT_BOTTOM_T3_POS);

        SpawnTowerLine(MatchTeam.Dark,
            MapConstants.DARK_TOP_T1_POS, MapConstants.DARK_TOP_T2_POS, MapConstants.DARK_TOP_T3_POS);
        SpawnTowerLine(MatchTeam.Dark,
            MapConstants.DARK_MID_T1_POS, MapConstants.DARK_MID_T2_POS, MapConstants.DARK_MID_T3_POS);
        SpawnTowerLine(MatchTeam.Dark,
            MapConstants.DARK_BOTTOM_T1_POS, MapConstants.DARK_BOTTOM_T2_POS, MapConstants.DARK_BOTTOM_T3_POS);

    }

    public void SpawnThrones()
    {
        
        SpawnTeamThrone(MatchTeam.Dark, MapConstants.DARK_THRONE);
        SpawnTeamThrone(MatchTeam.Light, MapConstants.LIGHT_THRONE);

    }

    private void SpawnTeamThrone(MatchTeam team, Vector3 pos)
    {
        
        var throne = new ServerThroneEntity( 
            entityId: _nextEntityId++,
            spawnPos: pos,
            team: team,
            unit: HeroId.Throne
        );

        RegisterEntity(throne);
        SubcribeThroneEvent(throne);

    }

    private void SpawnTowerLine(MatchTeam team, Vector3 t1Pos, Vector3 t2Pos, Vector3 t3Pos)
    {

        HeroId hero1 = team == MatchTeam.Light ? HeroId.TowerLight1 : HeroId.TowerDark1;
        HeroId hero2 = team == MatchTeam.Light ? HeroId.TowerLight2 : HeroId.TowerDark2;
        HeroId hero3 = team == MatchTeam.Light ? HeroId.TowerLight3 : HeroId.TowerDark3;

        var tower1 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: t1Pos,
            team: team,
            unit: hero1,
            towerRole: ServerBuildingEntity.TowerType.Outside_1,
            findTarget: FindClosesEnemy
        );
        var tower2 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: t2Pos,
            team: team,
            unit: hero2,
            towerRole: ServerBuildingEntity.TowerType.Outside_2,
            findTarget: FindClosesEnemy
        );
        var tower3 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: t3Pos,
            team: team,
            unit: hero3,
            towerRole: ServerBuildingEntity.TowerType.Outside_3,
            findTarget: FindClosesEnemy
        );

        RegisterEntity(tower1, tower2, tower3);

        SubcribeBuildingEvents(tower1);
        SubcribeBuildingEvents(tower2);
        SubcribeBuildingEvents(tower3);

    }

}
