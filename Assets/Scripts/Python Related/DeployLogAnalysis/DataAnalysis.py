"""Generate analysis graphs from a PlayerBot deployment log.

Run this file directly after setting FileSource to a CSV/TSV deployment log.
Graphs are written beside the source file, in a folder named after that file.
"""

from __future__ import annotations

from pathlib import Path

import matplotlib.pyplot as plt
import pandas as pd


# Path may be absolute or relative to the Unity project root.
FileSource = "Assets/Logs/DeployTests/Advanced-N100-2026-11-18_01-03-12-177.csv" # Advanced
#FileSource = "Assets/Logs/DeployTests/Intermiediary-N100-2026-11-17_23-32-47-748.csv" 
#FileSource = "Assets/Logs/DeployTests/Rookie-N100-2026-11-17_21-12-34-377.csv"


STATE_COLORS = {"Search": "blue", "Fight": "red", "Flight": "gold"}
AID_COLORS = {
    "TargetDificulty": "blue",
    "WaveInterval": "gold",
    "CurrentEnemyLife": "red",
}
STATE_ORDER = ("Search", "Fight", "Flight")
OUTLIER_COLUMNS = ("TargetDificulty", "WaveInterval", "CurrentEnemyLife", "Skill", "Challenge")
DELAY_SECONDS = (1.0, 2.5, 5.0, 10.0)
CORRELATION_DELAYS = (0.0,) + DELAY_SECONDS


def project_root() -> Path:
    """Return the Unity project root based on this script's location."""
    return Path(__file__).resolve().parents[4]


def resolve_file_source() -> Path:
    source = Path(FileSource)
    if not source.is_absolute():
        source = project_root() / source
    if not source.is_file():
        raise FileNotFoundError(f"FileSource does not exist: {source}")
    return source


def load_data(source: Path) -> pd.DataFrame:
    """Load comma- or tab-delimited logs and normalize known column variants."""
    data = pd.read_csv(source, sep=None, engine="python", skipinitialspace=True)
    data.columns = [str(column).strip().lstrip("\ufeff") for column in data.columns]

    # Logs have used both this spelling and the intended CurrentBotState name.
    state_aliases = ("CurrentBotState", "CurrenPlayerBotState", "CurrentPlayerBotState")
    if "CurrentBotState" not in data.columns:
        found = next((name for name in state_aliases if name in data.columns), None)
        if found:
            data = data.rename(columns={found: "CurrentBotState"})

    required = {
        "SimulationID", "MomentOfDeath", "SimulationTime", "TargetDificulty",
        "WaveInterval", "CurrentEnemyLife", "CurrentBotState", "Skill", "Challenge",
    }
    missing = sorted(required.difference(data.columns))
    if missing:
        raise ValueError("Source file is missing required columns: " + ", ".join(missing))

    data["SimulationID"] = data["SimulationID"].astype(str).str.strip()
    data["CurrentBotState"] = data["CurrentBotState"].astype(str).str.strip().str.title()
    # Timestamp means the row's position within its simulation, starting at 1.
    data["Timestamp"] = data.groupby("SimulationID", sort=False).cumcount() + 1
    for column in ("SimulationTime", "TargetDificulty", "WaveInterval", "CurrentEnemyLife", "Skill", "Challenge"):
        data[column] = pd.to_numeric(data[column], errors="coerce")
    data = remove_outliers(data, OUTLIER_COLUMNS)
    return data


def remove_outliers(data: pd.DataFrame, columns: tuple[str, ...]) -> pd.DataFrame:
    """Replace measurements beyond three standard deviations with missing values."""
    cleaned = data.copy()
    for column in columns:
        values = cleaned[column]
        mean = values.mean()
        standard_deviation = values.std()
        if pd.notna(standard_deviation) and standard_deviation > 0:
            outlier_mask = (values - mean).abs() > 3 * standard_deviation
            cleaned.loc[outlier_mask, column] = pd.NA
    return cleaned


def output_directory(source: Path) -> Path:
    destination = Path(__file__).resolve().parent / source.stem
    destination.mkdir(parents=True, exist_ok=True)
    return destination


