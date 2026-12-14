using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Services.Core;
using Unity.Services.Authentication;
using Unity.Services.Leaderboards;
using Unity.Services.Leaderboards.Models;
using PilotCat.Core;
using CoreLeaderboardEntry = PilotCat.Core.LeaderboardEntry;

public static class CloudLeaderboardService
{
    public const string LeaderboardId = "pilot_cat_high_scores";

    [Serializable]
    private struct RunMetadata
    {
        public int fish;
        public int kills;
    }

    public static async Task EnsureReadyAsync()
    {
        if (UnityServices.State != ServicesInitializationState.Initialized)
        {
            await UnityServices.InitializeAsync();
        }

        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }
    }

    public static async Task<List<CoreLeaderboardEntry>> GetTopEntriesAsync(int limit = 10)
    {
        var results = new List<CoreLeaderboardEntry>();

        try
        {
            await EnsureReadyAsync();

            var options = new GetScoresOptions
            {
                Offset = 0,
                Limit = limit,
                IncludeMetadata = true
            };

            LeaderboardScoresPage page = await LeaderboardsService.Instance.GetScoresAsync(LeaderboardId, options);
            if (page?.Results == null) return results;

            foreach (var item in page.Results)
            {
                int fish = 0;
                int kills = 0;

                if (!string.IsNullOrEmpty(item.Metadata))
                {
                    try
                    {
                        RunMetadata meta = JsonUtility.FromJson<RunMetadata>(item.Metadata);
                        fish = meta.fish;
                        kills = meta.kills;
                    }
                    catch
                    {
                        // Ignore malformed metadata so one bad row doesn't break the board
                    }
                }

                string cleanName = FormatDisplayName(item.PlayerName);
                int scoreValue = Mathf.RoundToInt((float)item.Score);

                results.Add(new CoreLeaderboardEntry
                {
                    name = cleanName,
                    fish = fish,
                    kills = kills,
                    score = scoreValue
                });
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to load cloud leaderboard: " + e.Message);
        }

        return results;
    }

    public static async Task<int> SubmitScoreAsync(string playerName, int fish, int kills, int score)
    {
        try
        {
            await EnsureReadyAsync();

            string formattedName = FormatDisplayName(playerName);
            if (!string.IsNullOrEmpty(formattedName))
            {
                await AuthenticationService.Instance.UpdatePlayerNameAsync(formattedName);
            }

            var metadata = new Dictionary<string, object>
            {
                { "fish", fish },
                { "kills", kills }
            };

            var options = new AddPlayerScoreOptions
            {
                Metadata = metadata
            };

            Unity.Services.Leaderboards.Models.LeaderboardEntry entry =
                await LeaderboardsService.Instance.AddPlayerScoreAsync(LeaderboardId, score, options);

            return entry != null ? entry.Rank : -1; // UGS Rank is 0-based
        }
        catch (Exception e)
        {
            Debug.LogWarning("Failed to submit score to cloud leaderboard: " + e.Message);
            return -1;
        }
    }

    static string FormatDisplayName(string rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName)) return "PILOT";

        // Unity Authentication player names strip '#' suffixes when returned in PlayerName
        string baseName = rawName.Split('#')[0].Trim().ToUpperInvariant();
        if (baseName.Length > Leaderboard.NameLength)
        {
            baseName = baseName.Substring(0, Leaderboard.NameLength);
        }
        return string.IsNullOrEmpty(baseName) ? "PILOT" : baseName;
    }
}