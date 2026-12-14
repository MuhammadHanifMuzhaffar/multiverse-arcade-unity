using UnityEngine;
using UnityEngine.EventSystems;

namespace Multiverse.Hub
{
    /// <summary>
    /// Dialog konfirmasi keluar di Hub (PRD bagian 5). Esc membuka dialog; Esc lagi menutupnya.
    /// </summary>
    public class HubExitDialog : MonoBehaviour
    {
        [SerializeField] private GameObject dialogPanel;
        [SerializeField] private GameObject firstSelectedWhenOpen;
        [SerializeField] private GameObject firstSelectedWhenClosed;

        private void Start()
        {
            Close();
        }

        private void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (dialogPanel != null && dialogPanel.activeSelf) Close();
            else Open();
        }

        public void Open()
        {
            if (dialogPanel != null) dialogPanel.SetActive(true);
            Select(firstSelectedWhenOpen);
        }

        public void Close()
        {
            if (dialogPanel != null) dialogPanel.SetActive(false);
            Select(firstSelectedWhenClosed);
        }

        private static void Select(GameObject target)
        {
            if (target == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
        }
    }
}
