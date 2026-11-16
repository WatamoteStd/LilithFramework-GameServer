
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

        _currentAttackReload -= deltaTime;

        if(CurrentState == EntityStates.Dead)
        {
            _curRespawnTime -= deltaTime;
            if(_curRespawnTime <= 0)
            {
                Respawn();
            }
            return;
        }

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
                        CurrentState = EntityStates.Move;
                        return;
                    }

                    if(!IsInAttackRange(_attackTarget))
                    {
                        _moveTarget = _attackTarget.Position;
                        MoveToTarget(deltaTime);
                        return;
                    }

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
        if(_curWindUpTime >= _windUpTime)
        {
            
            if(_attackTarget == null) return;
            if(!IsInAttackRange(_attackTarget))
            {
                _curWindUpTime = _windUpTime;
                return;
            }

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

    protected void NextWaypoint()
    {
        _currentWaypointIndex++;

        if(_currentWaypointIndex >= _pathArray.Length)
        {
            _currentWaypointIndex = 0; // just for test
        }
        _moveTarget = _pathArray[_currentWaypointIndex];

    }

    public override void Respawn()
    {
        base.Respawn();
        _currentWaypointIndex = 0;
    }
    
    

}