namespace PilotCat.Core
{
    // Builds the briefing text, so the title screen's Controls page
    // and the in-game briefing always say the same thing
    public static class Briefing
    {
        public static string Build(string story, int goal, int marketFishNeeded, int fishPerShield, string footer)
        {
            return "<size=130%><b>MISSION BRIEFING</b></size>\n"
                + story + "\n\n"
                + "<b>CONTROLS</b>\n"
                + "W A S D or Arrows: fly      Space: shoot\n"
                + "E: spend " + fishPerShield + " fish for a shield      Tab: check your cargo\n\n"
                + "<b>ENDINGS</b>\n"
                + "<color=#FFD54A>Catmerica Market</color>: carry " + marketFishNeeded + "+ fish when your hold fills (" + goal + " Cat Nip). Score x2\n"
                + "<color=#66DD66>Settaria Orphanage</color>: fewer than " + marketFishNeeded + " fish when your hold fills\n"
                + "<color=#FF6666>Shot Down</color>: hit a Watch Dog without a shield\n\n"
                + "<b>BOSS</b>\n"
                + "After your delivery BossDogg attacks. Dodge his bullet streams and shoot him down to finish the job.\n\n"
                + "<size=120%><b>" + footer + "</b></size>";
        }
    }
}
