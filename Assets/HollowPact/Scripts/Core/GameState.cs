using System;

namespace HollowPact.Core
{
    public enum GamePhase { MainMenu, Hub, Quest, Combat, Dialogue, Betrayal, GameOver }
    public enum TrustBand { Devoted, Loyal, Neutral, Suspicious, Hostile }
    public enum CompanionStance { Steadfast, Conditional, Mercenary, Enigmatic }

    [Serializable]
    public class CampaignState
    {
        public string campaignId;
        public string playerName;
        public int act = 1;
        public int sessionNumber = 0;
        public string currentZone = "saltmere_hub";
        public float playtimeHours = 0f;
    }
}
