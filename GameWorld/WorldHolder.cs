using Shared.Packets.UDP;
using System.Collections.Concurrent;
using System.Numerics;
using GameWorld.Commands;
using Shared.GameData.Entities;
using Shared.GameData.Entities.Classes;
using Shared.GameData.Units;
using Shared.GameData.Units.Property;
using Shared.Packets;
using Shared.Packets.PacketContent;
using System.Buffers;
using Entities;
using Interfaces;
using System.Diagnostics;
using GameWorld.Entities;
using GameWorld.Projectiles;
using Shared.GameData.Entities.Settings;
using GameWorld.Entities.Creeps;
using Shared.Packets.PacketContent.Items;
using Shared.GameData.Items;

namespace GameWorld;

public partial class WorldHolder : IWorldBroadcaster
{
    
    private readonly Dictionary<uint, ServerUnitEntity> _peerIdToUnit = new();
    private readonly Dictionary<ushort, EntityBase> _entityIdToUnit = new();
    private ushort _nextEntityId = 100; // 0-99 reserver for players
    private Thread? _gameThread;
    private ConcurrentQueue<NetworkCommand> _commandsQueue = new();
    private readonly ConcurrentQueue<PlayerJoinedCommand> _playerJoins = new();
    private readonly INetworkBroadcaster _broadcaster;
    private volatile bool _isRunning = false;

    // TICK VALUES ==========================================
    private const float FIXED_DELTA_TIME = 1f / 60f; // 0.01666.. Ms (simulation step)

    // A baseline is re-sent for an entity every 120 ticks (2 s) even when
    // nothing changed. UDP drops packets and the client silently ignores a
    // delta for an unknown id, so this is the safety net that heals a loss.
    private const uint BASELINE_RESEND_TICKS = 120;
    private readonly double dtTicks; // QPC step (like delta but in CPU value)
    private readonly double maxAcc; // QPC (max ticks clamp)
    private double _acc; // QPC (copilka)
    private long _prev; // QPC 
    private readonly Stopwatch _clock = new();
    private long _tick = 0;
    private volatile bool _gameEnd = false;


    // NETWORKING ==============================================

    private Dictionary<uint, PeerSnapshot> _peerIdToSnapshot = new();
    private readonly List<EntityBase> _activeEntities = new();
    private readonly List<EntityBase> _urgentEntities = new();
    private readonly List<EntityBase> _pendingRemoval = new();


    // PROJECTILES ============================
    private ProjectileManager _prjManager;
    // CREEPS =====================
    private float _goldTotalTime = 2.0f;
    private float _goldCurrentTime = 2.0f;
    private float _goldValue = 1.0f;

    private float _waveSpawnTime = 60;
    private float _currentWaveSpawnTime = 60.0f;



    public WorldHolder(INetworkBroadcaster broadcaster)
    {
        _broadcaster = broadcaster;
        dtTicks = Stopwatch.Frequency / 60.0;
        maxAcc = 5.0 * dtTicks;

        _prjManager = new ProjectileManager(1500, _entityIdToUnit);

        Execute();
    }

    private void Execute()
    {
        _clock.Start();

        SpawnTowers();
        SpawnThrones();
        SpawnCreepWave();

        _isRunning = true;
        _gameThread = new Thread(Update);
        _gameThread.IsBackground = true;
        _gameThread.Name = "World-Tick";
        _gameThread.Start();


    }

    /// <summary>
    /// Lobby handoff: entity id, team and hero were already chosen there, so
    /// the world only creates the unit and keeps the id counter ahead.
    /// </summary>
    public UnitEntity AddPlayer(uint peerId, ushort entityId, MatchTeam team, HeroId hero)
    {

        Vector3 spawnPos = team == MatchTeam.Dark ? MapConstants.DARK_SPAWN : MapConstants.LIGHT_SPAWN;

        ServerUnitEntity playerUnit = new ServerUnitEntity(entityId, spawnPos, team, hero);

        _peerIdToUnit[peerId] = playerUnit;
        _peerIdToSnapshot[peerId] = new PeerSnapshot
        {
            PeerId = peerId,
            Entity = playerUnit,
            Packet = S2C_WorldSnapshotPacket.Create()
        };

        RegisterEntity(playerUnit);

        SubscribePlayerEvents(playerUnit);

        if (entityId >= _nextEntityId) _nextEntityId = (ushort)(entityId + 1);
        return playerUnit;
    }

