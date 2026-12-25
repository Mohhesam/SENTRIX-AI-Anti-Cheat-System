using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace SENTRXAI_Dashboard.Services
{
    public class PlayerStats
    {
        [JsonProperty("playerName")] public string PlayerName { get; set; }
        [JsonProperty("kills")] public int Kills { get; set; }
        [JsonProperty("deaths")] public int Deaths { get; set; }
        [JsonProperty("headshots")] public int Headshots { get; set; }
        [JsonProperty("favWeapon")] public string FavWeapon { get; set; }
        [JsonProperty("matches")] public int Matches { get; set; }
        [JsonProperty("lastUpdated")] public string LastUpdated { get; set; }

        [JsonProperty("kd")]
        public double Kd { get { return Math.Round(Deaths > 0 ? (double)Kills / Deaths : Kills, 2); } }

        [JsonProperty("hsRatio")]
        public double HsRatio { get { return Kills > 0 ? Math.Round(100.0 * Headshots / Kills, 1) : 0; } }
    }

    public class MatchEntry
    {
        public string Map { get; set; }
        public string Weapon { get; set; }
        public string Duration { get; set; }
        public string Date { get; set; }
    }

    public class KillEvent
    {
        public string MatchId { get; set; }
        public double TimeSeconds { get; set; }
    }

    /// <summary>Reads the CSV files that the modified AssaultCube build writes.</summary>
    public class GameFiles
    {
        private readonly string eventsPath;
        private readonly string matchesPath;
        private readonly string username;

        public GameFiles(string dataFolder, string username)
        {
            this.username = username;
            eventsPath = Path.Combine(dataFolder, "events_" + username + ".csv");
            matchesPath = Path.Combine(dataFolder, "matches_" + username + ".csv");
            TelemetryPath = Path.Combine(dataFolder, "telemetry.csv");
        }

        public string TelemetryPath { get; private set; }

        public PlayerStats ReadStats()
        {
            // Columns: event_id, match_id, player_id, event_type, event_timestamp_sec, weapon, ...
            List<string[]> events = ReadRows(eventsPath, 6);

            return new PlayerStats
            {
                PlayerName = username,
                Kills = Count(events, "kill"),
                Deaths = Count(events, "death"),
                Headshots = Count(events, "headshot"),
                FavWeapon = MostUsedWeapon(events) ?? "-",
                Matches = ReadRows(matchesPath, 9).Count,
                LastUpdated = DateTime.UtcNow.ToString("o")
            };
        }

        public List<MatchEntry> ReadLastMatches(int count)
        {
            // Columns: match_id, player_id, class, cheat_type, video_filename, video_path,
            //          map_name, primary_weapon, duration_sec, fps, resolution, recording_date, ...
            List<string[]> events = ReadRows(eventsPath, 6);
            List<string[]> matches = ReadRows(matchesPath, 9);

            return matches
                .Skip(Math.Max(0, matches.Count - count))
                .Reverse()
                .Select(row => new MatchEntry
                {
                    Map = row[6],
                    Weapon = MostUsedWeapon(events.Where(e => e[1] == row[0])) ?? row[7],
                    Duration = TimeSpan.FromSeconds(ParseNumber(row[8])).ToString(@"mm\:ss"),
                    Date = row.Length > 11 ? row[11] : "-"
                })
                .ToList();
        }

        /// <summary>Kill/death ratio of each of the last matches, oldest first.</summary>
        public List<double> ReadKdPerMatch(int count)
        {
            List<string[]> events = ReadRows(eventsPath, 6);
            List<string[]> matches = ReadRows(matchesPath, 9);

            return matches
                .Skip(Math.Max(0, matches.Count - count))
                .Select(match =>
                {
                    List<string[]> own = events.Where(e => e[1] == match[0]).ToList();
                    int kills = Count(own, "kill");
                    int deaths = Count(own, "death");
                    return deaths > 0 ? (double)kills / deaths : kills;
                })
                .ToList();
        }

        public List<KillEvent> ReadKills()
        {
            return ReadRows(eventsPath, 6)
                .Where(row => IsType(row, "kill"))
                .Select(row => new KillEvent { MatchId = row[1], TimeSeconds = ParseNumber(row[4]) })
                .ToList();
        }

        private static string MostUsedWeapon(IEnumerable<string[]> events)
        {
            return events
                .Where(row => IsType(row, "kill"))
                .GroupBy(row => row[5])
                .OrderByDescending(group => group.Count())
                .Select(group => group.Key)
                .FirstOrDefault();
        }

        private static int Count(List<string[]> events, string type)
        {
            return events.Count(row => IsType(row, type));
        }

        private static bool IsType(string[] row, string type)
        {
            return row[3].Equals(type, StringComparison.OrdinalIgnoreCase);
        }

        private static double ParseNumber(string text)
        {
            double value;
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        // The game keeps these files open, so they are read with shared access.
        private static List<string[]> ReadRows(string path, int minimumColumns)
        {
            var rows = new List<string[]>();
            if (!File.Exists(path)) return rows;

            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                reader.ReadLine();
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    string[] columns = line.Split(',').Select(c => c.Trim()).ToArray();
                    if (columns.Length >= minimumColumns) rows.Add(columns);
                }
            }
            return rows;
        }
    }
}
