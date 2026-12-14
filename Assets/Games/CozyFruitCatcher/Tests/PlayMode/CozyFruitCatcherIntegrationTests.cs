using System.Collections;
using Multiverse.Hub;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Multiverse.Games.CozyFruitCatcher.Tests
{
    public class CozyFruitCatcherIntegrationTests
    {
        private const string BestScoreKey = "CozyFruitCatcher.BestScore";
        private const string MusicVolumeKey = "CozyFruitCatcher.MusicVolume";
        private const string SfxVolumeKey = "CozyFruitCatcher.SfxVolume";
        private const string GameFolder = "CozyFruitCatcher";

        private bool hadBest, hadHubBest, hadMusicVol, hadSfxVol;
        private int savedBest;
        private float savedHubBest, savedMusicVol, savedSfxVol;

        [SetUp]
        public void SetUp()
        {
            hadBest = PlayerPrefs.HasKey(BestScoreKey);
            savedBest = PlayerPrefs.GetInt(BestScoreKey, 0);
            hadHubBest = MultiverseScores.HasScore(GameFolder);
            savedHubBest = MultiverseScores.Load(GameFolder, 0f);
            hadMusicVol = PlayerPrefs.HasKey(MusicVolumeKey);
            savedMusicVol = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
            hadSfxVol = PlayerPrefs.HasKey(SfxVolumeKey);
            savedSfxVol = PlayerPrefs.GetFloat(SfxVolumeKey, 1f);

            PlayerPrefs.DeleteKey(BestScoreKey);
            PlayerPrefs.DeleteKey(MultiverseScores.KeyFor(GameFolder));
            PlayerPrefs.Save();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AudioListener.volume = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            RestoreInt(BestScoreKey, hadBest, savedBest);
            RestoreFloat(MultiverseScores.KeyFor(GameFolder), hadHubBest, savedHubBest);
            RestoreFloat(MusicVolumeKey, hadMusicVol, savedMusicVol);
            RestoreFloat(SfxVolumeKey, hadSfxVol, savedSfxVol);
            PlayerPrefs.Save();
        }

        private static void RestoreInt(string key, bool had, int value)
        {
            if (had) PlayerPrefs.SetInt(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        private static void RestoreFloat(string key, bool had, float value)
        {
            if (had) PlayerPrefs.SetFloat(key, value);
            else PlayerPrefs.DeleteKey(key);
        }

        private static IEnumerator WaitForScene(string sceneName, float timeout = 10f)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (SceneManager.GetActiveScene().name != sceneName && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name, "Gagal memuat scene: " + sceneName);
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hub_ToCozyFruitCatcher_GameplayAndBack_SyncsHubScoreAndCleanState()
        {
            SceneManager.LoadScene(SceneCatalog.HubSceneName);
            yield return WaitForScene(SceneCatalog.HubSceneName);

            HubManager hub = Object.FindObjectOfType<HubManager>();
            Assert.IsNotNull(hub, "HubManager tidak ditemukan di MainMenu.");
            hub.LoadCozyFruitCatcher();
            yield return WaitForScene("CozyFruitCatcher_Main");

            FruitCatcherManager manager = Object.FindObjectOfType<FruitCatcherManager>();
            Assert.IsNotNull(manager, "FruitCatcherManager tidak ditemukan di scene game.");
            Assert.AreEqual(1, Object.FindObjectsOfType<AudioListener>().Length, "Scene game harus punya tepat 1 AudioListener.");

            float readyDeadline = Time.realtimeSinceStartup + 5f;
            while (!manager.IsPlaying && Time.realtimeSinceStartup < readyDeadline)
                yield return null;
            Assert.IsTrue(manager.IsPlaying, "State permainan tidak masuk ke Playing setelah fase Ready.");

            manager.SetMusicVolume(0.45f);
            manager.SetSfxVolume(0.75f);
            Assert.AreEqual(0.45f, PlayerPrefs.GetFloat(MusicVolumeKey), 0.001f);
            Assert.AreEqual(0.75f, PlayerPrefs.GetFloat(SfxVolumeKey), 0.001f);

            manager.CatchFruit(120);
            manager.CatchBomb();
            Assert.IsTrue(manager.IsGameOver, "Menangkap bom harus memicu GameOver.");
            Assert.AreEqual(120, PlayerPrefs.GetInt(BestScoreKey, 0), "Rekor lokal game harus 120.");
            Assert.AreEqual(120f, MultiverseScores.Load(GameFolder, 0f), 0.001f, "Rekor Hub harus tersinkron ke 120.");

            ReturnToHub activeBackButton = Object.FindObjectOfType<ReturnToHub>(false);
            Assert.IsNotNull(activeBackButton, "Tombol Back to Hub aktif harus ada saat GameOver.");
            Button button = activeBackButton.GetComponent<Button>();
            Assert.IsNotNull(button, "ReturnToHub harus terpasang pada komponen Button.");
            button.onClick.Invoke();

            yield return WaitForScene(SceneCatalog.HubSceneName);

            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
            Assert.IsFalse(AudioListener.pause, "AudioListener.pause tidak boleh bocor ke Hub.");
            Assert.AreEqual(1f, AudioListener.volume, 0.0001f);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            Assert.IsTrue(Cursor.visible);
            Assert.AreEqual(1, Object.FindObjectsOfType<AudioListener>().Length);
            Assert.IsNull(Object.FindObjectOfType<FruitCatcherManager>());

            foreach (AudioSource audio in Object.FindObjectsOfType<AudioSource>())
                Assert.IsFalse(audio.isPlaying, "Audio tidak boleh masih memutar di Hub: " + audio.name);

            GameObject card = GameObject.Find("Card_CozyFruitCatcher");
            Assert.IsNotNull(card, "Card_CozyFruitCatcher harus ada di MainMenu.");
            HubRecordLabel recordLabel = card.GetComponentInChildren<HubRecordLabel>(true);
            Assert.IsNotNull(recordLabel, "HubRecordLabel harus ada pada Card_CozyFruitCatcher.");
            Assert.AreEqual("Rekor: 120 poin", recordLabel.GetComponent<Text>().text);
        }

        [UnityTest]
        public IEnumerator CozyFruitCatcher_ThreeMisses_TriggersGameOver()
        {
            SceneManager.LoadScene("CozyFruitCatcher_Main");
            yield return WaitForScene("CozyFruitCatcher_Main");

            FruitCatcherManager manager = Object.FindObjectOfType<FruitCatcherManager>();
            Assert.IsNotNull(manager);

            float readyDeadline = Time.realtimeSinceStartup + 5f;
            while (!manager.IsPlaying && Time.realtimeSinceStartup < readyDeadline)
                yield return null;
            Assert.IsTrue(manager.IsPlaying);

            manager.RegisterMiss();
            Assert.IsFalse(manager.IsGameOver);
            manager.RegisterMiss();
            Assert.IsFalse(manager.IsGameOver);
            manager.RegisterMiss();
            Assert.IsTrue(manager.IsGameOver, "3 buah terlewat harus memicu GameOver.");
        }
    }
}