    private void Update()
    {
        _prev = _clock.ElapsedTicks;
        
        while(_isRunning)
        {

            long now = _clock.ElapsedTicks;
            _acc += now - _prev;
            _prev = now;

            if(_acc > maxAcc) _acc = maxAcc;

            while(_acc >= dtTicks)
            {
                Tick(FIXED_DELTA_TIME);
                _acc -= dtTicks;
            }

            double remaining = dtTicks - _acc;

            if (remaining > 0)
            {
                long deadline = _clock.ElapsedTicks + (long)remaining + 1;

                long sleepTicks = (long)remaining - Stopwatch.Frequency / 1000;
                if(sleepTicks > 0)
                {
                    int sleepMs = (int)(sleepTicks * 1000 / Stopwatch.Frequency);
                    if(sleepMs > 0 ) Thread.Sleep(sleepMs);
                }

                while(_clock.ElapsedTicks < deadline) 
                    Thread.SpinWait(50);
            }

        }

    }

    private void Tick(float deltaTime)
    {
        
        while(_playerJoins.TryDequeue(out PlayerJoinedCommand join))
        {
            UnitEntity joined = AddPlayer(join.PeerId, join.EntityId, join.Team, join.Hero);
            Console.WriteLine($"[World] Player joined: peer {join.PeerId}, entity {joined.EntityId}, team {joined.EntityTeam}, hero {joined.Hero}.");
        }

        while(_commandsQueue.TryDequeue(out var cmd))
        {
                
                switch(cmd.Type)
                {
                    case PacketTypes.C2S_ChatMessage:
                        HandleChat(cmd);
                    break;

                    case PacketTypes.C2S_MoveIntent:
                    {

                        if(cmd.PayloadLength == 0)
                        {
                            ArrayPool<byte>.Shared.Return(cmd.Payload);
                            break;
                        }

                        if(!_peerIdToUnit.TryGetValue(cmd.PeerId, out var unit))
                        {
                            Console.WriteLine($"[WorldHolder] PeerId:{cmd.PeerId} no existing units found.");
                            ArrayPool<byte>.Shared.Return(cmd.Payload);
                            continue;
                        }

                        C2S_MoveIntentPacket pck = default;
                        PacketTranslator.Read(cmd.Payload.AsSpan(2, cmd.PayloadLength - 2), ref pck);
                        ArrayPool<byte>.Shared.Return(cmd.Payload);

                        unit.SetMoveTarget(pck.X, pck.Z);

                    }
                    break;

                    case PacketTypes.C2S_AttackIntent:
                    {
                        
                        if(cmd.PayloadLength == 0)
                        {
                            ArrayPool<byte>.Shared.Return(cmd.Payload);
                            continue;
                        }

                        if (!_peerIdToUnit.TryGetValue(cmd.PeerId, out var attacker))
                        {
                            Console.WriteLine($"[WorldHolder] Attack : Can't find attack, Id:{cmd.PeerId}");
                            ArrayPool<byte>.Shared.Return(cmd.Payload);
                            continue;
                        }

                        C2S_AttackIntentPacket pck = default;
                        PacketTranslator.Read(cmd.Payload.AsSpan(2, cmd.PayloadLength - 2), ref pck);
                        ArrayPool<byte>.Shared.Return(cmd.Payload);

                        if(!_entityIdToUnit.TryGetValue(pck.TargetEntityId, out var target))
                        {
                            Console.WriteLine($"[WorldHolder] Attack : Can't find attack, Id:{pck.TargetEntityId}");
                            continue;
                        }

                        if(attacker.CurrentState == EntityStates.Dead || target.CurrentState == EntityStates.Dead) continue;
                        if(attacker.EntityTeam == target.EntityTeam) continue;
                        if(attacker == target) continue;

                        attacker.SetAttackTarget(target);

                    }
                    break;

                    case PacketTypes.C2S_BuyItemRequest:
                    {
                        
                        if(cmd.PayloadLength == 0)
                        {
                            ArrayPool<byte>.Shared.Return(cmd.Payload);
                            continue;
                        }

                        if (!_peerIdToUnit.TryGetValue(cmd.PeerId, out var player))
                        {
                            Console.WriteLine($"[WorldHolder] Shop : Can't find Player. PeerId:{cmd.PeerId}");
                            ArrayPool<byte>.Shared.Return(cmd.Payload);
                            continue;
                        }

                        C2S_BuyItemRequestPacket pck = default;
                        PacketTranslator.Read(cmd.Payload.AsSpan(2, cmd.PayloadLength -2), ref pck);
                        ArrayPool<byte>.Shared.Return(cmd.Payload);

                        if(!ItemsLibrary.TryGetItem(pck.Item, out var itemData))
                        {
                            Console.WriteLine($"[Shop] Can't find item with id:{(ushort)pck.Item}");
                            continue;
                        }

                        if((player.Gold + 0.1f) < itemData.Cost)
                        {
                            Console.WriteLine($"[Shop] PeerId:{cmd.PeerId} not enought gold! Need:{itemData.Cost} gold.");
                            continue;
                        }

                        if(!player.TryAddItem(pck.Item))
                        {
                            
                            Console.WriteLine($"[Shop] PeerId:{cmd.PeerId} inventory is full. ");
                            continue;

                        }

                        player.ChangeGold(itemData.Cost, ItemStatAction.Decrease);

                    }
                    break;

                    case PacketTypes.C2S_ItemSwapRequest:
                    {
                        
                        if(cmd.PayloadLength < 4)
                        {
                            ArrayPool<byte>.Shared.Return(cmd.Payload);
                            continue;
                        }

                        if (!_peerIdToUnit.TryGetValue(cmd.PeerId, out var player))
                        {
                            Console.WriteLine($"[WorldHolder] Shop : Can't find Player. PeerId:{cmd.PeerId}");
                            ArrayPool<byte>.Shared.Return(cmd.Payload);
                            continue;
                        }

                        C2S_ItemSwapRequestPacket pck = default;
                        PacketTranslator.Read(cmd.Payload.AsSpan(2, cmd.PayloadLength - 2), ref pck);
                        ArrayPool<byte>.Shared.Return(cmd.Payload);

                        player.TrySwapItems(pck.From, pck.To);
                        player.ResendInventory();

                    }
                    break;

                    default:
                        Console.WriteLine($"[World] Unhandled cmd: {cmd.Type}");
                        if(cmd.Payload is not null) ArrayPool<byte>.Shared.Return(cmd.Payload);
                    break;

                }

        }

        // NOT UPDATING WORLD IF GAME ENDS BUT CONTINUE ACCEPTING PACKETS FROM PLAYERS
        // (for chat, or smth in future. can be changed by fixing subc to ServerThroneEntity.OnDie()) 
        // - line 666
        if(_gameEnd) return; 


        if(_pendingRemoval.Count > 0)
        {
            
            foreach(var dead in _pendingRemoval)
            {
                _activeEntities.Remove(dead);
                _entityIdToUnit.Remove(dead.EntityId);
                _urgentEntities.Remove(dead);
            }
            _pendingRemoval.Clear();

        }

        if(_urgentEntities.Count > 0)
        {
            BuildBaselineSnapshot(urgentSnap: true);

            foreach(var pair in _peerIdToSnapshot)
            {
                if (pair.Value.Packet.Count > 0)
                {
                    _broadcaster.SendToPeer(pair.Key, ref pair.Value.Packet);
                }
            }
            _urgentEntities.Clear();
        }

        for(int i = 0; i < _activeEntities.Count; i++)
        {
            _activeEntities[i].Update(FIXED_DELTA_TIME);
        }

        _prjManager.Update(deltaTime);

        _currentWaveSpawnTime -= deltaTime;
        if(_currentWaveSpawnTime <= 0)
        {
            SpawnCreepWave();
            _currentWaveSpawnTime = _waveSpawnTime;
        }

        _goldCurrentTime -= deltaTime;
        if(_goldCurrentTime <= 0)
        {
            
            foreach(var player in _peerIdToUnit.Values)
            {
                
                player.ChangeGold(_goldValue, ItemStatAction.Increase);
                _goldCurrentTime = _goldTotalTime;

            }

        }

        _tick++;

        if(_peerIdToUnit.Count > 0 && _broadcaster.HasPeers())
        {
            BuildDeltaSnapshot();
            foreach(var pair in _peerIdToSnapshot)
            {
                if (pair.Value.Packet.Count > 0)
                {
                    _broadcaster.SendToPeer(pair.Key, ref pair.Value.Packet);
                }
            }
        }

        if(_peerIdToUnit.Count > 0 && _broadcaster.HasPeers())
        {

            BuildBaselineSnapshot();
            foreach(var pair in _peerIdToSnapshot)
            {
                if (pair.Value.Packet.Count > 0)
                {
                    //Console.WriteLine($"[Baseline] tick {_tick} peer {pair.Key} entries {pair.Value.Packet.Count}");
                    _broadcaster.SendToPeer(pair.Key, ref pair.Value.Packet);
                }
            }
        }


    }

