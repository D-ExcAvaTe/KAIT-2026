#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Aggregates the raw trial CSV into mean ± SD values for paper tables and
/// plotting. It intentionally does not infer an "optimal" weight.
/// </summary>
public static class BoidsSensitivityResultsProcessor
{
    private const string ResultsFolder = "Assets/Experiments/BoidsSensitivity/Results";
    private const string RawName = ResultsFolder + "/boids_sensitivity_raw.csv";
    private const string SummaryName = ResultsFolder + "/boids_sensitivity_summary.csv";

    [MenuItem("Experiments/Boids Sensitivity/Process Results CSV")]
    public static void Process()
    {
        string rawPath = AssetPath(RawName);
        if (!File.Exists(rawPath))
        {
            EditorUtility.DisplayDialog("Boids sensitivity results", "No raw result file was found yet:\n" + RawName, "OK");
            return;
        }

        string[] lines = File.ReadAllLines(rawPath);
        Dictionary<string, List<Row>> groups = new Dictionary<string, List<Row>>();
        for (int i = 1; i < lines.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            string[] values = lines[i].Split(',');
            if (values.Length < 17) continue;
            Row row = Row.Parse(values);
            if (!groups.TryGetValue(row.ConfigurationID, out List<Row> rows))
            {
                rows = new List<Row>();
                groups.Add(row.ConfigurationID, rows);
            }
            rows.Add(row);
        }

        List<string> ids = new List<string>(groups.Keys);
        ids.Sort(StringComparer.Ordinal);
        StringBuilder output = new StringBuilder();
        output.AppendLine("ConfigurationID,N,SeparationWeight,AlignmentWeight,CohesionWeight,FlowWeight,AvoidanceWeight," +
                          "MeanOverlapRate,SDOverlapRate,MeanMaxOverlapRate,SDMaxOverlapRate," +
                          "MeanNearestNeighborDistance,SDNearestNeighborDistance," +
                          "MeanAlignmentScore,SDAlignmentScore,MeanHeadingChange,SDHeadingChange," +
                          "MeanCompletionRate,SDCompletionRate,MeanGoalTime,SDGoalTime,MeanTravelDistance,SDTravelDistance");

        foreach (string id in ids)
        {
            List<Row> rows = groups[id];
            Row first = rows[0];
            output.Append(id).Append(',').Append(rows.Count).Append(',')
                .Append(F(first.SeparationWeight)).Append(',').Append(F(first.AlignmentWeight)).Append(',')
                .Append(F(first.CohesionWeight)).Append(',').Append(F(first.FlowWeight)).Append(',')
                .Append(F(first.AvoidanceWeight)).Append(',')
                .Append(Stats(rows, r => r.MeanOverlapRate)).Append(',')
                .Append(Stats(rows, r => r.MeanOverlapRate, true)).Append(',')
                .Append(Stats(rows, r => r.MaxOverlapRate)).Append(',')
                .Append(Stats(rows, r => r.MaxOverlapRate, true)).Append(',')
                .Append(Stats(rows, r => r.MeanNearestNeighborDistance)).Append(',')
                .Append(Stats(rows, r => r.MeanNearestNeighborDistance, true)).Append(',')
                .Append(Stats(rows, r => r.MeanAlignmentScore)).Append(',')
                .Append(Stats(rows, r => r.MeanAlignmentScore, true)).Append(',')
                .Append(Stats(rows, r => r.MeanHeadingChange)).Append(',')
                .Append(Stats(rows, r => r.MeanHeadingChange, true)).Append(',')
                .Append(Stats(rows, r => r.CompletionRate)).Append(',')
                .Append(Stats(rows, r => r.CompletionRate, true)).Append(',')
                .Append(Stats(rows, r => r.MeanGoalTime)).Append(',')
                .Append(Stats(rows, r => r.MeanGoalTime, true)).Append(',')
                .Append(Stats(rows, r => r.MeanTravelDistance)).Append(',')
                .Append(Stats(rows, r => r.MeanTravelDistance, true)).AppendLine();
        }

        string summaryPath = AssetPath(SummaryName);
        Directory.CreateDirectory(Path.GetDirectoryName(summaryPath));
        File.WriteAllText(summaryPath, output.ToString());
        AssetDatabase.Refresh();
        Debug.Log("[BoidsSensitivity] Wrote " + SummaryName);
    }

    private static string Stats(List<Row> rows, Func<Row, double> selector, bool standardDeviation = false)
    {
        double mean = 0d;
        foreach (Row row in rows) mean += selector(row);
        mean /= rows.Count;
        if (!standardDeviation) return F(mean);
        if (rows.Count < 2) return "0";
        double squared = 0d;
        foreach (Row row in rows)
        {
            double difference = selector(row) - mean;
            squared += difference * difference;
        }
        return F(Math.Sqrt(squared / (rows.Count - 1)));
    }

    private static string F(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);

    private static string AssetPath(string assetPath)
        => Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length).Replace('/', Path.DirectorySeparatorChar));

    private struct Row
    {
        public string ConfigurationID;
        public double SeparationWeight, AlignmentWeight, CohesionWeight, FlowWeight, AvoidanceWeight;
        public double MeanOverlapRate, MaxOverlapRate, MeanNearestNeighborDistance, MeanAlignmentScore, MeanHeadingChange;
        public double CompletionRate, MeanGoalTime, MeanTravelDistance;

        public static Row Parse(string[] v)
        {
            double D(int index) => double.Parse(v[index], CultureInfo.InvariantCulture);
            return new Row
            {
                ConfigurationID = v[0],
                SeparationWeight = D(3),
                AlignmentWeight = D(4),
                CohesionWeight = D(5),
                FlowWeight = D(6),
                AvoidanceWeight = D(7),
                MeanOverlapRate = D(8),
                MaxOverlapRate = D(9),
                MeanNearestNeighborDistance = D(10),
                MeanAlignmentScore = D(11),
                MeanHeadingChange = D(12),
                CompletionRate = D(14),
                MeanGoalTime = D(15),
                MeanTravelDistance = D(16)
            };
        }
    }
}
#endif
