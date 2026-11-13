using System.Numerics;
using Shared.GameData.Entities;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace GameWorld.Entities;

public class ServerUnitEntity : UnitEntity
{
    public ServerUnitEntity(ulong playerIdentif, ushort entityId, Vector3 spawnPos, MatchTeam team, HeroId hero = HeroId.None, byte rotation = 0) 
        : base (playerIdentif, entityId, spawnPos, team, hero, rotation)
    {
    }

    public override void Update(float deltaTime)
    {
        
        switch(CurrentState)
        {
            
            case EntityStates.Move:
                {
                    Move(deltaTime);
                }
            break;

        }

    }

    public override void SetMoveTarget(float x, float z)
    {
        _moveTarget = new Vector3(x, Position.Y, z);
        CurrentState = EntityStates.Move;
    }

    private void Move(float delta)
    {
        Vector3 toTarget = _moveTarget - Position;
        float distance = toTarget.Length();

        if (distance < 0.1f)
        {
            Position = _moveTarget;
            CurrentState = EntityStates.Idle;
            return;
        }

        // Идем к цели
        Vector3 direction = toTarget / distance;
        float step = Speed * delta;

        if (step >= distance)
        {
            Position = _moveTarget;
            CurrentState = EntityStates.Idle;
        }
        else
        {
            Position += direction * step;
        }
    }
}