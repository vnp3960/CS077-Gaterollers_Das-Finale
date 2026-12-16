#if UNITY_PIPELINE_AVAILABLE && UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Unity.Pipeline.Commands;
using Unity.Services.Leaderboards.Authoring.Core.Model;
using Unity.Services.Leaderboards.Editor.Authoring.Model;
using UnityEditor;

namespace Unity.Services.Leaderboards.Editor.Authoring
{
    static class LeaderboardsEditorCliCommands
    {
        [CliGroupCommand(LeaderboardsCliConstants.Group,
            "Create a Leaderboard configuration (.lb) deployment asset. Tiering and reset are only written when their options are provided.")]
        public static CreatedConfigDto CreateConfig(
            [CliArg("path", "Project-relative asset path (the Assets/ prefix and .lb extension are optional). Defaults to Assets/leaderboard_config.lb")] string path = null,
            [CliArg("sort-order", "The sort order: Asc or Desc (optional, defaults to Asc)")] string sortOrder = null,
            [CliArg("update-type", "The update type: KeepBest, KeepLatest or Aggregate (optional, defaults to KeepBest)")] string updateType = null,
            [CliArg("bucket-size", "Bucket size (optional non-negative integer; omitted when not provided)")] string bucketSize = null,
            [CliArg("tiering-strategy", "Tiering strategy: Score, Rank or Percent. Required with --tiers; no tiering is written otherwise.")] string tieringStrategy = null,
            [CliArg("tiers", "Comma-separated tier ladder as 'id[:cutoff]', highest first, e.g. 'Gold:200,Silver:100,Bronze'. Cutoff may be omitted for the lowest tier. No tiering is written when omitted.")] string tiers = null,
            [CliArg("reset-schedule", "Reset cron schedule, e.g. '0 12 1 * *'. No reset is written when omitted.")] string resetSchedule = null,
            [CliArg("reset-start", "Reset start date/time (ISO, e.g. 2026-01-31 or 2026-01-31T12:00). Required with --reset-schedule and must be in the future.")] string resetStart = null,
            [CliArg("reset-archive", "Whether a reset archives the previous period: true or false. Requires --reset-schedule.")] string resetArchive = null)
        {
            var assetPath = PrepareConfigPath(path, "leaderboard_config", LeaderboardAssetsExtensions.configExtension);

            var id = Path.GetFileNameWithoutExtension(assetPath);
            if (!Regex.IsMatch(id, LeaderboardsCliConstants.LeaderboardIdPattern))
                throw new ArgumentException($"'{id}' is not a valid leaderboard ID. IDs may only contain letters, numbers, dashes and underscores. Choose a --path whose file name meets this restriction.");

            var config = new EditorLeaderboardConfig(id)
            {
                Path = null,
                SortOrder = ParseSortOrder(sortOrder),
                UpdateType = ParseUpdateType(updateType),
                TieringConfig = BuildTieringConfig(tieringStrategy, tiers),
                ResetConfig = BuildResetConfig(resetSchedule, resetStart, resetArchive),
            };

            if (!string.IsNullOrWhiteSpace(bucketSize))
            {
                if (!int.TryParse(bucketSize.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedBucketSize) || parsedBucketSize < 0)
                    throw new ArgumentException($"'{bucketSize}' is not a valid bucket size. Expected a non-negative integer.");
                config.BucketSize = parsedBucketSize;
            }

            var settings = new JsonSerializerSettings()
            {
                Converters = { new StringEnumConverter() },
                Formatting = Formatting.Indented,
                DefaultValueHandling = DefaultValueHandling.IgnoreAndPopulate
            };
            var content = JsonConvert.SerializeObject(config, settings);

            return WriteConfig(assetPath, content, "LeaderboardConfig");
        }

        static SortOrder ParseSortOrder(string sortOrder)
        {
            if (string.IsNullOrWhiteSpace(sortOrder))
                return SortOrder.Asc;
            if (!Enum.TryParse<SortOrder>(sortOrder.Trim(), ignoreCase: true, out var parsed) || !Enum.IsDefined(typeof(SortOrder), parsed))
            {
                var valid = string.Join(", ", Enum.GetNames(typeof(SortOrder)));
                throw new ArgumentException($"'{sortOrder}' is not a valid sort order. Valid values: {valid}.");
            }
            return parsed;
        }

        static UpdateType ParseUpdateType(string updateType)
        {
            if (string.IsNullOrWhiteSpace(updateType))
                return UpdateType.KeepBest;
            if (!Enum.TryParse<UpdateType>(updateType.Trim(), ignoreCase: true, out var parsed) || !Enum.IsDefined(typeof(UpdateType), parsed))
            {
                var valid = string.Join(", ", Enum.GetNames(typeof(UpdateType)));
                throw new ArgumentException($"'{updateType}' is not a valid update type. Valid values: {valid}.");
            }
            return parsed;
        }