    /// <summary>
    /// Avoid race conditions.
    /// Added command from server thread to world.
    /// </summary>
    /// <param name="command"></param>
    public void EnqueueCommand(NetworkCommand command) => _commandsQueue.Enqueue(command);

    public void EnqueuePlayerJoined(PlayerJoinedCommand command) => _playerJoins.Enqueue(command);

    // Chat history, keyed by simulation tick. Kept on the world thread: no
    // validation beyond the packet length, exactly as the design says.
    private const int ChatHistoryLimit = 200;
    private readonly List<ChatMessageRecord> _chatHistory = new();

    private void HandleChat(NetworkCommand cmd)
    {
        if (cmd.Payload is null) return;

        try
        {
            C2S_ChatMessagePacket incoming = default;
            PacketTranslator.Read(cmd.Payload.AsSpan(2, cmd.PayloadLength - 2), ref incoming);

            string text = incoming.GetText();
            if (text.Length == 0) return;

            ChatMessageRecord record = new((uint)_tick, cmd.PeerId, text);
            _chatHistory.Add(record);

            if (_chatHistory.Count > ChatHistoryLimit) _chatHistory.RemoveAt(0);

            S2C_ChatMessagePacket outbound = S2C_ChatMessagePacket.FromRecord(record);
            _broadcaster.SendToAllPeers(ref outbound);

            Console.WriteLine($"[Chat] tick {record.Tick} peer {record.SenderId}: {text}");
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(cmd.Payload);
        }
    }

