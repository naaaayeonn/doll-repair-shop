using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace DollShop.View
{
    public sealed class PrologueView : MonoBehaviour
    {
        [SerializeField] private Button startDay;
        [SerializeField] private Button backToTitle;
        private IEnumerator Start()
        {
            var flow=GameFlowController.Ensure();flow.EnterScene(CampaignScenes.Prologue);
            // Day1 owns the complete opening. Keep the scene entry without replaying another first day.
            var canvas=GetComponentInParent<Canvas>();if(canvas!=null)canvas.enabled=false;
            while(flow.IsLoading)yield return null;
            flow.StartFirstDay();
        }
    }
}
