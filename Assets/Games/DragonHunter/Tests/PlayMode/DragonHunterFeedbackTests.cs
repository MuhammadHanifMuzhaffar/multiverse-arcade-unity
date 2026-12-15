using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Multiverse.Hub;
using UnityEngine.UI;

namespace Multiverse.Games.DragonHunter.Tests
{
    /// <summary>Uji Sprint 2: audio, VFX, font, dan mesh terpasang dan bereaksi terhadap gameplay.</summary>
    public class DragonHunterFeedbackTests
    {
        private DragonHunterManager manager;
        private HunterController hunter;
        private HunterCombat combat;
        private DragonBoss dragon;
        private DragonHunterAudio audio;
        private DragonHunterVfx vfx;
        private bool hadBest;
        private float savedBest;
        private bool hadHubBest;
        private float savedHubBest;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            hadBest = PlayerPrefs.HasKey(DragonHunterManager.BestTimeKey);
            savedBest = PlayerPrefs.GetFloat(DragonHunterManager.BestTimeKey, 0f);
            string hubKey = MultiverseScores.KeyFor(DragonHunterManager.GameFolder);
            hadHubBest = PlayerPrefs.HasKey(hubKey);
            savedHubBest = PlayerPrefs.GetFloat(hubKey, 0f);
            AsyncOperation op = SceneManager.LoadSceneAsync("DragonHunter_Main", LoadSceneMode.Single);
            while (!op.isDone) yield return null;
            yield return null;

            manager = Object.FindObjectOfType<DragonHunterManager>();
            hunter = Object.FindObjectOfType<HunterController>();
            combat = Object.FindObjectOfType<HunterCombat>();
            dragon = Object.FindObjectOfType<DragonBoss>();
            audio = Object.FindObjectOfType<DragonHunterAudio>();
            vfx = Object.FindObjectOfType<DragonHunterVfx>();
            Object.FindObjectOfType<HunterInput>().enabled = false;
        }

        [TearDown]
        public void Restore()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (hadBest) PlayerPrefs.SetFloat(DragonHunterManager.BestTimeKey, savedBest);
            else PlayerPrefs.DeleteKey(DragonHunterManager.BestTimeKey);
            string hubKey = MultiverseScores.KeyFor(DragonHunterManager.GameFolder);
            if (hadHubBest) PlayerPrefs.SetFloat(hubKey, savedHubBest);
            else PlayerPrefs.DeleteKey(hubKey);
        }

        [Test]
        public void Audio_AllClipsAssigned_AndMusicLayersPlaying()
        {
            Assert.IsNotNull(audio);
            foreach (var field in typeof(DragonHunterAudio.ClipSet).GetFields())
                Assert.IsNotNull(field.GetValue(audio.Clips), "Clip kosong: " + field.Name);

            Assert.IsTrue(audio.MusicNormal.isPlaying, "Musik battle diputar.");
            Assert.IsTrue(audio.MusicEnraged.isPlaying, "Lapis Enraged diputar sinkron (volume 0).");
            Assert.Greater(audio.MusicNormal.volume, 0f);
            Assert.AreEqual(0f, audio.MusicEnraged.volume, 0.001f);
            Assert.AreEqual(1, Object.FindObjectsOfType<AudioListener>().Length, "Tetap 1 AudioListener.");
        }

        [UnityTest]
        public IEnumerator Enrage_CrossfadesToEnragedMusic()
        {
            dragon.ReceiveHit(dragon.Health.Max * 0.55f, dragon.AimPoint, false);
            yield return new WaitForSeconds(3f);
            Assert.Greater(audio.MusicBlend, 0.95f);
            Assert.Greater(audio.MusicEnraged.volume, audio.MusicNormal.volume);
        }

        [UnityTest]
        public IEnumerator SwordHit_EmitsSparks_AndTrail()
        {
            dragon.Halt();
            var cc = hunter.GetComponent<CharacterController>();
            cc.enabled = false;
            hunter.transform.position = new Vector3(0f, 0.05f, 2f);
            hunter.FaceTowards(dragon.transform.position);
            cc.enabled = true;
            yield return null;

            var trail = hunter.GetComponentInChildren<TrailRenderer>();
            Assert.IsNotNull(trail, "Sword trail");
            Assert.IsFalse(trail.emitting);

            int before = vfx.SparkBursts;
            Assert.IsTrue(combat.TryLightAttack());
            yield return new WaitForSeconds(0.13f);
            Assert.IsTrue(trail.emitting, "Trail menyala saat fase aktif.");
            yield return new WaitForSeconds(0.3f);
            Assert.Greater(vfx.SparkBursts, before, "Percikan muncul saat pedang kena.");
            Assert.IsFalse(trail.emitting, "Trail mati setelah fase aktif.");
        }

        [Test]
        public void Ui_UsesBundledFont_AndCharactersUseGeneratedMeshes()
        {
            Text[] texts = Object.FindObjectsOfType<Text>(true);
            Assert.Greater(texts.Length, 5);
            foreach (Text t in texts) Assert.AreEqual("Cinzel-Variable", t.font.name, t.name);

            int custom = 0;
            foreach (MeshFilter mf in dragon.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("DH_Mesh_")) custom++;
            Assert.Greater(custom, 30, "Naga tersusun dari mesh low-poly milik Dragon Hunter.");
        }

        [UnityTest]
        public IEnumerator Camera_DoesNotClipIntoDragon()
        {
            // Hunter di sisi kanan naga, kamera di sisi kiri: tubuh naga berada di antara keduanya.
            dragon.Halt();
            var cc = hunter.GetComponent<CharacterController>();
            cc.enabled = false;
            hunter.transform.position = new Vector3(4f, 0.05f, 6f);
            cc.enabled = true;
            var rig = Object.FindObjectOfType<ThirdPersonCamera>();
            rig.SetOrbit(90f, 8f); // kamera menghadap +X, jadi berada di -X dari Hunter
            yield return new WaitForSeconds(0.6f);

            Assert.Less(rig.CurrentDistance, 4f, "Kamera harus ditarik mendekat saat terhalang tubuh naga.");

            Vector3 camPos = rig.transform.position;
            foreach (Collider c in Physics.OverlapSphere(camPos, 0.1f, ~0, QueryTriggerInteraction.Ignore))
                Assert.IsNull(c.GetComponent<DragonHurtbox>(), "Kamera berada di dalam collider naga: " + c.name);
        }

        [Test]
        public void PanelButtons_AreVisiblyLighterThanPanel()
        {
            // Regresi Sprint 3: Image tombol harus putih agar tint ColorBlock tidak menggelapkan dua kali.
            foreach (Button b in Object.FindObjectsOfType<Button>(true))
            {
                var img = b.targetGraphic as Image;
                Assert.IsNotNull(img, b.name);
                Assert.AreEqual(Color.white, img.color, b.name + ": warna Image harus putih (warna diatur ColorBlock)");
                Color normal = b.colors.normalColor;
                Assert.Greater(normal.r + normal.g + normal.b, 0.3f, b.name + ": warna normal tombol terlalu gelap");
            }
        }

        [UnityTest]
        public IEnumerator Victory_FadesMusic()
        {
            dragon.ReceiveHit(99999f, dragon.AimPoint, true);
            yield return new WaitForSeconds(2f);
            Assert.AreEqual(DragonHunterManager.BattlePhase.Victory, manager.Phase);
            Assert.Less(audio.MusicNormal.volume, 0.01f);
        }
    }
}