    private void BuildBaselineSnapshot(bool urgentSnap = false)
    {
    
        foreach(var pair in _peerIdToSnapshot)
        {
            var snap = pair.Value;
            snap.Packet.Count = 0;
            snap.WriteIndex = 0;
        }


        var usedList = urgentSnap ? _urgentEntities : _activeEntities;

    
        foreach(var pair in _peerIdToSnapshot)
        {
            var snap = pair.Value;
            snap.Packet.Type = StateType.Baseline;
            snap.Packet.Tick = (uint)_tick;

            float sendRadius = snap.Entity.FieldOfView * AoIParams.SERVER_FOV_MULTIPLAYER;
            float sendRadiusSq = sendRadius * sendRadius;

            for(int i = 0; i < usedList.Count; i++)
            {
                var entity = usedList[i];


            if(snap.WriteIndex >= S2C_WorldSnapshotPacket.MAX_BASELINE) break;


            if(entity.CurrentState == EntityStates.Dead)
            {
                snap.SentTicks.Remove(entity.EntityId);
                continue;
            }


            bool isAlly = entity.EntityTeam == snap.Entity.EntityTeam;
            bool inRange = Vector3.DistanceSquared(snap.Entity.Position, entity.Position) <= sendRadiusSq;


            if (!isAlly && !inRange)
            {
                snap.SentTicks.Remove(entity.EntityId);
                continue;
            }


            if(snap.SentTicks.TryGetValue(entity.EntityId, out uint sentTick) && _tick - sentTick < BASELINE_RESEND_TICKS)
            {
                continue;
            }


            ref var b = ref snap.Packet.Baselines[snap.WriteIndex];
            b.Id = entity.EntityId;
            b.AttackTime = entity.BasicAttackTime;
            b.AttackRange = entity.AttackRange;
            b.Damage = entity.Damage;
            b.Hero = entity.Hero;
            b.MaxHealth = entity.MaxHealth;
            b.MaxMana = entity.MaxMana;
            b.Radius = entity.Radius;
            b.Speed = entity.Speed;
            b.Team = entity.EntityTeam;

            snap.WriteIndex++;
            snap.SentTicks[entity.EntityId] = (uint)_tick;
        }
        snap.Packet.Count = snap.WriteIndex;
    }
}

