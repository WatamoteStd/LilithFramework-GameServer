
using Entities;
using GameWorld.Entities;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace GameWorld;

public partial class WorldHolder
{
    
    public void SpawnTowers()
    {
        
        var tower_light_1 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: MapConstants.LIGHT_MID_T1_POS,
            team: MatchTeam.Light,
            unit: HeroId.TowerLight1,
            towerRole: ServerBuildingEntity.TowerType.Outside_1,
            findTarget: FindClosesEnemy
        );
        var tower_light_2 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: MapConstants.LIGHT_MID_T2_POS,
            team: MatchTeam.Light,
            unit: HeroId.TowerLight2,
            towerRole: ServerBuildingEntity.TowerType.Outside_2,
            findTarget: FindClosesEnemy
        );
        var tower_light_3 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: MapConstants.LIGHT_MID_T3_POS,
            team: MatchTeam.Light,
            unit: HeroId.TowerLight3,
            towerRole: ServerBuildingEntity.TowerType.Outside_3,
            findTarget: FindClosesEnemy
        );

        RegisterEntity(tower_light_1, tower_light_2, tower_light_3);

        SubcribeBuildingEvents(tower_light_1);
        SubcribeBuildingEvents(tower_light_2);
        SubcribeBuildingEvents(tower_light_3);

        // DARK TEAN

        var tower_dark_1 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: MapConstants.DARK_MID_T1_POS,
            team: MatchTeam.Dark,
            unit: HeroId.TowerDark1,
            towerRole: ServerBuildingEntity.TowerType.Outside_1,
            findTarget: FindClosesEnemy
        );
        var tower_dark_2 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: MapConstants.DARK_MID_T2_POS,
            team: MatchTeam.Dark,
            unit: HeroId.TowerDark2,
            towerRole: ServerBuildingEntity.TowerType.Outside_2,
            findTarget: FindClosesEnemy
        );
        var tower_dark_3 = new ServerBuildingEntity(
            entityId: _nextEntityId++,
            spawnPos: MapConstants.DARK_MID_T3_POS,
            team: MatchTeam.Dark,
            unit: HeroId.TowerDark3,
            towerRole: ServerBuildingEntity.TowerType.Outside_3,
            findTarget: FindClosesEnemy
        );

        RegisterEntity(tower_dark_1, tower_dark_2, tower_dark_3);

        SubcribeBuildingEvents(tower_dark_1);
        SubcribeBuildingEvents(tower_dark_2);
        SubcribeBuildingEvents(tower_dark_3);

    }



}