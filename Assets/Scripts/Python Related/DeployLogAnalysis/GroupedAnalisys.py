"""Compare Skill and Challenge metrics across PlayerBot experience groups."""

from __future__ import annotations

from datetime import date
from pathlib import Path

import matplotlib.pyplot as plt
import pandas as pd


# Paths may be absolute or relative to the Unity project root.
FileSources = {
    "Rookie": "Assets/Logs/DeployTests/Rookie-N100-2026-11-17_21-12-34-377.csv",
    "Intermediary": "Assets/Logs/DeployTests/Intermiediary-N100-2026-11-17_23-32-47-748.csv",
    "Advanced": "Assets/Logs/DeployTests/Advanced-N100-2026-11-18_01-03-12-177.csv",
}

EXPERIENCE_ORDER = ("Rookie", "Intermediary", "Advanced")
EXPERIENCE_COLORS = ("#66a3ff", "#f4c542", "#ef6b6b")
RUN_DURATION_STANDARD_DEVIATIONS = 3.0
DELAY_SECONDS = (1.0, 2.5, 5.0)


def project_root() -> Path:
    """Return the Unity project root based on this script's location."""
    return Path(__file__).resolve().parents[4]


def resolve_source(source: str) -> Path:
    """Resolve a configured CSV path and verify that it exists."""
    path = Path(source)
    if not path.is_absolute():
        path = project_root() / path
    if not path.is_file():
        raise FileNotFoundError(f"Input CSV does not exist: {path}")
    return path


def load_data(source: Path) -> pd.DataFrame:
    """Load one deployment CSV and remove three-standard-deviation outliers."""
    data = pd.read_csv(source, sep=None, engine="python", skipinitialspace=True)
    data.columns = [str(column).strip().lstrip("\ufeff") for column in data.columns]

    required_columns = {"SimulationID", "SimulationTime", "Skill", "Challenge"}
    missing_columns = sorted(required_columns.difference(data.columns))
    if missing_columns:
        raise ValueError(
            f"{source.name} is missing required columns: " + ", ".join(missing_columns)
        )

    data["SimulationID"] = data["SimulationID"].astype(str).str.strip()
    for column in ("SimulationTime", "Skill", "Challenge"):
        data[column] = pd.to_numeric(data[column], errors="coerce")

    return remove_duration_outlier_runs(data)


def remove_duration_outlier_runs(data: pd.DataFrame) -> pd.DataFrame:
    """Exclude whole simulations whose lifetimes are outside the three-sigma range."""
    # Each run's lifetime is its final simulation time; source rows are never modified.
    run_durations = data.groupby("SimulationID", sort=False)["SimulationTime"].max().dropna()
    outlier_ids = []
    standard_deviation = run_durations.std()
    if len(run_durations) >= 2 and pd.notna(standard_deviation) and standard_deviation > 0:
        mean_duration = run_durations.mean()
        lower_limit = mean_duration - RUN_DURATION_STANDARD_DEVIATIONS * standard_deviation
        upper_limit = mean_duration + RUN_DURATION_STANDARD_DEVIATIONS * standard_deviation
        outlier_ids = run_durations.index[
            (run_durations < lower_limit) | (run_durations > upper_limit)
        ].tolist()

    filtered = data.loc[~data["SimulationID"].isin(outlier_ids)].copy()
    filtered.attrs["removed_duration_outlier_simulations"] = outlier_ids
    return filtered