        static TieringConfig BuildTieringConfig(string strategy, string tiers)
        {
            var hasStrategy = !string.IsNullOrWhiteSpace(strategy);
            var hasTiers = !string.IsNullOrWhiteSpace(tiers);
            if (!hasStrategy && !hasTiers)
                return null;
            if (!hasTiers)
                throw new ArgumentException("--tiering-strategy was provided without --tiers. Provide the tier ladder or omit both.");
            if (!hasStrategy)
                throw new ArgumentException("--tiers was provided without --tiering-strategy. Provide Score, Rank or Percent.");
            if (!Enum.TryParse<Strategy>(strategy.Trim(), ignoreCase: true, out var parsedStrategy) || !Enum.IsDefined(typeof(Strategy), parsedStrategy))
            {
                var valid = string.Join(", ", Enum.GetNames(typeof(Strategy)));
                throw new ArgumentException($"'{strategy}' is not a valid tiering strategy. Valid values: {valid}.");
            }
            return new TieringConfig
            {
                Strategy = parsedStrategy,
                Tiers = ParseTiers(tiers),
            };
        }

        static List<Tier> ParseTiers(string tiers)
        {
            var result = new List<Tier>();
            foreach (var raw in tiers.Split(','))
            {
                var entry = raw.Trim();
                if (entry.Length == 0)
                    continue;
                var parts = entry.Split(':');
                if (parts.Length > 2)
                    throw new ArgumentException($"Invalid tier '{entry}'. Expected 'id' or 'id:cutoff'.");
                var tierId = parts[0].Trim();
                if (tierId.Length == 0)
                    throw new ArgumentException($"Invalid tier '{entry}'. Tier id cannot be empty.");
                var tier = new Tier { Id = tierId };
                if (parts.Length == 2 && parts[1].Trim().Length > 0)
                {
                    if (!double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var cutoff))
                        throw new ArgumentException($"Invalid cutoff '{parts[1].Trim()}' for tier '{tierId}'. Expected a number.");
                    tier.Cutoff = cutoff;
                }
                result.Add(tier);
            }
            if (result.Count == 0)
                throw new ArgumentException("--tiers did not contain any valid entries.");

            var missingCutoffCount = 0;
            for (var i = 0; i < result.Count; i++)
            {
                if (result[i].Cutoff.HasValue)
                    continue;
                missingCutoffCount++;
                if (i != result.Count - 1)
                    throw new ArgumentException($"Tier '{result[i].Id}' omits a cutoff but is not the lowest tier. Only the lowest (last) tier may omit its cutoff.");
            }
            if (missingCutoffCount != 1)
                throw new ArgumentException($"Exactly one tier must omit its cutoff (the lowest tier), but {missingCutoffCount} tiers omit it. Provide a cutoff for every tier except the last.");

            return result;
        }

        static ResetConfig BuildResetConfig(string schedule, string start, string archive)
        {
            var hasSchedule = !string.IsNullOrWhiteSpace(schedule);
            var hasStart = !string.IsNullOrWhiteSpace(start);
            var hasArchive = !string.IsNullOrWhiteSpace(archive);
            if (!hasSchedule)
            {
                if (hasStart || hasArchive)
                    throw new ArgumentException("--reset-start and --reset-archive require --reset-schedule.");
                return null;
            }
            if (!hasStart)
                throw new ArgumentException("--reset-schedule requires --reset-start. Provide a future reset start date/time, e.g. 2026-01-31.");
            if (!DateTime.TryParse(start.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedStart))
                throw new ArgumentException($"'{start}' is not a valid reset start date. Expected an ISO date/time, e.g. 2026-01-31 or 2026-01-31T12:00.");
            if (parsedStart <= DateTime.Now)
                throw new ArgumentException($"'{start}' must be a reset start in the future. The service requires the first reset to occur later than the deployment time.");
            var reset = new ResetConfig { Schedule = schedule.Trim(), Start = parsedStart };
            if (hasArchive)
            {
                if (!bool.TryParse(archive.Trim(), out var parsedArchive))
                    throw new ArgumentException($"'{archive}' is not a valid value for --reset-archive. Use true or false.");
                reset.Archive = parsedArchive;
            }
            return reset;
        }

        static CreatedConfigDto WriteConfig(string assetPath, string content, string type)
        {
            File.WriteAllText(Path.GetFullPath(assetPath), content);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            return new CreatedConfigDto { Type = type, Path = assetPath };
        }

        static string PrepareConfigPath(string path, string defaultName, string extension)
        {
            if (string.IsNullOrWhiteSpace(path))
                path = defaultName;

            path = path.Replace('\\', '/').Trim().TrimStart('/');
            if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) &&
                !path.Equals("Assets", StringComparison.OrdinalIgnoreCase))
            {
                path = "Assets/" + path;
            }

            if (!path.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                path += extension;

            var folder = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(folder))
                CreateFolderRecursive(folder);

            return AssetDatabase.GenerateUniqueAssetPath(path);
        }

        static void CreateFolderRecursive(string assetsFolder)
        {
            if (AssetDatabase.IsValidFolder(assetsFolder))
                return;

            var parent = Path.GetDirectoryName(assetsFolder)?.Replace('\\', '/');
            var name = Path.GetFileName(assetsFolder);
            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(name))
                throw new ArgumentException($"Invalid asset folder path '{assetsFolder}'.");

            if (!AssetDatabase.IsValidFolder(parent))
                CreateFolderRecursive(parent);

            AssetDatabase.CreateFolder(parent, name);
        }

        /// <summary>Result of creating a config-as-code deployment asset.</summary>
        public class CreatedConfigDto
        {
            public string Type { get; set; }
            public string Path { get; set; }
        }
    }
}
#endif
