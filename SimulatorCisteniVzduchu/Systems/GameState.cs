using System;
using System.Collections.Generic;

namespace SimulatorCisteniVzduchu.Systems;

/// <summary>
/// Celý stav jedné rozehrané hry: kolik má hráč smogu, co si koupil
/// a jak daleko je k čistému vzduchu. Nic nekreslí – jen počítá.
/// </summary>
public class GameState
{
    public Balance Balance { get; }

    /// <summary>Smog, který má hráč k utracení (herní měna).</summary>
    public double Smog { get; private set; }

    /// <summary>Kolik smogu hráč za celou hru vyčistil (utrácení to nesnižuje).</summary>
    public double TotalCleaned { get; private set; }

    /// <summary>Kolik smogu za celou hru vypustily továrny záporáka zpátky do vzduchu.</summary>
    public double TotalPolluted { get; private set; }

    /// <summary>Kolikrát hráč klikl na kytku (pro statistiky na konci hry).</summary>
    public int Clicks { get; private set; }

    /// <summary>Jak dlouho se hraje (sekundy, pro statistiky na konci hry).</summary>
    public double PlaySeconds { get; private set; }

    private readonly Dictionary<string, int> _owned = new();

    public GameState(Balance balance)
    {
        Balance = balance;
    }

    public double PerClick
    {
        get
        {
            double value = 1; // holá ruka
            foreach (var upgrade in Balance.Upgrades)
                value += upgrade.PerClick * Owned(upgrade);
            return value;
        }
    }

    public double PerSecond
    {
        get
        {
            double value = 0;
            foreach (var upgrade in Balance.Upgrades)
                value += upgrade.PerSecond * Owned(upgrade);
            return value;
        }
    }

    /// <summary>Jak daleko je hráč k vítězství, 0..1 (vyčištěno mínus to, co továrny znovu zašpinily).</summary>
    public double Progress => Math.Clamp((TotalCleaned - TotalPolluted) / Balance.SmogToWin, 0, 1);

    /// <summary>Procento kyslíku v atmosféře (od startOxygen do 100).</summary>
    public double Oxygen => Balance.StartOxygen + (100 - Balance.StartOxygen) * Progress;

    public bool IsWon => Progress >= 1;

    /// <summary>Kolik smogu odpovídá daným procentním bodům kyslíku.</summary>
    public double OxygenToSmog(double oxygenPoints) =>
        oxygenPoints / (100 - Balance.StartOxygen) * Balance.SmogToWin;

    /// <summary>Kolik procentních bodů kyslíku odpovídá danému množství smogu.</summary>
    public double SmogToOxygen(double smog) =>
        smog / Balance.SmogToWin * (100 - Balance.StartOxygen);

    public int Owned(UpgradeDefinition upgrade) =>
        _owned.TryGetValue(upgrade.Id, out int count) ? count : 0;

    public double CostOf(UpgradeDefinition upgrade) =>
        Math.Ceiling(upgrade.BaseCost * Math.Pow(Balance.CostGrowth, Owned(upgrade)));

    public bool CanAfford(UpgradeDefinition upgrade) => Smog >= CostOf(upgrade);

    /// <summary>
    /// Vylepšení se v obchodě ukáže, až se k němu hráč přiblíží – ať je co objevovat.
    /// </summary>
    public bool IsRevealed(UpgradeDefinition upgrade, int index) =>
        index < 2 || Owned(upgrade) > 0 || TotalCleaned >= upgrade.BaseCost * 0.5;

    /// <summary>Hráč klikl na kytku. Vrací, kolik smogu získal.</summary>
    public double Click()
    {
        double gained = PerClick;
        AddSmog(gained);
        Clicks++;
        return gained;
    }

    public void AddPlayTime(double seconds) => PlaySeconds += seconds;

    /// <summary>Kolik kusů vylepšení hráč celkem koupil.</summary>
    public int UpgradesBought
    {
        get
        {
            int count = 0;
            foreach (int owned in _owned.Values)
                count += owned;
            return count;
        }
    }

    public void Update(double deltaSeconds)
    {
        AddSmog(PerSecond * deltaSeconds);
    }

    public bool TryBuy(UpgradeDefinition upgrade)
    {
        double cost = CostOf(upgrade);
        if (Smog < cost)
            return false;

        Smog -= cost;
        _owned[upgrade.Id] = Owned(upgrade) + 1;
        return true;
    }

    public void AddSmog(double amount)
    {
        Smog += amount;
        TotalCleaned += amount;
    }

    /// <summary>
    /// Továrny vrací smog zpátky do vzduchu – kyslík klesá. Nikdy ale neklesne
    /// pod startovní hodnotu (nemůže vzniknout „dluh“, který by hráč musel splácet).
    /// </summary>
    public void AddPollution(double amount)
    {
        TotalPolluted = Math.Min(TotalPolluted + amount, TotalCleaned);
    }

    // ---------- Ukládání ----------

    public SaveData ToSave() => new()
    {
        Smog = Smog,
        TotalCleaned = TotalCleaned,
        TotalPolluted = TotalPolluted,
        Owned = new Dictionary<string, int>(_owned),
        Clicks = Clicks,
        PlaySeconds = PlaySeconds,
    };

    public void LoadFrom(SaveData save)
    {
        Smog = save.Smog;
        TotalCleaned = save.TotalCleaned;
        TotalPolluted = save.TotalPolluted;
        Clicks = save.Clicks;
        PlaySeconds = save.PlaySeconds;
        _owned.Clear();
        foreach (var (id, count) in save.Owned)
            _owned[id] = count;
    }
}