def interpolate_challenge_at_delay(
    simulation: pd.DataFrame, delay_seconds: float
) -> tuple[pd.Series, pd.Series]:
    """Pair Skill at time t with interpolated Challenge at t plus a delay."""
    skill_points = (simulation[["SimulationTime", "Skill"]]
                    .dropna()
                    .sort_values("SimulationTime")
                    .drop_duplicates("SimulationTime"))
    challenge_points = (simulation[["SimulationTime", "Challenge"]]
                        .dropna()
                        .sort_values("SimulationTime")
                        .drop_duplicates("SimulationTime"))

    if len(skill_points) == 0 or len(challenge_points) < 2:
        return pd.Series(dtype="float64"), pd.Series(dtype="float64")

    skill_times = skill_points["SimulationTime"].to_numpy()
    target_times = skill_times + delay_seconds
    challenge_times = challenge_points["SimulationTime"].to_numpy()
    in_range = (target_times >= challenge_times[0]) & (target_times <= challenge_times[-1])
    if not in_range.any():
        return pd.Series(dtype="float64"), pd.Series(dtype="float64")

    skill_values = skill_points["Skill"].to_numpy()[in_range]
    target_times = target_times[in_range]
    challenge_curve = pd.Series(
        challenge_points["Challenge"].to_numpy(), index=challenge_times
    )
    interpolation_index = challenge_curve.index.union(pd.Index(target_times)).sort_values()
    challenge_values = (challenge_curve.reindex(interpolation_index)
                        .interpolate(method="index")
                        .reindex(target_times)
                        .to_numpy())

    return pd.Series(skill_values), pd.Series(challenge_values)


def correlation(skill: pd.Series, challenge: pd.Series, method: str) -> float:
    """Calculate Pearson or Spearman correlation for paired values."""
    paired = pd.concat([skill, challenge], axis=1).dropna()
    if len(paired) < 2:
        return float("nan")

    skill_values = paired.iloc[:, 0]
    challenge_values = paired.iloc[:, 1]
    # Correlation is undefined for a constant curve; avoid NumPy divide-by-zero warnings.
    if skill_values.nunique() < 2 or challenge_values.nunique() < 2:
        return float("nan")
    if method == "spearman":
        skill_values = skill_values.rank()
        challenge_values = challenge_values.rank()
    return float(skill_values.corr(challenge_values))


def calculate_run_metrics(simulation: pd.DataFrame) -> dict[str, float]:
    """Calculate per-run averages, absolute differences, and correlations."""
    metrics = {
        "AverageSkill": simulation["Skill"].mean(),
        "AverageChallenge": simulation["Challenge"].mean(),
    }

    paired = simulation[["Skill", "Challenge"]].dropna()
    absolute_difference = (paired["Skill"] - paired["Challenge"]).abs()
    metrics["AverageAbsoluteDifference"] = absolute_difference.mean()
    metrics["PearsonCorrelation"] = correlation(
        paired["Skill"], paired["Challenge"], "pearson"
    )
    metrics["SpearmanCorrelation"] = correlation(
        paired["Skill"], paired["Challenge"], "spearman"
    )

    for delay_seconds in DELAY_SECONDS:
        delayed_skill, delayed_challenge = interpolate_challenge_at_delay(
            simulation, delay_seconds
        )
        delay_label = f"{delay_seconds:g}s"
        delayed_difference = (delayed_skill - delayed_challenge).abs()
        metrics[f"DelayedAbsoluteDifference_{delay_label}"] = delayed_difference.mean()
        metrics[f"PearsonCorrelation_{delay_label}"] = correlation(
            delayed_skill, delayed_challenge, "pearson"
        )
        metrics[f"SpearmanCorrelation_{delay_label}"] = correlation(
            delayed_skill, delayed_challenge, "spearman"
        )

    return metrics


def summarize_experience(source: str) -> tuple[pd.Series, int, int]:
    """Return per-run metric summaries and the number of filtered simulations."""
    data = load_data(resolve_source(source))
    removed_count = len(data.attrs.get("removed_duration_outlier_simulations", []))
    run_metrics = []
    for _, simulation in data.groupby("SimulationID", sort=False):
        run_metrics.append(calculate_run_metrics(simulation))

    if not run_metrics:
        raise ValueError(f"No simulations were found in {source}")

    summary = pd.DataFrame(run_metrics).agg(["mean", "std"])
    return summary, len(run_metrics), removed_count


