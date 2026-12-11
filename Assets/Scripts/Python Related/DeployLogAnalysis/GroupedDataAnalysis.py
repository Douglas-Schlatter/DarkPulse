"""Generate analysis graphs from a PlayerBot deployment log.

Run this file directly after setting FileSource to a CSV/TSV deployment log.
Graphs are written beside the source file, in a folder named after that file.
"""

from pathlib import Path

import matplotlib.pyplot as plt
import pandas as pd


# Path may be absolute or relative to the Unity project root.
#FileSource = "Assets/Logs/DeployTests/Advanced-N100-2026-11-18_01-03-12-177.csv" # Advanced
#FileSource = "Assets/Logs/DeployTests/Intermiediary-N100-2026-11-17_23-32-47-748.csv" 
FileSource = "Assets/Logs/DeployTests/Rookie-N100-2026-11-17_21-12-34-377.csv" 


STATE_COLORS = {"Search": "blue", "Fight": "red", "Flight": "gold"}
AID_COLORS = {
    "TargetDificulty": "blue",
    "WaveInterval": "gold",
    "CurrentEnemyLife": "red",
}
STATE_ORDER = ("Search", "Fight", "Flight")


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
    return data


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
    for variable, color in AID_COLORS.items():
        summary = data.groupby("Timestamp")[variable].agg(["mean", "std"])
        mean = summary["mean"]
        std = summary["std"].fillna(0)
        fig, ax = plt.subplots(figsize=(11, 6))
        ax.plot(summary.index, mean, color=color, label=f"Average {variable}")
        ax.fill_between(summary.index, mean - std, mean + std, color=color, alpha=0.22,
                        label="Standard deviation")
        ax.set(title=f"{prefix} {variable} X Time", xlabel="Timestamp (row within simulation)", ylabel=variable)
        ax.legend()
        ax.grid(alpha=0.25)
        save_figure(fig, destination, f"{variable}_X_Time.png")


def plot_absolute_aid_variables(data: pd.DataFrame, destination: Path, prefix: str) -> None:
    for variable, color in AID_COLORS.items():
        fig, ax = plt.subplots(figsize=(11, 6))
        for simulation_id, simulation in data.groupby("SimulationID", sort=False):
            ax.plot(simulation["Timestamp"], simulation[variable], alpha=0.65, linewidth=1,
                    label=f"Simulation {simulation_id}")
        ax.set(title=f"{prefix} Absolute {variable} X Time",
               xlabel="Timestamp (row within simulation)", ylabel=variable)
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
    plot_absolute_aid_variables(data, destination, prefix)
    plot_absolute_simulation_time(data, destination, prefix)
    plot_playerbot_state_percentages(data, destination, prefix)
    print(f"Generated graphs from {source.name} in {destination}")


if __name__ == "__main__":
    main()