    private void BuildDeltaSnapshot()
    {
    
        foreach(var pair in _peerIdToSnapshot)
        {
            pair.Value.Packet.Count = 0;
            pair.Value.WriteIndex = 0;
        }


        foreach(var pair in _peerIdToSnapshot)
        {
            var snap = pair.Value;
            snap.Packet.Type = StateType.Delta;
            snap.Packet.Tick = (uint)_tick;

            float sendRadius = snap.Entity.FieldOfView * AoIParams.SERVER_FOV_MULTIPLAYER;
            float sendRadiusSq = sendRadius * sendRadius;

            for(int i = 0; i < _activeEntities.Count; i++)
            {
                var entity = _activeEntities[i];

            
            if(snap.WriteIndex >= S2C_WorldSnapshotPacket.MAX_ENTITIES) break;

            
            bool isAlly = entity.EntityTeam == snap.Entity.EntityTeam;
            bool inRange = Vector3.DistanceSquared(snap.Entity.Position, entity.Position) <= sendRadiusSq;

            if (!isAlly && !inRange) continue;

            ref var d = ref snap.Packet.Deltas[snap.WriteIndex];
            d.Id = entity.EntityId;
            d.X = entity.Position.X;
            d.Z = entity.Position.Z;
            d.Facing = entity.Rotation;
            d.Health = entity.Health;
            d.Mana = entity.Mana;
            d.Flags = entity.CurrentState == EntityStates.Dead ? EntityFlags.Dead : EntityFlags.None;
            d.State = entity.CurrentState;

            snap.WriteIndex++;
        }
        
        snap.Packet.Count = snap.WriteIndex;
    }
}
    private void SubscribePlayerEvents(ServerUnitEntity unit)
    {
        TryGetPeerOfEntity(unit, out var peerId);
        
        unit.OnRangeAttackCommited += (prj) =>
        {
            if(_prjManager.TrySpawn(prj, out var fullPrj))
            {
                S2C_SpawnProjectilePacket pck = new()
                {
                    CasterId = fullPrj.Caster.EntityId,
                    TargetId = fullPrj.TargetId,
                    Speed = fullPrj.Speed,
                    Damage = fullPrj.Damage,
                    ProjectileId = fullPrj.ProjectileId
                };
                _broadcaster.SendToAllPeers(ref pck);
            }
        };

        unit.OnGoldChanged += (total, delta, action, sourceId) =>
        {
            S2C_GoldUpdatePacket pck = new()
            {
                TotalGold = total,
                DeltaGold = delta,
                Action = action,
                SourceId = sourceId
            };
            
            _broadcaster.SendToPeer(peerId, ref pck);

        };

        unit.OnInventoryChanged += (pck) =>
        {
            _broadcaster.SendToPeer(peerId, ref pck);  
        };

        unit.OnDie += (killer) =>
        {
            GiveKillReward(killer, unit.GoldReward);
        };

    }

