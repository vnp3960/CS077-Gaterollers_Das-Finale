using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PilotCat.Core
{
    // One run on the leaderboard
    [Serializable]
    public class LeaderboardEntry
    {
        public string name;
        public int fish;
        public int kills;
        public int score;

        public LeaderboardEntry() { }

        public LeaderboardEntry(string name, int fish, int kills, int score)
        {
            this.name = name;
            this.fish = fish;
            this.kills = kills;
            this.score = score;
        }
    }

    // The top 10 runs, best first. Anything that falls below 10th place is deleted.
    // Plain C# so tests can run it, and [Serializable] so it can be saved as JSON.
    [Serializable]
    public class Leaderboard
    {
        public const int MaxEntries = 10;
        public const int NameLength = 5;
        public const string DefaultName = "DUKE";   // used when the name is left blank

        public List<LeaderboardEntry> entries = new List<LeaderboardEntry>();

        public int Count => entries.Count;

        // Would this score make the top 10? Scores of 0 or less never count.
        // On a full board you have to beat 10th place, not just tie it.
        public bool Qualifies(int score)
        {
            if (score <= 0) return false;
            if (entries.Count < MaxEntries) return true;
            return score > entries[entries.Count - 1].score;
        }

        // Adds a run. Returns its place (0 = 1st), or -1 if it didn't make the top 10.
        // A tie goes below the score that was there first.
        public int Add(string name, int fish, int kills, int score)
        {
            if (!Qualifies(score)) return -1;

            int place = 0;
            while (place < entries.Count && entries[place].score >= score) place++;

            entries.Insert(place, new LeaderboardEntry(CleanName(name), Math.Max(0, fish), Math.Max(0, kills), score));

            if (entries.Count > MaxEntries)
                entries.RemoveRange(MaxEntries, entries.Count - MaxEntries);   // delete everything below 10th
            return place;
        }

        // Up to 5 letters or numbers, uppercase. Symbols are removed. Blank becomes DUKE.
        public static string CleanName(string name)
        {
            var clean = new StringBuilder();
            if (name != null)
            {
                foreach (char c in name)
                {
                    if (!char.IsLetterOrDigit(c)) continue;
                    clean.Append(char.ToUpperInvariant(c));
                    if (clean.Length == NameLength) break;
                }
            }
            return clean.Length == 0 ? DefaultName : clean.ToString();
        }

        // After loading a save: drop broken entries, fix bad values, sort best first, keep the top 10
        public void Repair()
        {
            if (entries == null) entries = new List<LeaderboardEntry>();

            entries = entries.Where(e => e != null && e.score > 0)
                             .OrderByDescending(e => e.score)
                             .Take(MaxEntries)
                             .ToList();

            foreach (LeaderboardEntry e in entries)
            {
                e.name = CleanName(e.name);
                e.fish = Math.Max(0, e.fish);
                e.kills = Math.Max(0, e.kills);
            }
        }
    }
}