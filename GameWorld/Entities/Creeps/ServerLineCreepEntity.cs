
using System.Numerics;
using GameWorld.Projectiles;
using Shared.GameData.Entities;
using Shared.GameData.Entities.Classes;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;

namespace GameWorld.Entities.Creeps;

public class ServerLineCreepEntity : UnitEntity
{

    public event Action<ServerProjectile>? OnRangeAttackCommited;

    public delegate EntityBase? FindClosesEnemy(Vector3 pos, float range, MatchTeam team);
    protected FindClosesEnemy _findTarget;
    protected Vector3[] _pathArray;
    protected int _currentWaypointIndex = 0;

    // FOR AGGRO ========================
    protected float _aggroRange;
    protected float _hearthBeatTime = 0.5f;
    protected float _curHearthTime;


    
    public ServerLineCreepEntity(ushort entityId, Vector3 spawnPos, MatchTeam team, Vector3[] pathArray,
        FindClosesEnemy findFunc, HeroId hero = HeroId.None, byte rotation = 0)
        : base(entityId, spawnPos, team, hero, rotation)
    {
        
        _pathArray = pathArray;
        _moveTarget = _pathArray[_currentWaypointIndex];
        CurrentState = EntityStates.Move;

        _aggroRange = AttackRange * 7f;
        _findTarget = findFunc;

    }

    public override void Update(float deltaTime)
    {
        if (CurrentState == EntityStates.Dead) return;

        _currentAttackReload -= deltaTime;
        Regenerate(deltaTime);

        _curHearthTime -= deltaTime;
        if(_curHearthTime <= 0)
        {
            Heartbeat();
        }
        
        switch(CurrentState)
        {
            
            case EntityStates.Idle:
                {
                    
                }
            break;

            case EntityStates.Move:
                {
                    MoveByWaypoint(deltaTime);
                }
            break;

            case EntityStates.Chase:
                {
                    
                    if(_attackTarget == null || _attackTarget.CurrentState == EntityStates.Dead)
                    {
                        _attackTarget = null;
                        _moveTarget = _pathArray[_currentWaypointIndex];
                        CurrentState = EntityStates.Move;
                        return;
                    }

                    if(!IsInAttackRange(_attackTarget))
                    {
                        _moveTarget = _attackTarget.Position;
                        MoveToTarget(deltaTime);
                        return;
                    }
                    _curWindUpTime = 0;
                    CurrentState = EntityStates.Attack;

                }
            break;

            case EntityStates.Attack:
                {
                    
                    if(_attackTarget == null || !IsInAttackRange(_attackTarget))
                    {
                        CurrentState = EntityStates.Chase;
                        return;
                    }

                    if(_currentAttackReload > 0.0f) return;
                    CommitAttack(deltaTime);

                }
            break;

        }

    }


    protected void MoveToTarget(float delta)
    {
        
        Vector3 toTarget = _attackTarget!.Position - Position;
        float dist = toTarget.Length();

        if(dist > _aggroRange * 1.2f) 
        {
            _attackTarget = null;
            CurrentState = EntityStates.Move;
            return;
        }

        if (dist > 0.1f)
        {
            Position += (toTarget / dist) * Speed * delta;
        }

    }
    protected void MoveByWaypoint(float delta)
    {
        
        Vector3 toTarget = _moveTarget - Position;
        float distance = toTarget.Length();

        
        if (distance < 0.1f)
        {
            NextWaypoint();
            return;
        }

        Vector3 direction = toTarget / distance;
        float step = Speed * delta;

        if (step >= distance)
        {
            NextWaypoint();
            return;
        }
        else
        {
            Position += direction * step;
        }

    }

    protected void Heartbeat()
    {
        
        _curHearthTime = _hearthBeatTime;
        
        _attackTarget = _findTarget(Position, _aggroRange, EntityTeam);

        if(_attackTarget == null)
        {
            if(CurrentState != EntityStates.Move)
            {
                _moveTarget = _pathArray[_currentWaypointIndex];
            }
            CurrentState = EntityStates.Move;
            return;
        } 

        if(IsInAttackRange(_attackTarget))
        {
            CurrentState = EntityStates.Attack;
            return;
        }
        else
        {
            CurrentState = EntityStates.Chase;
            return;
        }

    }

    public void CommitAttack(float delta)
    {
        
        _curWindUpTime += delta;
        if(_curWindUpTime >= EffectiveWindUpTime)
        {
            
            if(_attackTarget == null) return;
            if(!IsInAttackRange(_attackTarget))
            {
                _curWindUpTime = EffectiveWindUpTime;
                return;
            }

            if(AttackType == AttackTypes.Melee)
            {
                _attackTarget.TakeDamage(Damage, DamageTypes.Physsical, this);
            }
            else
            {
                ServerProjectile prj = new ServerProjectile
                {
                    Caster = this,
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
            _currentAttackReload = MathF.Max(0f, AttackInterval - EffectiveWindUpTime);
            
        }
    }

    protected void NextWaypoint()
    {

        if(_currentWaypointIndex + 1 >= _pathArray.Length)
        {
            _moveTarget = _pathArray[_currentWaypointIndex];
            CurrentState = EntityStates.Idle;
            return;
        }
        _currentWaypointIndex++;
        _moveTarget = _pathArray[_currentWaypointIndex];

    }

    public override void Respawn()
    {
        
    }
    

}