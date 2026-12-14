namespace Multiverse.Games.AlpineProvingGround
{
    /// <summary>
    /// Spesifikasi gelombang rintangan tanpa alokasi heap (readonly struct).
    /// </summary>
    public readonly struct ObstacleWaveSpec
    {
        public readonly byte BlockedLaneMask;
        public readonly ObstacleKind Lane0Kind;
        public readonly ObstacleKind Lane1Kind;
        public readonly ObstacleKind Lane2Kind;

        public readonly bool HasBlastGate;
        public readonly int BlastGateStartLane;
        public readonly int BlastGateSpan;

        public readonly bool HasSweeper;
        public readonly int SweeperLaneA;
        public readonly int SweeperLaneB;
        public readonly float SweeperFrequency;
        public readonly float SweeperInitialPhase;

        public readonly int GuaranteedSafeLane;
        public readonly float SpawnIntervalSeconds;
        public readonly bool IsClearSurgeWave;
        public readonly int SuggestedPickupLane;

        public ObstacleWaveSpec(
            byte blockedLaneMask,
            ObstacleKind lane0Kind,
            ObstacleKind lane1Kind,
            ObstacleKind lane2Kind,
            bool hasBlastGate,
            int blastGateStartLane,
            int blastGateSpan,
            bool hasSweeper,
            int sweeperLaneA,
            int sweeperLaneB,
            float sweeperFrequency,
            float sweeperInitialPhase,
            int guaranteedSafeLane,
            float spawnIntervalSeconds,
            bool isClearSurgeWave,
            int suggestedPickupLane)
        {
            BlockedLaneMask = blockedLaneMask;
            Lane0Kind = lane0Kind;
            Lane1Kind = lane1Kind;
            Lane2Kind = lane2Kind;
            HasBlastGate = hasBlastGate;
            BlastGateStartLane = blastGateStartLane;
            BlastGateSpan = blastGateSpan;
            HasSweeper = hasSweeper;
            SweeperLaneA = sweeperLaneA;
            SweeperLaneB = sweeperLaneB;
            SweeperFrequency = sweeperFrequency;
            SweeperInitialPhase = sweeperInitialPhase;
            GuaranteedSafeLane = guaranteedSafeLane;
            SpawnIntervalSeconds = spawnIntervalSeconds;
            IsClearSurgeWave = isClearSurgeWave;
            SuggestedPickupLane = suggestedPickupLane;
        }

        public int BlockedCount
        {
            get
            {
                int count = 0;
                if ((BlockedLaneMask & 1) != 0) count++;
                if ((BlockedLaneMask & 2) != 0) count++;
                if ((BlockedLaneMask & 4) != 0) count++;
                return count;
            }
        }

        public ObstacleKind GetLaneKind(int lane)
        {
            switch (lane)
            {
                case 0: return Lane0Kind;
                case 1: return Lane1Kind;
                case 2: return Lane2Kind;
                default: return ObstacleKind.None;
            }
        }

        public bool IsLaneBlocked(int lane)
        {
            if (lane < 0 || lane > 2) return false;
            return (BlockedLaneMask & (1 << lane)) != 0;
        }
    }
}
