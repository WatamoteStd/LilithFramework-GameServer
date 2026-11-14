using Shared.Packets.UDP;
using System.Collections.Concurrent;
using System.Numerics;
using System.Threading.Channels;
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

namespace GameWorld;

public class WorldHolder : IWorldBroadcaster
{
    
    private readonly Dictionary<uint, ServerUnitEntity> _peerIdToUnit = new();
    private readonly Dictionary<ushort, ServerUnitEntity> _entityIdToUnit = new();
    private ushort _nextEntityId = 1;
    private Thread? _gameThread;
    private ConcurrentQueue<NetworkCommand> _commandsQueue = new();
    private readonly ConcurrentQueue<PlayerJoinedCommand> _playerJoins = new();
    private readonly INetworkBroadcaster _broadcaster;
    private volatile bool _isRunning = false;

    // TICK VALUES ==========================================
    private const float FIXED_DELTA_TIME = 1f / 60f; // 0.01666.. Ms (simulation step)
    private readonly double dtTicks; // QPC step (like delta but in CPU value)
    private readonly double maxAcc; // QPC (max ticks clamp)
    private double _acc; // QPC (copilka)
    private long _prev; // QPC 
    private readonly Stopwatch _clock = new();
    private long _tick = 0; 


    // NETWORKING ==============================================

    private S2C_WorldSnapshotPacket _snapshot = S2C_WorldSnapshotPacket.Create();

    // PROJECTILES ============================
    private ProjectileManager _prjManager;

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
        ServerUnitEntity playerUnit = new ServerUnitEntity(peerId, entityId, new Vector3(0, 1, 0), team, hero);
        _peerIdToUnit[peerId] = playerUnit;
        _entityIdToUnit[playerUnit.EntityId] = playerUnit;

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

                    default:
                        Console.WriteLine($"[World] Unhandled cmd: {cmd.Type}");
                        if(cmd.Payload is not null) ArrayPool<byte>.Shared.Return(cmd.Payload);
                    break;

                }

        }

        foreach(var pair in _peerIdToUnit)
        {
            
            var entity = pair.Value;
            entity.Update(FIXED_DELTA_TIME);

        }

        _prjManager.Update(deltaTime);

        _tick++;

        if(_peerIdToUnit.Count > 0 && _broadcaster.HasPeers())
        {
            BuildDeltaSnapshot();
            _broadcaster.SendToAllPeers(ref _snapshot);
        }

        if(_peerIdToUnit.Count > 0 && _broadcaster.HasPeers() && _tick % 60 == 0)
        {
            BuildBaselineSnapshot();
            _broadcaster.SendToAllPeers(ref _snapshot);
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



    // WORLD HOLDER => NETWORK WORLD =============================
    private void BuildBaselineSnapshot()
    {
        
        _snapshot.Type = StateType.Baseline;
        _snapshot.Tick = (uint)_tick;

        byte index = 0;

        foreach(var e in _peerIdToUnit.Values)
        {
            
            if (index >= S2C_WorldSnapshotPacket.MAX_ENTITIES) break;

            ref var b = ref _snapshot.Baselines[index];

            b.Id = e.EntityId;
            b.Hero = e.Hero;
            b.Team = e.EntityTeam;
            b.MaxHealth = e.MaxHealth;
            b.MaxMana = e.MaxMana;
            b.Speed = e.Speed;
            b.Radius = e.Radius;
            b.Damage = e.Damage;
            b.AttackTime = e.BasicAttackTime;
            b.AttackRange = e.AttackRange;

            index++;

        }

        _snapshot.Count = index;

    }

    private void BuildDeltaSnapshot()
    {
        
        _snapshot.Type = StateType.Delta;
        _snapshot.Tick = (uint)_tick;

        byte index = 0;

        foreach(var e in _peerIdToUnit.Values)
        {
            
            if(index >= S2C_WorldSnapshotPacket.MAX_ENTITIES) break;

            ref var d = ref _snapshot.Deltas[index];

            d.Id = e.EntityId;
            d.X = e.Position.X;
            d.Z = e.Position.Z;
            d.Facing = e.Rotation;
            d.Health = e.Health;
            d.Mana = e.Mana;
            d.Flags = e.CurrentState == EntityStates.Dead ? EntityFlags.Dead : EntityFlags.None;
            d.State = e.CurrentState;

            index++;

        }
        _snapshot.Count = index;

    }

    private void SubscribePlayerEvents(ServerUnitEntity unit)
    {
        
        unit.OnRangeAttackCommited += (prj) =>
        {
            if(_prjManager.TrySpawn(prj, out var fullPrj))
            {
                S2C_SpawnProjectilePacket pck = new()
                {
                    CasterId = fullPrj.CasterId,
                    TargetId = fullPrj.TargetId,
                    Speed = fullPrj.Speed,
                    Damage = fullPrj.Damage,
                    ProjectileId = fullPrj.ProjectileId
                };
                _broadcaster.SendToAllPeers(ref pck);
            }
        };

    }

    public void Stop()
    {
        _isRunning = false;
        _gameThread?.Join();
    }

}