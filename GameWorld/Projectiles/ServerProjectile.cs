
using Shared.GameData.Entities.Classes;

namespace GameWorld.Projectiles;

public struct ServerProjectile
{
    
    public ushort ProjectileId;
    public EntityBase Caster;
    public ushort TargetId;
    public float PositionX;
    public float PositionZ;
    public float Speed;
    public float Damage;
    public float Radius;
    public bool IsActive;


}