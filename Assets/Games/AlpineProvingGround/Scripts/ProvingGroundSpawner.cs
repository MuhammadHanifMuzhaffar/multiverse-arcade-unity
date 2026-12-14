using System;
using System.Collections.Generic;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Mengorkestrasi spawn gelombang rintangan, decal telegraf 0,8 dtk, pickup di lajur aman,
    /// Clear Surge beacon melengkung, evaluasi near-miss, serta recycle ke PoolManager.
    /// </summary>
    public class ProvingGroundSpawner : MonoBehaviour
    {
        [SerializeField] private AlpineProvingGroundManager manager;
        [SerializeField] private AeroSledController player;
        [SerializeField] private PoolManager poolManager;

        [Header("Geometri & Cadence")]
        [SerializeField] private float spawnZ = 72f;
        [SerializeField] private float laneSpacing = 3.0f;
        [SerializeField] private float warmupSeconds = 0.6f;
        [SerializeField] private float beaconSpawnIntervalSeconds = 4.5f;
        [SerializeField] private float shieldSpawnIntervalSeconds = 26f;

        private readonly List<ObstacleBase> activeObstacles = new List<ObstacleBase>(64);
        private readonly List<TelemetryBeaconPickup> activeBeacons = new List<TelemetryBeaconPickup>(32);
        private readonly List<AeroDeflectorPickup> activeShields = new List<AeroDeflectorPickup>(8);

        private ClearSurgeController subscribedSurge;
        private Action<BallastCrateObstacle> onCrateLandedHandler;
        private float spawnTimer;
        private float warmupElapsed;
        private float beaconTimer;
        private float shieldTimer;

        public int ActiveObstacleCount => activeObstacles.Count;
        public int ActiveBeaconCount => activeBeacons.Count;
        public int ActiveShieldCount => activeShields.Count;

        private void Awake()
        {
            onCrateLandedHandler = HandleCrateLanded;
        }

        private void OnDestroy()
        {
            DetachAllCrateHandlers();
            UnsubscribeSurge();
        }

        public void Configure(
            AlpineProvingGroundManager targetManager,
            AeroSledController targetPlayer,
            PoolManager targetPool)
        {
            manager = targetManager;
            player = targetPlayer;
            poolManager = targetPool;
            SubscribeSurge();
        }

        public void ResetSpawner()
        {
            if (onCrateLandedHandler == null)
            {
                onCrateLandedHandler = HandleCrateLanded;
            }

            DetachAllCrateHandlers();
            SubscribeSurge();

            if (poolManager != null)
            {
                poolManager.ReturnAllActive();
            }

            activeObstacles.Clear();
            activeBeacons.Clear();
            activeShields.Clear();

            spawnTimer = 0f;
            warmupElapsed = 0f;
            beaconTimer = beaconSpawnIntervalSeconds * 0.5f;
            shieldTimer = shieldSpawnIntervalSeconds;
        }

        public void TickSpawner(float dt)
        {
            if (manager == null || dt <= 0f) return;

            float trackSpeed = manager.CurrentSpeed;
            TickActiveObstacles(dt, trackSpeed);
            TickActiveBeacons(dt, trackSpeed);
            TickActiveShields(dt, trackSpeed);

            if (warmupElapsed < warmupSeconds)
            {
                warmupElapsed += dt;
                return;
            }

            if (manager.ClearSurge != null && manager.ClearSurge.IsSurgeActive)
            {
                // Fase Clear Surge: 0 rintangan, hanya beacon melengkung via event OnSurgeBeaconDue.
                return;
            }

            spawnTimer -= dt;
            beaconTimer -= dt;
            shieldTimer -= dt;

            if (spawnTimer <= 0f)
            {
                float switchDuration = player != null
                    ? player.SwitchDuration
                    : ObstaclePatternGenerator.DefaultSwitchDuration;

                ObstacleWaveSpec wave = manager.PatternGenerator.NextWave(
                    manager.DistanceMeters,
                    isClearSurgeActive: false,
                    switchDuration: switchDuration);

                SpawnWave(in wave);
                spawnTimer = wave.SpawnIntervalSeconds;

                if (shieldTimer <= 0f)
                {
                    SpawnShield(wave.GuaranteedSafeLane, spawnZ + 6f);
                    shieldTimer = shieldSpawnIntervalSeconds;
                }
                else if (beaconTimer <= 0f || wave.SuggestedPickupLane >= 0)
                {
                    int pickupLane = wave.SuggestedPickupLane >= 0
                        ? wave.SuggestedPickupLane
                        : wave.GuaranteedSafeLane;
                    SpawnBeacon(pickupLane, spawnZ + 6f);
                    beaconTimer = beaconSpawnIntervalSeconds;
                }
            }
        }

        private void SpawnWave(in ObstacleWaveSpec wave)
        {
            if (poolManager == null) return;

            if (wave.HasBlastGate)
            {
                GameObject gateGo = poolManager.Spawn(
                    PoolKey.HydraulicBlastGate,
                    new Vector3(0f, 1.0f, spawnZ),
                    Quaternion.identity);

                if (gateGo != null && gateGo.TryGetComponent(out HydraulicBlastGateObstacle gate))
                {
                    gate.Configure(wave.BlastGateStartLane, wave.BlastGateSpan, laneSpacing);
                    activeObstacles.Add(gate);
                }
            }

            if (wave.HasSweeper)
            {
                GameObject sweeperGo = poolManager.Spawn(
                    PoolKey.MotorizedRailSweeper,
                    new Vector3(0f, 0.8f, spawnZ),
                    Quaternion.identity);

                if (sweeperGo != null && sweeperGo.TryGetComponent(out MotorizedRailSweeperObstacle sweeper))
                {
                    sweeper.Configure(
                        wave.SweeperLaneA,
                        wave.SweeperLaneB,
                        laneSpacing,
                        wave.SweeperFrequency,
                        wave.SweeperInitialPhase);
                    activeObstacles.Add(sweeper);
                }
            }

            for (int lane = 0; lane < ObstaclePatternGenerator.LaneCount; lane++)
            {
                if (wave.GetLaneKind(lane) != ObstacleKind.BallastCrate) continue;

                float laneX = ObstacleBase.LaneToWorldX(lane, laneSpacing);
                GroundDecalTelegraph decal = null;

                GameObject decalGo = poolManager.Spawn(
                    PoolKey.GroundDecal,
                    new Vector3(laneX, GroundDecalTelegraph.DecalHeightY, spawnZ),
                    Quaternion.identity);

                if (decalGo != null)
                {
                    decalGo.TryGetComponent(out decal);
                }

                GameObject crateGo = poolManager.Spawn(
                    PoolKey.BallastCrate,
                    new Vector3(laneX, 16f, spawnZ),
                    Quaternion.identity);

                if (crateGo != null && crateGo.TryGetComponent(out BallastCrateObstacle crate))
                {
                    if (onCrateLandedHandler == null)
                    {
                        onCrateLandedHandler = HandleCrateLanded;
                    }

                    crate.Configure(lane, laneSpacing, decal, poolManager);
                    crate.OnLanded -= onCrateLandedHandler;
                    crate.OnLanded += onCrateLandedHandler;
                    activeObstacles.Add(crate);
                }
                else if (decalGo != null)
                {
                    poolManager.Return(PoolKey.GroundDecal, decalGo);
                }
            }
        }

        private void HandleSurgeBeaconDue(int lane)
        {
            SpawnBeacon(lane, spawnZ);
        }

        private void SpawnBeacon(int lane, float zPos)
        {
            if (poolManager == null) return;

            GameObject go = poolManager.Spawn(
                PoolKey.TelemetryBeacon,
                new Vector3(ObstacleBase.LaneToWorldX(lane, laneSpacing), 0.7f, zPos),
                Quaternion.identity);

            if (go != null && go.TryGetComponent(out TelemetryBeaconPickup beacon))
            {
                beacon.Configure(lane, laneSpacing);
                activeBeacons.Add(beacon);
            }
        }

        private void SpawnShield(int lane, float zPos)
        {
            if (poolManager == null) return;

            GameObject go = poolManager.Spawn(
                PoolKey.AeroDeflectorPickup,
                new Vector3(ObstacleBase.LaneToWorldX(lane, laneSpacing), 0.75f, zPos),
                Quaternion.identity);

            if (go != null && go.TryGetComponent(out AeroDeflectorPickup shield))
            {
                shield.Configure(lane, laneSpacing);
                activeShields.Add(shield);
            }
        }

        private void TickActiveObstacles(float dt, float trackSpeed)
        {
            for (int i = activeObstacles.Count - 1; i >= 0; i--)
            {
                ObstacleBase obstacle = activeObstacles[i];
                if (obstacle == null)
                {
                    activeObstacles.RemoveAt(i);
                    continue;
                }

                if (obstacle.WasDeactivatedByShield || !obstacle.gameObject.activeSelf)
                {
                    ReturnObstacle(obstacle);
                    activeObstacles.RemoveAt(i);
                    continue;
                }

                obstacle.TickObstacle(dt, trackSpeed);

                if (player != null)
                {
                    player.EvaluateNearMiss(obstacle);
                }

                if (obstacle.ShouldDespawn())
                {
                    ReturnObstacle(obstacle);
                    activeObstacles.RemoveAt(i);
                }
            }
        }

        private void TickActiveBeacons(float dt, float trackSpeed)
        {
            for (int i = activeBeacons.Count - 1; i >= 0; i--)
            {
                TelemetryBeaconPickup beacon = activeBeacons[i];
                if (beacon == null)
                {
                    activeBeacons.RemoveAt(i);
                    continue;
                }

                if (beacon.IsCollected || !beacon.gameObject.activeSelf)
                {
                    ReturnPooled(PoolKey.TelemetryBeacon, beacon.gameObject);
                    activeBeacons.RemoveAt(i);
                    continue;
                }

                beacon.TickPickup(dt, trackSpeed);

                if (beacon.ShouldDespawn())
                {
                    ReturnPooled(PoolKey.TelemetryBeacon, beacon.gameObject);
                    activeBeacons.RemoveAt(i);
                }
            }
        }

        private void TickActiveShields(float dt, float trackSpeed)
        {
            for (int i = activeShields.Count - 1; i >= 0; i--)
            {
                AeroDeflectorPickup shield = activeShields[i];
                if (shield == null)
                {
                    activeShields.RemoveAt(i);
                    continue;
                }

                if (shield.IsCollected || !shield.gameObject.activeSelf)
                {
                    ReturnPooled(PoolKey.AeroDeflectorPickup, shield.gameObject);
                    activeShields.RemoveAt(i);
                    continue;
                }

                shield.TickPickup(dt, trackSpeed);

                if (shield.ShouldDespawn())
                {
                    ReturnPooled(PoolKey.AeroDeflectorPickup, shield.gameObject);
                    activeShields.RemoveAt(i);
                }
            }
        }

        private void ReturnObstacle(ObstacleBase obstacle)
        {
            if (obstacle is BallastCrateObstacle crate && onCrateLandedHandler != null)
            {
                crate.OnLanded -= onCrateLandedHandler;
            }

            if (poolManager != null)
            {
                poolManager.Return(obstacle.PoolKey, obstacle.gameObject);
            }
            else
            {
                obstacle.gameObject.SetActive(false);
            }
        }

        private void HandleCrateLanded(BallastCrateObstacle crate)
        {
            if (manager != null)
            {
                manager.NotifyImpactFeedback(ImpactFeedbackKind.CrateLanded);
            }
        }

        private void DetachAllCrateHandlers()
        {
            if (onCrateLandedHandler == null) return;

            for (int i = 0; i < activeObstacles.Count; i++)
            {
                if (activeObstacles[i] is BallastCrateObstacle crate)
                {
                    crate.OnLanded -= onCrateLandedHandler;
                }
            }
        }

        private void ReturnPooled(PoolKey key, GameObject go)
        {
            if (poolManager != null)
            {
                poolManager.Return(key, go);
            }
            else if (go != null)
            {
                go.SetActive(false);
            }
        }

        private void SubscribeSurge()
        {
            ClearSurgeController surge = manager != null ? manager.ClearSurge : null;
            if (subscribedSurge == surge) return;

            UnsubscribeSurge();
            subscribedSurge = surge;
            if (subscribedSurge != null)
            {
                subscribedSurge.OnSurgeBeaconDue += HandleSurgeBeaconDue;
            }
        }

        private void UnsubscribeSurge()
        {
            if (subscribedSurge == null) return;

            subscribedSurge.OnSurgeBeaconDue -= HandleSurgeBeaconDue;
            subscribedSurge = null;
        }
    }
}
