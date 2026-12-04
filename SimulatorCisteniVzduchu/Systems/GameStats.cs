namespace SimulatorCisteniVzduchu.Systems;

/// <summary>Statistiky dohrané hry, které se ukážou po koncové animaci.</summary>
public record GameStats(
    double PlaySeconds,
    int Clicks,
    double TotalCleaned,
    double TotalPolluted,
    int UpgradesBought,
    int FactoriesBuilt,
    int FactoriesDestroyed)
{
    public static GameStats From(GameState state, Villain villain) => new(
        state.PlaySeconds,
        state.Clicks,
        state.TotalCleaned,
        state.TotalPolluted,
        state.UpgradesBought,
        villain.FactoriesBuilt,
        villain.FactoriesDestroyed);
}
