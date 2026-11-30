using System.Numerics;
using GameWorld.Items.Inventory;
using GameWorld.Projectiles;
using Shared.GameData;
using Shared.GameData.Entities;
using Shared.GameData.Entities.Classes;
using Shared.GameData.Entities.StatusEffects;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;
using Shared.GameData.Items;
using Shared.Packets.PacketContent;
using Shared.Packets.PacketContent.Items;
using Shared.GameData.Entities.StatusEffects.Property;

namespace GameWorld.Entities;

public class ServerUnitEntity : UnitEntity
{

    public event Action<ServerProjectile>? OnRangeAttackCommited;
    public event Action<float, float, ItemStatAction, ushort>? OnGoldChanged;
    public event Action<S2C_InvetorySnapshotPacket>? OnInventoryChanged;
    public void ResendInventory() => InventoryChanged();


    private ServerEntityInventory _inventory = new(6);

    public ServerUnitEntity(ushort entityId, Vector3 spawnPos, MatchTeam team, HeroId hero = HeroId.None, byte rotation = 0) 
        : base (entityId, spawnPos, team, hero, rotation)
    {
        
        _inventory.OnChanged += InventoryChanged;
        GoldReward = 150;

        RecalculateAllStats();

    }

    public override void Update(float deltaTime)
    {

        if(CurrentState == EntityStates.Dead)
        {
            _curRespawnTime -= deltaTime;
            if(_curRespawnTime <= 0.0f)
            {
                Respawn();
            }
            return;
        }

        Regenerate(deltaTime);

        _currentAttackReload -= deltaTime;


        foreach(var effect in StatusEffects)
        {

            if(effect.Data.IsPersistant) continue;

            effect.Remaining -= deltaTime;
            if(effect.Remaining <= 0)
            {
                _deletableEffects.Add(effect);
            }
        }

        if(_deletableEffects.Count > 0)
        {
            
            foreach(var effect in _deletableEffects)
            {
                StatusEffects.Remove(effect);
            }
            RecalculateAllStats();
            _deletableEffects.Clear();

        }

        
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
                    Radius = 1.2f,
                    Speed = 14.0f
                };
                OnRangeAttackCommited?.Invoke(prj);
            }

            _curWindUpTime = 0;
            _currentAttackReload = MathF.Max(0f, AttackInterval - EffectiveWindUpTime);
            
        }

    }

    public override void RecalculateAllStats()
    {
        
        float finMaxHealth = _dllData.BaseHealth;
        float finDamage = _dllData.Damage;
        float finHealthRegen = _dllData.HealthRegen;
        float finArmor = _dllData.Armor;
        float finMaxMana = _dllData.BaseMana;
        float finManaRegen = _dllData.ManaRegen;
        float finAttackRange = _dllData.AttackRange;
        float finMoveSpeed = _dllData.MoveSpeed;

        float finAttackSpeed = 100f;


        List<StatModifier> mods = new();
        mods.AddRange(_inventory.GetStatModifiers());

        foreach(var stat in StatusEffects)
        {
            if(stat.Data.Type != StatusEffectType.StatModify) continue;
            mods.Add(stat.Data.Modifier);
        }

        foreach(var mod in mods)
        {
            
            if(mod.Action == ItemStatAction.Multiply || mod.Action == ItemStatAction.Divide) continue;
            float val = mod.Action == ItemStatAction.Increase ? mod.Value : -mod.Value;

            switch(mod.Stat)
            {
                
                case StatType.Health:
                    finMaxHealth += val;
                break;
                case StatType.HealthRegen:
                    finHealthRegen += val;
                break;
                case StatType.Mana:
                    finMaxMana += val;
                break;
                case StatType.ManaRegen:
                    finManaRegen += val;
                break;
                case StatType.Armor:
                    finArmor += val;
                break;
                case StatType.AttackRange:
                    finAttackRange += val;
                break;
                case StatType.AttackSpeed:
                    finAttackSpeed += val;
                break;
                case StatType.Damage:
                    finDamage += val;
                break;
                case StatType.MoveSpeed:
                    finMoveSpeed += val;
                break;

            }

        }

        foreach(var mod in mods)
        {
            
            if(mod.Action == ItemStatAction.Increase || mod.Action == ItemStatAction.Decrease) continue;
            float mult = mod.Action == ItemStatAction.Multiply ? mod.Value : 1 / mod.Value;

            switch(mod.Stat)
            {
                
                case StatType.Health:
                    finMaxHealth *= mult;
                break;
                case StatType.HealthRegen:
                    finHealthRegen *= mult;
                break;
                case StatType.Mana:
                    finMaxMana *= mult;
                break;
                case StatType.ManaRegen:
                    finManaRegen *= mult;
                break;
                case StatType.Armor:
                    finArmor *= mult;
                break;
                case StatType.AttackRange:
                    finAttackRange *= mult;
                break;
                case StatType.AttackSpeed:
                    finAttackSpeed *= mult;
                break;
                case StatType.Damage:
                    finDamage *= mult;
                break;
                case StatType.MoveSpeed:
                    finMoveSpeed *= mult;
                break;

            }

        }

        
        float healthDif = finMaxHealth - MaxHealth;
        float manaDif = finMaxMana - MaxMana;

        _maxHealth = finMaxHealth;
        _maxMana = finMaxMana;
        Health += healthDif;
        Mana += manaDif;
        Damage = finDamage;
        Armor = finArmor;
        HealthRegen = finHealthRegen;
        ManaRegen = finManaRegen;
        AttackRange = finAttackRange;
        Speed = finMoveSpeed;
        AttackSpeed = finAttackSpeed;

    }

    // INVENROTY TRANS
    public bool TryAddItem(ItemId item) => _inventory.TryAddItem(item);
    public bool TryRemoveItem(ItemId item) => _inventory.TryRemoveItem(item);
    public bool TryRemoveItem(byte slot) => _inventory.TryRemoveItem(slot);
    public bool TrySwapItems(byte from, byte to) => _inventory.TrySwapItems(from, to);

    public override void Die(EntityBase killer)
    {
        base.Die(killer);
    }

    public override void ChangeGold(float value, ItemStatAction action)
    {

        ChangeGold(value, action, 0);

    }

    /// <summary>
    /// Same as the base version plus where the money came from: the dead creep
    /// id for a kill reward, 0 for anything else. The client uses it to throw
    /// the coin burst from the corpse instead of the hero's feet.
    /// </summary>
    public void ChangeGold(float value, ItemStatAction action, ushort sourceId)
    {
        
        base.ChangeGold(value, action);
        
        OnGoldChanged?.Invoke(Gold, value, action, sourceId);

    }

    private void InventoryChanged()
    {
        
        RecalculateAllStats();
        S2C_InvetorySnapshotPacket pck = new() { ItemSlots = new ItemId[_inventory.Capacity]};

        for(int i = 0; i < _inventory.Capacity; i++)
        {
            
            var item = _inventory.GetItem(i);
            pck.ItemSlots[i] = item;

        }

        OnInventoryChanged?.Invoke(pck);


    }


}