def title_prefix(source: Path) -> str:
    """Get the PlayerBot experience/category name from the CSV filename."""
    # Expected filename format: PlayerBotExperience-numberOfExecutions-date.csv
    prefix = source.stem.split("-", maxsplit=1)[0].strip()
    if not prefix:
        raise ValueError(f"Could not get the PlayerBot experience name from {source.name}")
    return prefix


def save_figure(fig, destination: Path, filename: str) -> None:
    fig.tight_layout()
    fig.savefig(destination / filename, dpi=160, bbox_inches="tight")
    plt.close(fig)


def plot_skill_vs_challenge(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    summary = data.groupby("Timestamp")[["Skill", "Challenge"]].agg(["mean", "std"])
    x = summary.index
    fig, ax = plt.subplots(figsize=(11, 6))
    for variable, color, fill in (("Skill", "blue", "lightskyblue"), ("Challenge", "red", "lightcoral")):
        mean = summary[(variable, "mean")]
        std = summary[(variable, "std")].fillna(0)
        ax.plot(x, mean, color=color, label=f"Average {variable}")
        ax.fill_between(x, mean - std, mean + std, color=fill, alpha=0.35,
                        label=f"{variable} standard deviation")
    ax.set(title=f"{prefix} Skill X Challenge", xlabel="Timestamp (row within simulation)", ylabel="Value")
    ax.legend()
    ax.grid(alpha=0.25)
    save_figure(fig, destination, "Skill_X_Challenge.png")


def plot_aid_variable_averages(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    y_limits = {"TargetDificulty": (0, 35), "WaveInterval": (0, 90), "CurrentEnemyLife": (0, 10)}
    for variable, color in AID_COLORS.items():
        summary = data.groupby("Timestamp")[variable].agg(["mean", "std"])
        mean = summary["mean"]
        std = summary["std"].fillna(0)
        fig, ax = plt.subplots(figsize=(11, 6))
        ax.plot(summary.index, mean, color=color, label=f"Average {variable}")
        ax.fill_between(summary.index, mean - std, mean + std, color=color, alpha=0.22,
                        label="Standard deviation")
        ax.set(title=f"{prefix} {variable} X Time", xlabel="Timestamp (row within simulation)", ylabel=variable)
        ax.set_ylim(*y_limits[variable])
        ax.legend()
        ax.grid(alpha=0.25)
        save_figure(fig, destination, f"{variable}_X_Time.png")


def plot_absolute_skill_challenge_difference(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    differences = data.assign(AbsoluteDifference=(data["Skill"] - data["Challenge"]).abs())
    summary = differences.groupby("Timestamp")["AbsoluteDifference"].agg(["mean", "std"])
    standard_deviation = summary["std"].fillna(0)

    fig, ax = plt.subplots(figsize=(11, 6))
    ax.plot(summary.index, summary["mean"], color="purple", label="Average absolute difference")
    ax.fill_between(summary.index, summary["mean"] - standard_deviation,
                    summary["mean"] + standard_deviation, color="plum", alpha=0.4,
                    label="Standard deviation")
    ax.set(title=f"{prefix} Absolute Skill and Challenge Difference X Time",
           xlabel="Timestamp (row within simulation)", ylabel="Absolute difference")
    ax.legend()
    ax.grid(alpha=0.25)
    save_figure(fig, destination, "Absolute_Skill_Challenge_Difference_X_Time.png")


def plot_delayed_skill_challenge_difference(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    """Compare Skill with Challenge at the requested future time offsets."""
    differences_by_delay = delayed_absolute_differences(data)
    summary = pd.DataFrame({
        "mean": {delay: values.mean() for delay, values in differences_by_delay.items()},
        "std": {delay: values.std() for delay, values in differences_by_delay.items()},
    })
    standard_deviation = summary["std"].fillna(0)

    fig, ax = plt.subplots(figsize=(11, 6))
    ax.plot(summary.index, summary["mean"], color="darkorange", marker="o",
            label="Average absolute difference")
    ax.fill_between(summary.index, summary["mean"] - standard_deviation,
                    summary["mean"] + standard_deviation, color="moccasin", alpha=0.5,
                    label="Standard deviation")
    ax.set(title=f"{prefix} Delayed Absolute Skill and Challenge Difference",
           xlabel="Challenge delay (seconds)", ylabel="Absolute difference")
    ax.set_xticks(DELAY_SECONDS)
    ax.legend()
    ax.grid(alpha=0.25)
    save_figure(fig, destination, "Delayed_Absolute_Skill_Challenge_Difference.png")


def delayed_absolute_differences(data: pd.DataFrame) -> dict[float, pd.Series]:
    """Calculate absolute differences at each requested future time offset."""
    return {
        delay: (pairs["Skill"] - pairs["Challenge"]).abs()
        for delay, pairs in delayed_skill_challenge_pairs(data, DELAY_SECONDS).items()
    }


def delayed_skill_challenge_pairs(
    data: pd.DataFrame,
    delays: tuple[float, ...],
) -> dict[float, pd.DataFrame]:
    """Pair each Skill sample with Challenge at the same or a later time."""
    pairs_by_delay = {
        delay: []
        for delay in delays
    }
    if 0.0 in pairs_by_delay:
        pairs_by_delay[0.0] = [data[["Skill", "Challenge"]].dropna()]

    for _, simulation in data.groupby("SimulationID", sort=False):
        skill_samples = (simulation[["SimulationTime", "Skill"]]
                         .dropna()
                         .sort_values("SimulationTime")
                         .drop_duplicates("SimulationTime"))
        challenge_samples = (simulation[["SimulationTime", "Challenge"]]
                             .dropna()
                             .sort_values("SimulationTime")
                             .drop_duplicates("SimulationTime"))
        if len(skill_samples) == 0 or len(challenge_samples) < 2:
            continue

        skill_times = skill_samples["SimulationTime"].to_numpy()
        skill_values = skill_samples["Skill"].to_numpy()
        challenge_times = challenge_samples["SimulationTime"].to_numpy()
        challenge_curve = pd.Series(challenge_samples["Challenge"].to_numpy(), index=challenge_times)
        for delay in delays:
            if delay == 0.0:
                continue
            target_times = skill_times + delay
            in_range = ((target_times >= challenge_times[0])
                        & (target_times <= challenge_times[-1]))
            if not in_range.any():
                continue
            target_times = target_times[in_range]
            interpolation_index = challenge_curve.index.union(pd.Index(target_times)).sort_values()
            interpolated_challenge = (challenge_curve.reindex(interpolation_index)
                                      .interpolate(method="index")
                                      .reindex(target_times)
                                      .to_numpy())
            pairs_by_delay[delay].append(pd.DataFrame({
                "Skill": skill_values[in_range],
                "Challenge": interpolated_challenge,
            }))

    return {
        delay: pd.concat(pairs, ignore_index=True) if pairs else pd.DataFrame(columns=("Skill", "Challenge"))
        for delay, pairs in pairs_by_delay.items()
    }


def calculate_skill_challenge_results(data: pd.DataFrame) -> pd.DataFrame:
    """Calculate correlations and absolute-difference statistics for raw curves."""
    rows = []
    paired_by_delay = delayed_skill_challenge_pairs(data, CORRELATION_DELAYS)
    for delay, paired_values in paired_by_delay.items():
        if len(paired_values) < 2:
            continue
        skill = paired_values["Skill"]
        challenge = paired_values["Challenge"]
        rows.append({"Metric": "PearsonCorrelation", "DelaySeconds": delay, "Value": skill.corr(challenge)})
        rows.append({"Metric": "SpearmanCorrelation", "DelaySeconds": delay,
                     "Value": skill.rank().corr(challenge.rank())})

    paired_values = data[["Skill", "Challenge"]].dropna()
    absolute_differences = (paired_values["Skill"] - paired_values["Challenge"]).abs()
    rows.append({"Metric": "AbsoluteDifferenceMean", "DelaySeconds": 0,
                 "Value": absolute_differences.mean()})
    rows.append({"Metric": "AbsoluteDifferenceStandardDeviation", "DelaySeconds": 0,
                 "Value": absolute_differences.std()})

    for delay, differences in delayed_absolute_differences(data).items():
        rows.append({"Metric": "DelayedAbsoluteDifferenceMean", "DelaySeconds": delay,
                     "Value": differences.mean()})
        rows.append({"Metric": "DelayedAbsoluteDifferenceStandardDeviation", "DelaySeconds": delay,
                     "Value": differences.std()})
    return pd.DataFrame(rows, columns=("Metric", "DelaySeconds", "Value"))


def save_skill_challenge_results(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    results = calculate_skill_challenge_results(data)
    results.to_csv(destination / f"{prefix}_results.csv", index=False)


def plot_absolute_aid_variables(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    y_limits = {"TargetDificulty": (0, 35), "WaveInterval": (0, 90), "CurrentEnemyLife": (0, 10)}
    for variable, color in AID_COLORS.items():
        fig, ax = plt.subplots(figsize=(11, 6))
        for simulation_id, simulation in data.groupby("SimulationID", sort=False):
            ax.plot(simulation["Timestamp"], simulation[variable], alpha=0.65, linewidth=1,
                    label=f"Simulation {simulation_id}")
        ax.set(title=f"{prefix} Absolute {variable} X Time",
               xlabel="Timestamp (row within simulation)", ylabel=variable)
        ax.set_ylim(*y_limits[variable])
        ax.grid(alpha=0.25)
        if data["SimulationID"].nunique() <= 15:
            ax.legend(fontsize="small")
        save_figure(fig, destination, f"Absolute_{variable}_X_Time.png")


def plot_absolute_simulation_time(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    fig, ax = plt.subplots(figsize=(11, 6))
    for simulation_id, simulation in data.groupby("SimulationID", sort=False):
        ax.plot(simulation["Timestamp"], simulation["SimulationTime"], alpha=0.65, linewidth=1,
                label=f"Simulation {simulation_id}")
    ax.set(title=f"{prefix} Absolute Simulation Time",
           xlabel="Timestamp (row within simulation)", ylabel="Simulation time")
    ax.grid(alpha=0.25)
    if data["SimulationID"].nunique() <= 15:
        ax.legend(fontsize="small")
    save_figure(fig, destination, "Absolute_Simulation_Time.png")


def plot_playerbot_state_percentages(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    # Each simulation contributes its state at a timestamp if it has a row there.
    # Normalize the three requested states to 100% at every timestamp.
    state_rows = data[data["CurrentBotState"].isin(STATE_ORDER)]
    counts = (state_rows.groupby(["Timestamp", "CurrentBotState"])["SimulationID"]
              .nunique().unstack(fill_value=0).reindex(columns=STATE_ORDER, fill_value=0))
    totals = counts.sum(axis=1).replace(0, pd.NA)
    percentages = counts.div(totals, axis=0).fillna(0) * 100

    fig, ax = plt.subplots(figsize=(11, 6))
    ax.stackplot(percentages.index,
                 *(percentages[state] for state in STATE_ORDER),
                 labels=STATE_ORDER,
                 colors=[STATE_COLORS[state] for state in STATE_ORDER], alpha=0.78)
    ax.set(title=f"{prefix} PlayerBot State X Time",
           xlabel="Timestamp (row within simulation)", ylabel="PlayerBots (%)", ylim=(0, 100))
    ax.set_xlim(1, int(data["Timestamp"].max()))
    ax.legend(loc="upper left")
    ax.grid(axis="y", alpha=0.25)
    save_figure(fig, destination, "PlayerBot_State_X_Time.png")


def main() -> None:
    source = resolve_file_source()
    data = load_data(source)
    destination = output_directory(source)
    prefix = title_prefix(source)

    plot_skill_vs_challenge(data, destination, prefix)
    plot_aid_variable_averages(data, destination, prefix)
    save_skill_challenge_results(data, destination, prefix)
    plot_absolute_skill_challenge_difference(data, destination, prefix)
    plot_delayed_skill_challenge_difference(data, destination, prefix)
    plot_absolute_aid_variables(data, destination, prefix)
    plot_absolute_simulation_time(data, destination, prefix)
    plot_playerbot_state_percentages(data, destination, prefix)
    print(f"Generated graphs from {source.name} in {destination}")


if __name__ == "__main__":
    main()
