using UnityEngine;
using UnityEngine.SceneManagement;

namespace DollShop.View
{
    /// <summary>Shared scene entry; original GUID preserves existing scene references.</summary>
    public sealed class DevBDemoBootstrap : MonoBehaviour
    {
        private void Start()
        {
            string scene=SceneManager.GetActiveScene().name;
            GameFlowController.Ensure().EnterScene(scene);
            if(scene=="Shop_Main") gameObject.AddComponent<NightShiftController>();
        }
    }
}