def save_column_chart(
    summaries: dict[str, pd.DataFrame],
    metric: str,
    title: str,
    y_label: str,
    destination: Path,
    filename: str,
) -> None:
    """Save a three-column chart with across-run standard deviations as error bars."""
    means = [summaries[name].loc["mean", metric] for name in EXPERIENCE_ORDER]
    standard_deviations = [summaries[name].loc["std", metric] for name in EXPERIENCE_ORDER]
    standard_deviations = [0 if pd.isna(value) else value for value in standard_deviations]

    fig, ax = plt.subplots(figsize=(9, 6))
    ax.bar(EXPERIENCE_ORDER, means, yerr=standard_deviations, capsize=7,
           color=EXPERIENCE_COLORS, edgecolor="black", linewidth=0.6)
    ax.set_title(title)
    ax.set_xlabel("PlayerBot experience")
    ax.set_ylabel(y_label)
    use_unit_scale = (
        metric in ("AverageSkill", "AverageChallenge", "AverageAbsoluteDifference")
        or metric.startswith("DelayedAbsoluteDifference_")
        or "Correlation" in metric
    )
    if use_unit_scale:
        ax.set_ylim(0, 1)
        ax.set_yticks([step / 10 for step in range(11)])
    ax.grid(axis="y", alpha=0.25)
    ax.set_axisbelow(True)
    save_figure(fig, destination / filename)


def save_figure(fig, path: Path) -> None:
    """Apply layout, save a graph, and close its figure."""
    fig.tight_layout()
    fig.savefig(path, dpi=160, bbox_inches="tight")
    plt.close(fig)


def create_output_directory() -> Path:
    """Create a dated results folder beside this script."""
    folder_name = f"GroupGraphs[{date.today().isoformat()}]"
    destination = Path(__file__).resolve().parent / folder_name
    destination.mkdir(parents=True, exist_ok=True)
    return destination


def main() -> None:
    """Generate all grouped comparison charts for the configured CSV files."""
    summaries = {}
    run_counts = {}
    removed_run_counts = {}
    for experience in EXPERIENCE_ORDER:
        summaries[experience], run_counts[experience], removed_run_counts[experience] = summarize_experience(
            FileSources[experience]
        )

    destination = create_output_directory()
    metric_charts = (
        ("AverageChallenge", "Average Challenge by PlayerBot Experience", "Challenge",
         "Average_Challenge.png"),
        ("AverageSkill", "Average Skill by PlayerBot Experience", "Skill",
         "Average_Skill.png"),
        ("AverageAbsoluteDifference", "Average Absolute Skill and Challenge Difference",
         "Absolute difference", "Average_Absolute_Difference.png"),
        ("PearsonCorrelation", "Pearson Correlation: Skill and Challenge", "Pearson correlation",
         "Pearson_Correlation.png"),
        ("SpearmanCorrelation", "Spearman Correlation: Skill and Challenge", "Spearman correlation",
         "Spearman_Correlation.png"),
    )
    for metric, title, y_label, filename in metric_charts:
        save_column_chart(summaries, metric, title, y_label, destination, filename)

    for delay_seconds in DELAY_SECONDS:
        delay_label = f"{delay_seconds:g}s"
        save_column_chart(
            summaries,
            f"DelayedAbsoluteDifference_{delay_label}",
            f"Average Absolute Skill and Challenge Difference with {delay_label} Delay",
            "Absolute difference",
            destination,
            f"Delayed_Absolute_Difference_{delay_label}.png",
        )
        save_column_chart(
            summaries,
            f"PearsonCorrelation_{delay_label}",
            f"Pearson Correlation with {delay_label} Delay",
            "Pearson correlation",
            destination,
            f"Delayed_Pearson_Correlation_{delay_label}.png",
        )
        save_column_chart(
            summaries,
            f"SpearmanCorrelation_{delay_label}",
            f"Spearman Correlation with {delay_label} Delay",
            "Spearman correlation",
            destination,
            f"Delayed_Spearman_Correlation_{delay_label}.png",
        )

    print(f"Generated {len(metric_charts) + 3 * len(DELAY_SECONDS)} charts in {destination}")
    for experience in EXPERIENCE_ORDER:
        print(f"{experience}: retained {run_counts[experience]} runs; excluded {removed_run_counts[experience]} duration outliers")


if __name__ == "__main__":
    main()
