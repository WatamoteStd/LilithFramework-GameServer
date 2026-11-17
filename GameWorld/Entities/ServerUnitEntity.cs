using System.Numerics;
using GameWorld.Items.Inventory;
using GameWorld.Projectiles;
using Shared.GameData;
using Shared.GameData.Entities;
using Shared.GameData.Entities.Classes;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;
using Shared.GameData.Items;
using Shared.Packets.PacketContent;

namespace GameWorld.Entities;

public class ServerUnitEntity : UnitEntity
{

    public event Action<ServerProjectile>? OnRangeAttackCommited;
    public event Action<float, float>? OnGoldChanged;

    private ServerEntityInventory _inventory = new(6);

    public ServerUnitEntity(ushort entityId, Vector3 spawnPos, MatchTeam team, HeroId hero = HeroId.None, byte rotation = 0) 
        : base (entityId, spawnPos, team, hero, rotation)
    {
        
        _inventory.OnChanged += RecalculateAllStats;

    }

    public override void Update(float deltaTime)
    {

        if(CurrentState == EntityStates.Dead)
        {
            _curRespawnTime -= deltaTime;
            if(_curRespawnTime <= 0.0f)
            {
                Respawn();
                return;
            }
        }

        Regenerate(deltaTime);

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
                    Chase(deltaTime);
                }
            break;

        }

    }

    public override void SetMoveTarget(float x, float z)
    {
        _moveTarget = new Vector3(x, Position.Y, z);
        CurrentState = EntityStates.Move;
    }

    protected virtual void Chase(float delta)
    {
        
        if (_attackTarget == null)
        {
            CurrentState = EntityStates.Idle;
            return;
        }
        _moveTarget = _attackTarget.Position;
        Move(delta);
        if (IsInAttackRange(_attackTarget)) 
        {
            CurrentState = EntityStates.Attack;
        }

    }

    protected void Move(float delta)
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

    public void SetAttackTarget(EntityBase target)
    {
        
        if(target is null) return;

        _attackTarget = target;
        CurrentState = EntityStates.Attack;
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
                    Radius = 1.2f,
                    Speed = 14.0f
                };
                OnRangeAttackCommited?.Invoke(prj);
            }

            _curWindUpTime = 0;
            _currentAttackReload = BasicAttackTime;
            
        }

    }

    public void RecalculateAllStats()
    {
        
        float finMaxHealth = _dllData.BaseHealth;
        float finDamage = _dllData.Damage;
        float finHealthRegen = _dllData.HealthRegen;
        float finArmor = _dllData.Armor;

        foreach(var mod in _inventory.GetStatModifiers())
        {

            float val = (mod.Action == ItemStatAction.Increase) ? mod.Value : -mod.Value;

            if(mod.Action == ItemStatAction.Multiply || mod.Action == ItemStatAction.Divide) 
                continue;

            switch(mod.Stat)
            {
                
                case StatType.Health:
                    finMaxHealth += val;
                break;  
                case StatType.HealthRegen:
                    finHealthRegen += val;
                break;
                case StatType.Damage:
                    finDamage += val;
                break; 
                case StatType.Armor:
                    finArmor += val;
                break;

            }


        }

        float healthDif = finMaxHealth - MaxHealth;

        _maxHealth = finMaxHealth;
        Health += healthDif;
        Damage = finDamage;
        Armor = finArmor;
        HealthRegen = finHealthRegen;

        if(Health > MaxHealth)
        {
            Health = MaxHealth;
        }

    }

    // INVENROTY TRANS
    public bool TryAddItem(ItemId item) => _inventory.TryAddItem(item);
    public bool TryRemoveItem(ItemId item) => _inventory.TryRemoveItem(item);
    public bool TryRemoveItem(byte slot) => _inventory.TryRemoveItem(slot);

    public override void Die(EntityBase killer)
    {
        base.Die(killer);
    }

    public override void ChangeGold(float value, ItemStatAction action)
    {
        base.ChangeGold(value, action);
        
        OnGoldChanged?.Invoke(Gold, value);
    }


}