    private void SubcribeBuildingEvents(ServerBuildingEntity tower)
    {
        
        tower.OnAttackCommited += (prj) =>
        {
            if(_prjManager.TrySpawn(prj, out var fullPrj))
            {
                S2C_SpawnProjectilePacket pck = new()
                {
                    CasterId = fullPrj.Caster.EntityId,
                    TargetId = fullPrj.TargetId,
                    Speed = fullPrj.Speed,
                    Damage = fullPrj.Damage,
                    ProjectileId = fullPrj.ProjectileId
                };
                _broadcaster.SendToAllPeers(ref pck);
            }
        };

    }

    private void SubcribeCreepEvents(ServerLineCreepEntity creep)
    {
        creep.OnRangeAttackCommited += (prj) =>
        {
           if(_prjManager.TrySpawn(prj, out var fullPrj))
            {
                S2C_SpawnProjectilePacket pck = new()
                {
                    CasterId = fullPrj.Caster.EntityId,
                    TargetId = fullPrj.TargetId,
                    Speed = fullPrj.Speed,
                    Damage = fullPrj.Damage,
                    ProjectileId = fullPrj.ProjectileId
                };
                _broadcaster.SendToAllPeers(ref pck);
            }
        };

    }

    private void SubcribeThroneEvent(ServerThroneEntity throne)
    {
        throne.OnDie += (killer) =>
        {
            _gameEnd = true;
        };
    }

    private EntityBase? FindClosesEnemy(Vector3 pos, float range, MatchTeam myTeam)
    {
        
        EntityBase closest = null!;
        float minDistSq = range * range;

        foreach(var unit in _entityIdToUnit.Values)
        {
            
            if(unit.EntityTeam == myTeam || unit.CurrentState == EntityStates.Dead) continue;

            float distSq = Vector3.DistanceSquared(pos, unit.Position);
            if(distSq < minDistSq)
            {
                minDistSq = distSq;
                closest = unit;
            }

        }
        return closest;

    }

    private void RegisterEntity(EntityBase entity)
    {
        
        _entityIdToUnit.Add(entity.EntityId, entity);
        _activeEntities.Add(entity);
        _urgentEntities.Add(entity);

        
        entity.OnDamagedTaked += HandleDamage;

    }
    private void RegisterEntity(EntityBase entity, EntityBase entity2)
    {
        
        RegisterEntity(entity);
        RegisterEntity(entity2);

    }
    private void RegisterEntity(EntityBase entity, EntityBase entity2, EntityBase entity3)
    {
        
        RegisterEntity(entity);
        RegisterEntity(entity2);
        RegisterEntity(entity3);

    }

    private void HandleDamage(EntityBase entity, float damage, DamageTypes dmgType, EntityBase attacker)
    {
        S2C_DamageNumberPacket pck = new()
        {
            VictimId = entity.EntityId,
            Amount = damage,
            DmgType = dmgType
        };
        
        if(TryGetPeerOfEntity(entity, out var victimPeer))
        {
            _broadcaster.SendToPeer(victimPeer, ref pck);
        }
        if(TryGetPeerOfEntity(attacker, out var attackerPeer))
        {
            _broadcaster.SendToPeer(attackerPeer, ref pck);
        }


    }

    

    private bool TryGetPeerOfEntity(EntityBase entity, out uint peerId)
    {
        
        foreach(var pair in _peerIdToUnit)
        {
            if(!ReferenceEquals(pair.Value, entity)) continue;

            peerId = pair.Key;
            return true;
        }

        peerId = 0;
        return false;

    }

    /// <summary>
    /// Delete entity on the next tick.
    /// </summary>
    /// <param name="entity">Deleatable entity</param>
    private void UnregisterEntity(EntityBase entity)
    {
        _pendingRemoval.Add(entity);
    }

    public void GiveKillReward(EntityBase killer, int amount, ushort sourceId = 0)
    {

        if(killer is null) return;
        if(killer is ServerLineCreepEntity || killer is ServerBuildingEntity) return;

        // Only a player has a wallet and a peer to tell about it.
        if(killer is ServerUnitEntity unit)
        {
            unit.ChangeGold(amount, ItemStatAction.Increase, sourceId);
            return;
        }

        killer.ChangeGold(amount, ItemStatAction.Increase);

    }

    public void Stop()
    {
        _isRunning = false;
        _gameThread?.Join();
    }

}