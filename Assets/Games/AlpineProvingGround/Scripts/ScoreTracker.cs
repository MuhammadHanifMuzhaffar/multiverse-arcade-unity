using System;
using UnityEngine;

namespace Multiverse.Games.AlpineProvingGround
{
    public enum HubScoreSyncMode
    {
        BestDistanceMeters = 0,
        TotalScore = 1
    }

    public interface IScoreStorage
    {
        bool HasKey(string key);
        int GetInt(string key, int defaultValue);
        void SetInt(string key, int value);
        float GetFloat(string key, float defaultValue);
        void SetFloat(string key, float value);
        void SubmitHubScore(string gameFolder, float value);
        float LoadHubScore(string gameFolder, float fallback = 0f);
        void Save();
    }

    public sealed class PlayerPrefsScoreStorage : IScoreStorage
    {
        public bool HasKey(string key) => PlayerPrefs.HasKey(key);
        public int GetInt(string key, int defaultValue) => PlayerPrefs.GetInt(key, defaultValue);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public float GetFloat(string key, float defaultValue) => PlayerPrefs.GetFloat(key, defaultValue);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);

        public void SubmitHubScore(string gameFolder, float value)
        {
            Multiverse.Hub.MultiverseScores.Submit(gameFolder, value);
        }

        public float LoadHubScore(string gameFolder, float fallback = 0f)
        {
            return Multiverse.Hub.MultiverseScores.Load(gameFolder, fallback);
        }

        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>
    /// Pelacak jarak, bonus poin telemetri, streak multiplier (x1..x4),
    /// dan sinkronisasi rekor PlayerPrefs + kontrak Hub MultiverseScores.
    /// </summary>
    public sealed class ScoreTracker
    {
        public const string GameFolder = "AlpineProvingGround";
        public const string BestScoreKey = "AlpineProvingGround.BestScore";
        public const string BestDistanceKey = "AlpineProvingGround.BestDistance";
        public const int MaxStreakMultiplier = 4;
        public const int BaseBeaconPoints = 50;
        public const int BaseNearMissPoints = 25;

        private readonly IScoreStorage storage;

        public float DistanceMeters { get; private set; }
        public int BonusPoints { get; private set; }
        public int StreakMultiplier { get; private set; }
        public HubScoreSyncMode HubSyncMode { get; set; }
        public bool LastRunWasNewBestScore { get; private set; }
        public bool LastRunWasNewBestDistance { get; private set; }

        public int TotalScore => Mathf.FloorToInt(DistanceMeters) + BonusPoints;
        public int BestScore => storage.GetInt(BestScoreKey, 0);
        public float BestDistance => storage.GetFloat(BestDistanceKey, 0f);
        public float BestHubMetric => storage.LoadHubScore(GameFolder, 0f);

        public event Action OnScoreChanged;
        public event Action<int> OnStreakChanged;

        public ScoreTracker(
            IScoreStorage scoreStorage = null,
            HubScoreSyncMode hubSyncMode = HubScoreSyncMode.BestDistanceMeters)
        {
            storage = scoreStorage ?? new PlayerPrefsScoreStorage();
            HubSyncMode = hubSyncMode;
            StreakMultiplier = 1;
        }

        public void ResetRun()
        {
            DistanceMeters = 0f;
            BonusPoints = 0;
            bool streakChanged = StreakMultiplier != 1;
            StreakMultiplier = 1;

            if (streakChanged)
            {
                OnStreakChanged?.Invoke(StreakMultiplier);
            }

            OnScoreChanged?.Invoke();
        }

        public void AdvanceDistance(float speedMetersPerSecond, float dt)
        {
            if (speedMetersPerSecond <= 0f || dt <= 0f) return;

            DistanceMeters += speedMetersPerSecond * dt;
            OnScoreChanged?.Invoke();
        }

        public void AddBonusDistance(float meters)
        {
            if (meters <= 0f) return;

            DistanceMeters += meters;
            OnScoreChanged?.Invoke();
        }

        public int RecordBeaconCollected()
        {
            int points = BaseBeaconPoints * StreakMultiplier;
            BonusPoints += points;
            OnScoreChanged?.Invoke();
            return points;
        }

        public int RecordNearMiss()
        {
            if (StreakMultiplier < MaxStreakMultiplier)
            {
                StreakMultiplier++;
                OnStreakChanged?.Invoke(StreakMultiplier);
            }

            int points = BaseNearMissPoints * StreakMultiplier;
            BonusPoints += points;
            OnScoreChanged?.Invoke();
            return points;
        }

        public void ResetStreak()
        {
            if (StreakMultiplier == 1) return;

            StreakMultiplier = 1;
            OnStreakChanged?.Invoke(StreakMultiplier);
        }

        public bool CommitRecords()
        {
            int currentTotalScore = TotalScore;
            float currentDistance = DistanceMeters;
            bool newBestScore = false;
            bool newBestDistance = false;

            if (!storage.HasKey(BestScoreKey) || currentTotalScore > storage.GetInt(BestScoreKey, 0))
            {
                storage.SetInt(BestScoreKey, currentTotalScore);
                newBestScore = true;
            }

            if (!storage.HasKey(BestDistanceKey) || currentDistance > storage.GetFloat(BestDistanceKey, 0f))
            {
                storage.SetFloat(BestDistanceKey, currentDistance);
                newBestDistance = true;
            }

            LastRunWasNewBestScore = newBestScore;
            LastRunWasNewBestDistance = newBestDistance;

            float hubMetric = HubSyncMode == HubScoreSyncMode.TotalScore
                ? currentTotalScore
                : Mathf.FloorToInt(currentDistance);

            storage.SubmitHubScore(GameFolder, hubMetric);
            storage.Save();
            return newBestScore || newBestDistance;
        }
    }
}
