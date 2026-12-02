namespace PilotCat.Core
{
    public enum MissionState { Briefing, Flying, ExtractionReady, BossFight, MarketDelivery, OrphanageDrop, ShotDown }

    // Tracks where the mission is. Only the changes in IsAllowed can happen;
    // anything else is refused and the state stays the same.
    //
    // Briefing -> Flying -> ExtractionReady -> BossFight -> MarketDelivery or OrphanageDrop
    // A hit while Flying, ExtractionReady or in the BossFight can end in ShotDown.
    public class MissionMachine
    {
        public MissionState State { get; private set; } = MissionState.Briefing;

        // The ending chosen at the beacon, paid out once BossDogg is beaten
        // (Briefing means "none chosen yet")
        public MissionState PendingEnding { get; private set; } = MissionState.Briefing;

        // Fish Snacks Duke must be carrying for the Catmerica Market to trade with him
        public int MarketFishNeeded { get; }

        public MissionMachine(int marketFishNeeded = 3)
        {
            MarketFishNeeded = marketFishNeeded;
        }

        public bool IsOver =>
            State == MissionState.MarketDelivery ||
            State == MissionState.OrphanageDrop ||
            State == MissionState.ShotDown;

        // Every allowed change
        public static bool IsAllowed(MissionState from, MissionState to)
        {
            switch (from)
            {
                case MissionState.Briefing:
                    return to == MissionState.Flying;
                case MissionState.Flying:
                    return to == MissionState.ExtractionReady || to == MissionState.ShotDown;
                case MissionState.ExtractionReady:
                    return to == MissionState.BossFight || to == MissionState.ShotDown;
                case MissionState.BossFight:
                    return to == MissionState.MarketDelivery
                        || to == MissionState.OrphanageDrop
                        || to == MissionState.ShotDown;
                default:
                    // Any ending: R restarts at Briefing
                    return to == MissionState.Briefing;
            }
        }

        public bool TryChange(MissionState to)
        {
            if (!IsAllowed(State, to)) return false;

            // In the boss fight, only the ending picked at the beacon can be paid out
            bool isDelivery = to == MissionState.MarketDelivery || to == MissionState.OrphanageDrop;
            if (State == MissionState.BossFight && isDelivery && to != PendingEnding) return false;

            State = to;
            return true;
        }

        // Called every frame: a full hold moves Flying -> ExtractionReady
        public bool CheckHold(int catNip, int goal)
        {
            if (State == MissionState.Flying && catNip >= goal)
                return TryChange(MissionState.ExtractionReady);
            return false;
        }

        // The Market only trades with a pilot carrying enough fish
        public bool CanEnterMarket(int fish) => fish >= MarketFishNeeded;

        // Touching a beacon: the Market also checks the fish; the Orphanage takes anyone.
        // A delivery starts the boss fight and remembers which ending was picked.
        public bool TryDeliver(MissionState ending, int fish)
        {
            if (ending != MissionState.MarketDelivery && ending != MissionState.OrphanageDrop) return false;
            if (ending == MissionState.MarketDelivery && !CanEnterMarket(fish)) return false;
            if (!TryChange(MissionState.BossFight)) return false;
            PendingEnding = ending;
            return true;
        }

        // BossDogg is down: pay out the ending picked at the beacon
        public bool TryWinBoss()
        {
            if (State != MissionState.BossFight) return false;
            return TryChange(PendingEnding);
        }

        // Market delivery doubles the score; the orphanage drop doesn't
        public static int FinalScore(MissionState ending, int catNip, int kills)
        {
            int score = catNip * kills;
            return ending == MissionState.MarketDelivery ? score * 2 : score;
        }
    }
}
