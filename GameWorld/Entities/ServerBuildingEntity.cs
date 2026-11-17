
using System.Numerics;
using GameWorld.Entities;
using GameWorld.Projectiles;
using Shared.GameData.Entities.Classes;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace Entities;

public class ServerBuildingEntity : EntityBase
{

    public enum TowerType : byte
    {
        Outside_1 = 0,
        Outside_2 = 1,
        Outside_3 = 2
    }

    public TowerType TowerRole {get; protected set;}

    public delegate EntityBase? FindTargetFunc(Vector3 position, float range, MatchTeam team);
    private FindTargetFunc _findTarget;

    public event Action<ServerProjectile>? OnAttackCommited;

    private float _curReload;

    private float _scanCooldown = 1.0f;
    private float _curScanCooldown = 0.0f;
    private EntityBase? _currentTarget = null;


    
    public ServerBuildingEntity(ushort entityId, Vector3 spawnPos, MatchTeam team, FindTargetFunc findTarget, HeroId unit, TowerType towerRole, byte rotation = 0)
            : base (entityId, spawnPos, team, unit, rotation)
    {
        CurrentState = EntityStates.Idle;
        _findTarget = findTarget;
        TowerRole = towerRole;
    }

    public override void Update(float deltaTime)
    {
        _curScanCooldown -= deltaTime;
        _curReload -= deltaTime;
        Regenerate(deltaTime);
        
        switch(CurrentState)
        {
            
            case EntityStates.Idle:
                {
                    
                    if(_curScanCooldown > 0.0f) return;
                    
                    _currentTarget = _findTarget(Position, AttackRange, EntityTeam);
                    if(_currentTarget is not null)
                    {
                        CurrentState = EntityStates.Attack;
                    }
                    _curScanCooldown = _scanCooldown;

                }
            break;

            case EntityStates.Attack:
                {
                    if(_currentTarget == null || _currentTarget.CurrentState == EntityStates.Dead)
                    {
                        _currentTarget = null;
                        CurrentState = EntityStates.Idle;
                        return;
                    }

                    if(!IsInAttackRange(_currentTarget))
                    {
                        _currentTarget = null;
                        CurrentState = EntityStates.Idle;
                        return;
                    }

                    if(_curReload <= 0.0f)
                    {
                        var prj = new ServerProjectile()
                        {
                            Caster = this,
                            TargetId = _currentTarget.EntityId,
                            PositionX = Position.X,
                            PositionZ = Position.Z,
                            Speed = 14.0f,
                            Damage = this.Damage,
                            Radius = 1.2f,
                            IsActive = true
                        };
                        OnAttackCommited?.Invoke(prj);

                        _curReload = BasicAttackTime;


                    }

                }
            break;

        }

    }


}