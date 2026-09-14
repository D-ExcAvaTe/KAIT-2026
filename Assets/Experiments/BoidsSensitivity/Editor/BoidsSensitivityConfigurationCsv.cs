#if UNITY_EDITOR
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>Exports the unique 21-row matrix used by the baked experiment.</summary>
public static class BoidsSensitivityConfigurationCsv
{
    public static void Write(BoidsExperimentConfig config, string relativePath)
    {
        if (config == null) return;

        BoidsExperimentConfigDefaults d = config.ToDefaults();
        StringBuilder csv = new StringBuilder();
        csv.AppendLine("ConfigurationID,RunIndex,RandomSeed,AgentCount,SimulationDuration,WarmupDuration,SeparationWeight,AlignmentWeight,CohesionWeight,FlowWeight,AvoidanceWeight");
        Add(csv, "BASELINE", d, 1f, d.SeparationWeight, d.AlignmentWeight, d.CohesionWeight, d.FlowWeight, d.AvoidanceWeight);
        if (config.prototypeOnly)
        {
            Add(csv, "SEP_0", d, 0f, 0f, d.AlignmentWeight, d.CohesionWeight, d.FlowWeight, d.AvoidanceWeight);
            Add(csv, "SEP_16", d, d.SeparationWeight * 2f, d.SeparationWeight * 2f, d.AlignmentWeight, d.CohesionWeight, d.FlowWeight, d.AvoidanceWeight);
        }
        else
        {
            AddForce(csv, "SEP", d, BoidsExperimentForce.Separation, new[] { 0f, d.SeparationWeight * 0.5f, d.SeparationWeight, d.SeparationWeight * 1.5f, d.SeparationWeight * 2f });
            AddForce(csv, "ALIGN", d, BoidsExperimentForce.Alignment, new[] { 0f, d.AlignmentWeight * 0.5f, d.AlignmentWeight, d.AlignmentWeight * 1.5f, d.AlignmentWeight * 2f });
            AddForce(csv, "COH", d, BoidsExperimentForce.Cohesion, new[] { 0f, d.CohesionWeight * 0.5f, d.CohesionWeight, d.CohesionWeight * 1.5f, d.CohesionWeight * 2f });
            AddForce(csv, "FLOW", d, BoidsExperimentForce.Flow, new[] { 0f, d.FlowWeight * 0.5f, d.FlowWeight, d.FlowWeight * 1.5f, d.FlowWeight * 2f });
            AddForce(csv, "AVOID", d, BoidsExperimentForce.Avoidance, new[] { 0f, d.AvoidanceWeight * 0.5f, d.AvoidanceWeight, d.AvoidanceWeight * 1.5f, d.AvoidanceWeight * 2f });
        }

        string absolutePath = Path.Combine(Application.dataPath, relativePath.Replace("Assets/", string.Empty));
        Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
        File.WriteAllText(absolutePath, csv.ToString());
    }

    private static void AddForce(StringBuilder csv, string prefix, BoidsExperimentConfigDefaults d, BoidsExperimentForce force, float[] values)
    {
        foreach (float value in values)
        {
            float baselineValue = force == BoidsExperimentForce.Separation ? d.SeparationWeight
                : force == BoidsExperimentForce.Alignment ? d.AlignmentWeight
                : force == BoidsExperimentForce.Cohesion ? d.CohesionWeight
                : force == BoidsExperimentForce.Flow ? d.FlowWeight
                : d.AvoidanceWeight;
            if (Mathf.Abs(value - baselineValue) < 0.0001f)
                continue;
            float separation = force == BoidsExperimentForce.Separation ? value : d.SeparationWeight;
            float alignment = force == BoidsExperimentForce.Alignment ? value : d.AlignmentWeight;
            float cohesion = force == BoidsExperimentForce.Cohesion ? value : d.CohesionWeight;
            float flow = force == BoidsExperimentForce.Flow ? value : d.FlowWeight;
            float avoidance = force == BoidsExperimentForce.Avoidance ? value : d.AvoidanceWeight;
            Add(csv, prefix + "_" + IdValue(value), d, value, separation, alignment, cohesion, flow, avoidance);
        }
    }

    private static void Add(StringBuilder csv, string id, BoidsExperimentConfigDefaults d, float varied, float separation, float alignment, float cohesion, float flow, float avoidance)
    {
        csv.Append(id).Append(",0,").Append(d.FirstSeed.ToString(CultureInfo.InvariantCulture)).Append(',')
            .Append(d.AgentCount.ToString(CultureInfo.InvariantCulture)).Append(',')
            .Append(d.MeasurementDuration.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
            .Append(d.WarmupDuration.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
            .Append(separation.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
            .Append(alignment.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
            .Append(cohesion.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
            .Append(flow.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
            .Append(avoidance.ToString("0.###", CultureInfo.InvariantCulture)).AppendLine();
    }

    private static string IdValue(float value)
        => value.ToString("0.##", CultureInfo.InvariantCulture).Replace(".", string.Empty);
}
#endif
