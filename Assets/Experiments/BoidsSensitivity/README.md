# Boids weight sensitivity experiment

This folder implements the controlled OFAT experiment described in
`boids_sensitivity_ablation_plan.md`.

## Setup

1. Open the Unity project.
2. Use `Experiments > Boids Sensitivity > Create Test Scene`.
3. Open `Assets/Experiments/BoidsSensitivity/Scenes/BoidsSensitivityTest.unity`.
4. For the first smoke test, enable `prototypeOnly` on
   `Assets/Experiments/BoidsSensitivity/Configs/BoidsSensitivityConfig.asset`.
   This runs `SEP_0`, `BASELINE`, and `SEP_16` with the same seeds.
5. Disable `prototypeOnly` for the full 21-configuration matrix.
6. Press Play. The runner uses seeds `1001` through `1010` for each
   configuration by default and writes one row per trial to
   `Assets/Experiments/BoidsSensitivity/Results/boids_sensitivity_raw.csv`.
7. Use `Experiments > Boids Sensitivity > Process Results CSV` to create
   `boids_sensitivity_summary.csv` containing mean and sample SD per condition.

## Runtime preset demo

When the experiment scene is running, the preset panel appears in the upper
left. `Baseline` and the five `Too Much ...` buttons stop the automated OFAT
runner, apply the selected weights, destroy the current tagged flock, and
respawn the configured agent count with the same seed. This is an interactive
behavior demo; preset clicks are not appended to the ablation CSV.

The orange runtime goal marker can be clicked or dragged across the ground.
Its ECS goal position and flow-field target update immediately, and the flow
field is regenerated for the new destination.

## What is controlled

The runner resets only tagged experiment agents, applies one weight change,
resets the spawner seed, and respawns the same count from the same spawn area.
The grid, obstacle layout, flow-field implementation, movement settings,
fixed timestep, and goal remain scene-level controls. The five forces are
separation, alignment, cohesion, flow, and obstacle avoidance.

## CSV metrics

The raw file contains overlap rate, maximum overlap rate, mean nearest-neighbor
distance, local alignment, heading-change rate and SD, completion rate, mean
goal time, and mean travel distance. Rates are percentages; heading change is
degrees per second.

The implementation intentionally reports an empirical trade-off. It does not
claim that any one weight is mathematically optimal. Human naturalness ratings
and representative videos remain a separate, blinded evaluation step.
