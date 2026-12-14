using UnityEngine;

namespace Multiverse.Hub
{
    /// <summary>
    /// Kontrak rekor antar-game (PRD bagian 4).
    /// Setiap game memanggil Submit() saat sesi berakhir; Hub membaca lewat Load().
    /// Kunci PlayerPrefs: "Multiverse.&lt;NamaFolderGame&gt;.BestScore".
    /// </summary>
    public static class MultiverseScores
    {
        public static string KeyFor(string gameFolder)
        {
            return "Multiverse." + gameFolder + ".BestScore";
        }

        public static bool HasScore(string gameFolder)
        {
            return PlayerPrefs.HasKey(KeyFor(gameFolder));
        }

        public static float Load(string gameFolder, float fallback = 0f)
        {
            return PlayerPrefs.GetFloat(KeyFor(gameFolder), fallback);
        }

        /// <summary>
        /// Menyimpan skor jika lebih baik dari rekor tersimpan.
        /// higherIsBetter = false untuk skor berbasis waktu tercepat.
        /// Mengembalikan true jika rekor baru tercatat.
        /// </summary>
        public static bool Submit(string gameFolder, float score, bool higherIsBetter = true)
        {
            string key = KeyFor(gameFolder);
            if (PlayerPrefs.HasKey(key))
            {
                float best = PlayerPrefs.GetFloat(key);
                bool better = higherIsBetter ? score > best : score < best;
                if (!better) return false;
            }

            PlayerPrefs.SetFloat(key, score);
            PlayerPrefs.Save();
            return true;
        }
    }
}
