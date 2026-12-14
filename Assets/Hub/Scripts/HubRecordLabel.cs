using UnityEngine;
using UnityEngine.UI;

namespace Multiverse.Hub
{
    /// <summary>
    /// Label rekor pada kartu game di Hub. Membaca MultiverseScores saat scene Hub dimuat.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class HubRecordLabel : MonoBehaviour
    {
        [SerializeField] private string gameFolder = "AlpineProvingGround";
        [Tooltip("Format C# untuk angka rekor, mis. \"Rekor: {0:0} m\".")]
        [SerializeField] private string format = "Rekor: {0:0}";
        [SerializeField] private string emptyText = "Belum ada rekor";

        private void OnEnable()
        {
            Refresh();
        }

        public void Refresh()
        {
            Text label = GetComponent<Text>();
            if (label == null) return;

            label.text = MultiverseScores.HasScore(gameFolder)
                ? string.Format(format, MultiverseScores.Load(gameFolder))
                : emptyText;
        }
    }
}
