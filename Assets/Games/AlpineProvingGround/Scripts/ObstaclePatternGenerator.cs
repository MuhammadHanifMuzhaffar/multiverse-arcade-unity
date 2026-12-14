using System;

namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Generator gelombang rintangan deterministik tanpa alokasi heap per panggilan.
    /// Menjamin minimal 1 lajur aman yang dapat dijangkau tanpa Phase Dash di semua tier.
    /// </summary>
    public sealed class ObstaclePatternGenerator
    {
        public const int LaneCount = 3;
        public const float DefaultSwitchDuration = 0.12f;

        private const int DefaultSeed = 1337;
        private static readonly int[] SurgeLaneSequence = { 0, 1, 2, 1 };

        private System.Random rng;
        private int previousSafeLane;
        private int surgeStepIndex;

        public int PreviousSafeLane => previousSafeLane;

        public ObstaclePatternGenerator(int? seed = null)
        {
            Reset(seed);
        }

        public void Reset(int? seed = null)
        {
            rng = new System.Random(seed ?? DefaultSeed);
            previousSafeLane = 1;
            surgeStepIndex = 0;
        }

        public static float GetSpawnIntervalForDistance(float distanceMeters)
        {
            if (distanceMeters < 300f) return 1.2f;
            if (distanceMeters < 800f) return 0.9f;
            if (distanceMeters < 1500f) return 0.65f;
            return 0.45f;
        }

        public static int MaxReachableLaneSteps(float intervalSeconds, float switchDuration)
        {
            if (switchDuration <= 0f) return LaneCount - 1;
            int steps = (int)Math.Floor((intervalSeconds + 1e-5f) / switchDuration);
            if (steps < 0) return 0;
            return steps >= LaneCount - 1 ? LaneCount - 1 : steps;
        }

        public ObstacleWaveSpec NextWave(
            float distanceMeters,
            bool isClearSurgeActive,
            float switchDuration = DefaultSwitchDuration)
        {
            float interval = GetSpawnIntervalForDistance(distanceMeters);
            int maxStep = MaxReachableLaneSteps(interval, switchDuration);

            if (isClearSurgeActive)
            {
                int targetLane = SurgeLaneSequence[surgeStepIndex % SurgeLaneSequence.Length];
                surgeStepIndex++;

                int delta = targetLane - previousSafeLane;
                if (Math.Abs(delta) > maxStep)
                {
                    targetLane = previousSafeLane + Math.Sign(delta) * maxStep;
                    targetLane = Math.Max(0, Math.Min(LaneCount - 1, targetLane));
                }

                previousSafeLane = targetLane;
                return new ObstacleWaveSpec(
                    blockedLaneMask: 0,
                    lane0Kind: ObstacleKind.None,
                    lane1Kind: ObstacleKind.None,
                    lane2Kind: ObstacleKind.None,
                    hasBlastGate: false,
                    blastGateStartLane: 0,
                    blastGateSpan: 0,
                    hasSweeper: false,
                    sweeperLaneA: 0,
                    sweeperLaneB: 0,
                    sweeperFrequency: 0f,
                    sweeperInitialPhase: 0f,
                    guaranteedSafeLane: targetLane,
                    spawnIntervalSeconds: interval,
                    isClearSurgeWave: true,
                    suggestedPickupLane: targetLane);
            }

            int safeMin = Math.Max(0, previousSafeLane - maxStep);
            int safeMax = Math.Min(LaneCount - 1, previousSafeLane + maxStep);
            int safeLane = safeMin + rng.Next(0, safeMax - safeMin + 1);
            int suggestedPickup = rng.Next(0, 3) == 0 ? safeLane : -1;

            ObstacleWaveSpec spec;
            if (distanceMeters < 300f)
            {
                spec = BuildCrateWave(safeLane, interval, suggestedPickup);
            }
            else if (distanceMeters < 800f)
            {
                int roll = rng.Next(0, 100);
                if (roll < 55)
                {
                    spec = BuildCrateWave(safeLane, interval, suggestedPickup);
                }
                else
                {
                    spec = BuildBlastGateWave(safeLane, interval, suggestedPickup, allowDualCrateCombo: false);
                }
            }
            else if (distanceMeters < 1500f)
            {
                int roll = rng.Next(0, 100);
                if (roll < 35)
                {
                    spec = BuildCrateWave(safeLane, interval, suggestedPickup);
                }
                else if (roll < 70)
                {
                    spec = BuildBlastGateWave(safeLane, interval, suggestedPickup, allowDualCrateCombo: true);
                }
                else
                {
                    safeLane = AdjustSafeLaneForSweeperIfReachable(safeLane, safeMin, safeMax);
                    suggestedPickup = suggestedPickup >= 0 ? safeLane : -1;
                    spec = BuildSweeperOrFallback(safeLane, interval, suggestedPickup);
                }
            }
            else
            {
                int roll = rng.Next(0, 100);
                if (roll < 25)
                {
                    spec = BuildCrateWave(safeLane, interval, suggestedPickup, forceDoubleBlock: true);
                }
                else if (roll < 65)
                {
                    spec = BuildBlastGateWave(safeLane, interval, suggestedPickup, allowDualCrateCombo: true);
                }
                else
                {
                    safeLane = AdjustSafeLaneForSweeperIfReachable(safeLane, safeMin, safeMax);
                    suggestedPickup = suggestedPickup >= 0 ? safeLane : -1;
                    spec = BuildSweeperOrFallback(safeLane, interval, suggestedPickup);
                }
            }

            previousSafeLane = spec.GuaranteedSafeLane;
            return spec;
        }

        private int AdjustSafeLaneForSweeperIfReachable(int safeLane, int safeMin, int safeMax)
        {
            if (safeLane != 1) return safeLane;
            bool canZero = safeMin <= 0;
            bool canTwo = safeMax >= 2;
            if (canZero && canTwo) return rng.Next(0, 2) == 0 ? 0 : 2;
            if (canZero) return 0;
            if (canTwo) return 2;
            return safeLane;
        }

        private ObstacleWaveSpec BuildCrateWave(
            int safeLane,
            float interval,
            int suggestedPickup,
            bool forceDoubleBlock = false)
        {
            ObstacleKind k0 = ObstacleKind.None;
            ObstacleKind k1 = ObstacleKind.None;
            ObstacleKind k2 = ObstacleKind.None;
            byte mask = 0;

            bool blockBoth = forceDoubleBlock || rng.Next(0, 100) < 40;
            int singleKeepBlocked = rng.Next(0, 2); // 0 = first other lane, 1 = second other lane
            int otherIdx = 0;

            for (int lane = 0; lane < LaneCount; lane++)
            {
                if (lane == safeLane) continue;

                bool shouldBlock = blockBoth || (otherIdx == singleKeepBlocked);
                otherIdx++;
                if (!shouldBlock) continue;

                mask |= (byte)(1 << lane);
                SetLaneKind(ref k0, ref k1, ref k2, lane, ObstacleKind.BallastCrate);
            }

            return new ObstacleWaveSpec(
                blockedLaneMask: mask,
                lane0Kind: k0,
                lane1Kind: k1,
                lane2Kind: k2,
                hasBlastGate: false,
                blastGateStartLane: 0,
                blastGateSpan: 0,
                hasSweeper: false,
                sweeperLaneA: 0,
                sweeperLaneB: 0,
                sweeperFrequency: 0f,
                sweeperInitialPhase: 0f,
                guaranteedSafeLane: safeLane,
                spawnIntervalSeconds: interval,
                isClearSurgeWave: false,
                suggestedPickupLane: suggestedPickup);
        }

        private ObstacleWaveSpec BuildBlastGateWave(
            int safeLane,
            float interval,
            int suggestedPickup,
            bool allowDualCrateCombo)
        {
            ObstacleKind k0 = ObstacleKind.None;
            ObstacleKind k1 = ObstacleKind.None;
            ObstacleKind k2 = ObstacleKind.None;
            byte mask = 0;

            int gateStart;
            int gateSpan;
            int extraCrateLane = -1;

            if (safeLane == 0)
            {
                if (rng.Next(0, 100) < 55)
                {
                    gateStart = 1;
                    gateSpan = 2;
                }
                else
                {
                    bool gateOnOne = rng.Next(0, 2) == 0;
                    gateStart = gateOnOne ? 1 : 2;
                    gateSpan = 1;
                    if (allowDualCrateCombo && rng.Next(0, 100) < 60)
                    {
                        extraCrateLane = gateOnOne ? 2 : 1;
                    }
                }
            }
            else if (safeLane == 2)
            {
                if (rng.Next(0, 100) < 55)
                {
                    gateStart = 0;
                    gateSpan = 2;
                }
                else
                {
                    bool gateOnZero = rng.Next(0, 2) == 0;
                    gateStart = gateOnZero ? 0 : 1;
                    gateSpan = 1;
                    if (allowDualCrateCombo && rng.Next(0, 100) < 60)
                    {
                        extraCrateLane = gateOnZero ? 1 : 0;
                    }
                }
            }
            else
            {
                // safeLane == 1: Blast Gate hanya boleh 1 lajur (0 atau 2) agar tidak menutup lajur 1.
                bool gateOnZero = rng.Next(0, 2) == 0;
                gateStart = gateOnZero ? 0 : 2;
                gateSpan = 1;
                if (allowDualCrateCombo && rng.Next(0, 100) < 65)
                {
                    extraCrateLane = gateOnZero ? 2 : 0;
                }
            }

            for (int lane = gateStart; lane < gateStart + gateSpan; lane++)
            {
                mask |= (byte)(1 << lane);
                SetLaneKind(ref k0, ref k1, ref k2, lane, ObstacleKind.HydraulicBlastGate);
            }

            if (extraCrateLane >= 0)
            {
                mask |= (byte)(1 << extraCrateLane);
                SetLaneKind(ref k0, ref k1, ref k2, extraCrateLane, ObstacleKind.BallastCrate);
            }

            return new ObstacleWaveSpec(
                blockedLaneMask: mask,
                lane0Kind: k0,
                lane1Kind: k1,
                lane2Kind: k2,
                hasBlastGate: true,
                blastGateStartLane: gateStart,
                blastGateSpan: gateSpan,
                hasSweeper: false,
                sweeperLaneA: 0,
                sweeperLaneB: 0,
                sweeperFrequency: 0f,
                sweeperInitialPhase: 0f,
                guaranteedSafeLane: safeLane,
                spawnIntervalSeconds: interval,
                isClearSurgeWave: false,
                suggestedPickupLane: suggestedPickup);
        }

        private ObstacleWaveSpec BuildSweeperOrFallback(int safeLane, float interval, int suggestedPickup)
        {
            if (safeLane == 1)
            {
                return BuildBlastGateWave(safeLane, interval, suggestedPickup, allowDualCrateCombo: true);
            }

            int laneA = safeLane == 0 ? 1 : 0;
            int laneB = safeLane == 0 ? 2 : 1;

            ObstacleKind k0 = ObstacleKind.None;
            ObstacleKind k1 = ObstacleKind.None;
            ObstacleKind k2 = ObstacleKind.None;

            byte mask = (byte)((1 << laneA) | (1 << laneB));
            SetLaneKind(ref k0, ref k1, ref k2, laneA, ObstacleKind.MotorizedRailSweeper);
            SetLaneKind(ref k0, ref k1, ref k2, laneB, ObstacleKind.MotorizedRailSweeper);

            float freq = 1.4f + (float)rng.NextDouble() * 0.6f;
            float phase = (float)(rng.NextDouble() * Math.PI * 2.0);

            return new ObstacleWaveSpec(
                blockedLaneMask: mask,
                lane0Kind: k0,
                lane1Kind: k1,
                lane2Kind: k2,
                hasBlastGate: false,
                blastGateStartLane: 0,
                blastGateSpan: 0,
                hasSweeper: true,
                sweeperLaneA: laneA,
                sweeperLaneB: laneB,
                sweeperFrequency: freq,
                sweeperInitialPhase: phase,
                guaranteedSafeLane: safeLane,
                spawnIntervalSeconds: interval,
                isClearSurgeWave: false,
                suggestedPickupLane: suggestedPickup);
        }

        private static void SetLaneKind(
            ref ObstacleKind k0,
            ref ObstacleKind k1,
            ref ObstacleKind k2,
            int lane,
            ObstacleKind kind)
        {
            switch (lane)
            {
                case 0: k0 = kind; break;
                case 1: k1 = kind; break;
                case 2: k2 = kind; break;
            }
        }

        public static bool ValidateWaveInvariant(
            in ObstacleWaveSpec wave,
            int previousSafeLane,
            float switchDuration,
            out string reason)
        {
            if (wave.GuaranteedSafeLane < 0 || wave.GuaranteedSafeLane >= LaneCount)
            {
                reason = "GuaranteedSafeLane berada di luar rentang 0..2.";
                return false;
            }

            int maxSteps = MaxReachableLaneSteps(wave.SpawnIntervalSeconds, switchDuration);
            if (Math.Abs(wave.GuaranteedSafeLane - previousSafeLane) > maxSteps)
            {
                reason = "GuaranteedSafeLane tidak dapat dijangkau dari lajur aman sebelumnya tanpa Dash.";
                return false;
            }

            if (wave.IsClearSurgeWave)
            {
                if (wave.BlockedLaneMask != 0 || wave.HasBlastGate || wave.HasSweeper ||
                    wave.Lane0Kind != ObstacleKind.None ||
                    wave.Lane1Kind != ObstacleKind.None ||
                    wave.Lane2Kind != ObstacleKind.None)
                {
                    reason = "Gelombang Clear Surge harus bebas rintangan.";
                    return false;
                }

                reason = string.Empty;
                return true;
            }

            if (wave.IsLaneBlocked(wave.GuaranteedSafeLane) ||
                wave.GetLaneKind(wave.GuaranteedSafeLane) != ObstacleKind.None)
            {
                reason = "GuaranteedSafeLane terblokir pada BlockedLaneMask/LaneKind.";
                return false;
            }

            if (wave.BlockedCount >= LaneCount)
            {
                reason = "Semua lajur terblokir.";
                return false;
            }

            if (wave.HasBlastGate)
            {
                if (wave.BlastGateSpan < 1 || wave.BlastGateSpan > 2 ||
                    wave.BlastGateStartLane < 0 ||
                    wave.BlastGateStartLane + wave.BlastGateSpan > LaneCount)
                {
                    reason = "Rentang Blast Gate tidak valid.";
                    return false;
                }

                if (wave.GuaranteedSafeLane >= wave.BlastGateStartLane &&
                    wave.GuaranteedSafeLane < wave.BlastGateStartLane + wave.BlastGateSpan)
                {
                    reason = "Blast Gate menutup GuaranteedSafeLane.";
                    return false;
                }
            }

            if (wave.HasSweeper)
            {
                int minLane = Math.Min(wave.SweeperLaneA, wave.SweeperLaneB);
                int maxLane = Math.Max(wave.SweeperLaneA, wave.SweeperLaneB);
                if (minLane < 0 || maxLane >= LaneCount || minLane == maxLane)
                {
                    reason = "Rentang lajur MotorizedRailSweeper tidak valid.";
                    return false;
                }

                if (wave.GuaranteedSafeLane >= minLane && wave.GuaranteedSafeLane <= maxLane)
                {
                    reason = "MotorizedRailSweeper menyapu GuaranteedSafeLane.";
                    return false;
                }
            }

            if (wave.SuggestedPickupLane >= 0 && wave.SuggestedPickupLane != wave.GuaranteedSafeLane)
            {
                if (wave.IsLaneBlocked(wave.SuggestedPickupLane))
                {
                    reason = "SuggestedPickupLane berada di lajur terblokir.";
                    return false;
                }
            }

            reason = string.Empty;
            return true;
        }
    }
}
