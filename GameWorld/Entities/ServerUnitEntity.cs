using System.Numerics;
using GameWorld.Projectiles;
using Shared.GameData.Entities;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace GameWorld.Entities;

public class ServerUnitEntity : UnitEntity
{

    public event Action<ServerProjectile>? OnRangeAttackCommited;

    private ServerUnitEntity? _attackTarget = null;
    private float _windUpTime = 0.25f;
    private float _curWindUpTime;
    private float _currentAttackReload = 0.0f;
    public ServerUnitEntity(ulong playerIdentif, ushort entityId, Vector3 spawnPos, MatchTeam team, HeroId hero = HeroId.None, byte rotation = 0) 
        : base (playerIdentif, entityId, spawnPos, team, hero, rotation)
    {
        
        Console.WriteLine($"[UnitId:{EntityId}] :  BasicAttackTime:{BasicAttackTime} sec");

    }

    public override void Update(float deltaTime)
    {
        _currentAttackReload -= deltaTime;
        
        switch(CurrentState)
        {
            
            case EntityStates.Move:
                {
                    Move(deltaTime);
                }
            break;

            case EntityStates.Attack:
                {
                    
                    if(_attackTarget is null)
                    {
                        CurrentState = EntityStates.Idle;
                        return;
                    }

                    if(_attackTarget.CurrentState == EntityStates.Dead)
                    {
                        _attackTarget = null;
                        return;
                    }

                    if(!IsInAttackRange(_attackTarget))
                    {
                        CurrentState = EntityStates.Chase;
                        return;
                    }

                    if(_currentAttackReload > 0.0f) return;
                    
                    CommitAttack(deltaTime);

                }
            break;

            case EntityStates.Chase: 
                {
                    if (_attackTarget == null) { CurrentState = EntityStates.Idle; break; }
                    _moveTarget = _attackTarget.Position;
                    Move(deltaTime);
                    if (IsInAttackRange(_attackTarget)) 
                    {
                        CurrentState = EntityStates.Attack;
                    }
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

    public void SetAttackTarget(ServerUnitEntity target)
    {
        
        if(target is null) return;

        _attackTarget = target;
        CurrentState = EntityStates.Attack;
    }

    public bool IsInAttackRange(ServerUnitEntity target)
    {
        
        float dx = target.Position.X - Position.X;
        float dz = target.Position.Z - Position.Z;

        float distSquared = (dx * dx) + (dz * dz);
        
        float effectiveRange = AttackRange + Radius + target.Radius;
        float rangeSqueared = effectiveRange * effectiveRange;

        return distSquared <= rangeSqueared;

    }

    public void CommitAttack(float delta)
    {
        
        _curWindUpTime += delta;
        if(_curWindUpTime >= _windUpTime)
        {
            
            if(_attackTarget == null) return;
            if(!IsInAttackRange(_attackTarget)) return;

            if(AttackType == AttackTypes.Melee)
            {
                _attackTarget.TakeDamage(Damage, DamageTypes.Physsical, EntityId);
            }
            else
            {
                ServerProjectile prj = new ServerProjectile
                {
                    CasterId = EntityId,
                    TargetId = _attackTarget.EntityId,
                    PositionX = Position.X,
                    PositionZ = Position.Z,
                    Damage = this.Damage,
                    Radius = 0.35f,
                    Speed = 6.0f
                };
                OnRangeAttackCommited?.Invoke(prj);
            }

            _curWindUpTime = 0;
            _currentAttackReload = BasicAttackTime;
            
        }

    }


}