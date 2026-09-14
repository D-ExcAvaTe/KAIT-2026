using System;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>Writes one row per completed trial and keeps the output reproducible.</summary>
public static class BoidsExperimentCsvExporter
{
    public const string RawFileName = "boids_sensitivity_raw.csv";

    public static string RawOutputPath
    {
        get
        {
#if UNITY_EDITOR
            return Path.Combine(Application.dataPath, "Experiments/BoidsSensitivity/Results", RawFileName);
#else
            return Path.Combine(Application.persistentDataPath, "BoidsSensitivity", RawFileName);
#endif
        }
    }

    public static void Append(
        BoidsExperimentConfigurationElement configuration,
        int runIndex,
        uint randomSeed,
        BoidsExperimentRunState run,
        BoidsExperimentMetrics metrics)
    {
        string path = RawOutputPath;
        string directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        if (!File.Exists(path) || new FileInfo(path).Length == 0)
            File.WriteAllText(path, Header + Environment.NewLine);

        int initialCount = Math.Max(1, metrics.InitialAgentCount > 0
            ? metrics.InitialAgentCount
            : run.AgentCount);
        double meanOverlap = metrics.SampleCount > 0
            ? metrics.OverlapRateSum / metrics.SampleCount * 100d
            : 0d;
        double meanNearest = metrics.NearestNeighborSampleCount > 0
            ? metrics.NearestNeighborDistanceSum / metrics.NearestNeighborSampleCount
            : 0d;
        double meanAlignment = metrics.AlignmentSampleCount > 0
            ? metrics.AlignmentScoreSum / metrics.AlignmentSampleCount
            : 0d;
        double meanHeading = metrics.HeadingChangeSampleCount > 0
            ? metrics.HeadingChangeSum / metrics.HeadingChangeSampleCount
            : 0d;
        double headingVariance = metrics.HeadingChangeSampleCount > 0
            ? metrics.HeadingChangeSquaredSum / metrics.HeadingChangeSampleCount - meanHeading * meanHeading
            : 0d;
        double headingSd = Math.Sqrt(Math.Max(0d, headingVariance));
        double completionRate = (double)metrics.CompletedAgentCount / initialCount * 100d;
        double meanGoalTime = metrics.CompletedAgentCount > 0
            ? metrics.GoalTimeSum / metrics.CompletedAgentCount
            : 0d;
        double meanTravelDistance = metrics.TravelDistanceSum / initialCount;

        string[] fields =
        {
            configuration.ConfigurationID.ToString(),
            runIndex.ToString(CultureInfo.InvariantCulture),
            randomSeed.ToString(CultureInfo.InvariantCulture),
            Format(configuration.SeparationWeight),
            Format(configuration.AlignmentWeight),
            Format(configuration.CohesionWeight),
            Format(configuration.FlowWeight),
            Format(configuration.AvoidanceWeight),
            Format(meanOverlap),
            Format(metrics.MaxOverlapRate * 100d),
            Format(meanNearest),
            Format(meanAlignment),
            Format(meanHeading),
            Format(headingSd),
            Format(completionRate),
            Format(meanGoalTime),
            Format(meanTravelDistance)
        };
        File.AppendAllText(path, string.Join(",", fields) + Environment.NewLine);
    }

    public static void Reset()
    {
        string path = RawOutputPath;
        string directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);
        File.WriteAllText(path, Header + Environment.NewLine);
    }

    private static string Format(double value)
        => value.ToString("0.######", CultureInfo.InvariantCulture);

    private const string Header =
        "ConfigurationID,RunIndex,RandomSeed,SeparationWeight,AlignmentWeight,CohesionWeight,FlowWeight,AvoidanceWeight," +
        "MeanOverlapRate,MaxOverlapRate,MeanNearestNeighborDistance,MeanAlignmentScore,MeanHeadingChange," +
        "HeadingChangeSD,CompletionRate,MeanGoalTime,MeanTravelDistance";
}
