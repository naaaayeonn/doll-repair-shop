using System.Globalization;
using DollShop.Core;

namespace DollShop.View
{
    public static class CampaignScenes
    {
        public const string Prologue = "Prologue";

        public static string DayScene(int day) => "Day" + day.ToString("00", CultureInfo.InvariantCulture);

        public static int DayNumber(string scene)
        {
            for (int day = 1; day <= GameState.LastDay; day++)
                if (scene == DayScene(day)) return day;
            return scene == "Shop_Main" ? 1 : 0;
        }
    }
}
