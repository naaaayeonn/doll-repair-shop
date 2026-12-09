using UnityEngine;
using UnityEngine.SceneManagement;

namespace DollShop.View
{
    /// <summary>Shared scene entry; original GUID preserves existing scene references.</summary>
    public sealed class DevBDemoBootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset shiftConfig;

        private void Start()
        {
            string scene=SceneManager.GetActiveScene().name;
            GameFlowController.Ensure().EnterScene(scene);
            if (CampaignScenes.DayNumber(scene) > 0)
                gameObject.AddComponent<NightShiftController>().Configure(shiftConfig);
        }
    }
}
