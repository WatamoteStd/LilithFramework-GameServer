using Shared.GameData.Units.Property;
using GameWorld.Entities;
using System.Numerics;
using Shared.GameData.Entities.Classes;

namespace GameWorld.Projectiles;

public class ProjectileManager
{

    private ServerProjectile[] _prjArray;
    private IReadOnlyDictionary<ushort, EntityBase> _entities;
    public ushort Count {get; private set;} = 0;
    private ushort _nextId = 1;
    private ushort _limit;

    public ProjectileManager(ushort maxProjectiles, IReadOnlyDictionary<ushort, EntityBase> entitiesArray)
    {
        _limit = maxProjectiles;
        _prjArray = new ServerProjectile[maxProjectiles];
        _entities = entitiesArray;
    }

    public void Update(float deltaTime)
    {
        
        for(int i = 0; i < Count; i++)
        {
            ref var prj = ref _prjArray[i];

            if(!prj.IsActive)
            {
                prj = _prjArray[Count - 1];
                Count--;
                i--;
                continue;
            }

            if(!_entities.TryGetValue(prj.TargetId, out var target) || target.CurrentState == EntityStates.Dead)
            {
                prj.IsActive = false;
                i--;
                continue;
            }
            if(target is null || target.CurrentState == EntityStates.Dead)
            {
                prj.IsActive = false;
                i--;
                continue;
            }

            float dx = target.Position.X - prj.PositionX;
            float dz = target.Position.Z - prj.PositionZ;
            float distSquared = (dx * dx) + (dz * dz);

            float rad = target.Radius + prj.Radius;
            float radSquared = rad * rad;


            if(distSquared <= radSquared)
            {
                
                target.TakeDamage(prj.Damage, DamageTypes.Physsical, prj.Caster);
                prj.IsActive = false;
                i--;
                continue;

            }

            float step = prj.Speed * deltaTime;
            float stepSquared = step * step;

            if(stepSquared >= distSquared)
            {
                
                target.TakeDamage(prj.Damage, DamageTypes.Physsical, prj.Caster);
                prj.IsActive = false;
                i--;
                continue;

            }

            float dist = MathF.Sqrt(distSquared);
            float scale = step / dist;
            prj.PositionX += dx * scale;
            prj.PositionZ += dz * scale;

        }

    }

    public bool TrySpawn(ServerProjectile projectile, out ServerProjectile newPrj)
    {
        newPrj = default;
        if(Count >= _limit) return false;

        projectile.IsActive = true;
        projectile.ProjectileId = _nextId++;
        
        _prjArray[Count] = projectile;
        Count++;

        newPrj = projectile;

        return true;

    }
    
}