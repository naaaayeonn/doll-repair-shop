using UnityEngine;
using UnityEngine.UI;

namespace DollShop.View
{
    public sealed class PrologueView : MonoBehaviour
    {
        [SerializeField] private Button startDay;
        [SerializeField] private Button backToTitle;

        private void Start()
        {
            var flow = GameFlowController.Ensure();
            flow.EnterScene(CampaignScenes.Prologue);
            startDay.onClick.AddListener(flow.StartFirstDay);
            backToTitle.onClick.AddListener(flow.ReturnToTitle);
        }
    }
}
