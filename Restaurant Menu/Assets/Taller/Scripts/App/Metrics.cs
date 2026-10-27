using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Taller
{
    [Serializable]
    public class LevelRecord
    {
        public int level;
        public float seconds;
        public int hints;
        public int helps;
        public int faults;
        public int attempts;
        public int score;
        public int stars;
        public string date;

        /// <summary>Solved without being handed the full answer: fewer than all hints and no "do it for me".</summary>
        public bool Unaided => helps == 0 && hints < Levels.All[level - 1].hints.Length;
    }

    [Serializable]
    class MetricsData
    {
        public int confidenceBefore;
        public int confidenceAfter;
        public List<LevelRecord> records = new List<LevelRecord>();
    }

    /// <summary>
    /// What the proposal says to measure: confidence before and after (1 to 5), diagnosis success without the full answer,
    /// safety faults per level, and time to finish. Stored on the phone so a test session can be exported.
    /// </summary>
    public static class Metrics
    {
        static MetricsData data;
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "taller_metrics.json");

        static MetricsData Data
        {
            get
            {
                if (data != null) return data;
                try { data = File.Exists(Path) ? JsonUtility.FromJson<MetricsData>(File.ReadAllText(Path)) : null; }
                catch (Exception) { data = null; }
                return data ??= new MetricsData();
            }
        }

        static void Save()
        {
            try { File.WriteAllText(Path, JsonUtility.ToJson(Data, true)); }
            catch (Exception e) { Debug.LogWarning("Taller: cannot save metrics: " + e.Message); }
        }

        public static int ConfidenceBefore => Data.confidenceBefore;
        public static int ConfidenceAfter => Data.confidenceAfter;
        public static IReadOnlyList<LevelRecord> Records => Data.records;

        public static void SetConfidence(bool before, int value)
        {
            if (before) Data.confidenceBefore = value; else Data.confidenceAfter = value;
            Save();
        }

        public static void Add(LevelRecord record)
        {
            record.date = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            Data.records.Add(record);
            if (Data.records.Count > 200) Data.records.RemoveAt(0);
            Save();
        }

        public static void Reset()
        {
            data = new MetricsData();
            Save();
        }

        /// <summary>Latest record of each level.</summary>
        public static List<LevelRecord> Latest() =>
            Data.records.GroupBy(r => r.level).Select(g => g.Last()).OrderBy(r => r.level).ToList();

        public static string Csv()
        {
            var sb = new StringBuilder();
            sb.AppendLine("confidence_before," + Data.confidenceBefore);
            sb.AppendLine("confidence_after," + Data.confidenceAfter);
            sb.AppendLine("date,level,seconds,hints,helps,safety_faults,attempts,score,stars,unaided");
            foreach (var r in Data.records)
                sb.AppendLine($"{r.date},{r.level},{r.seconds:0},{r.hints},{r.helps},{r.faults},{r.attempts},{r.score},{r.stars},{(r.Unaided ? 1 : 0)}");
            return sb.ToString();
        }

        public static string FilePath => Path;
    }
}
