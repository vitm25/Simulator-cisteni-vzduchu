using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SimulatorCisteniVzduchu.Systems;

namespace SimulatorCisteniVzduchu.UI;

/// <summary>
/// Ukazatel zvuku s ikonkou reproduktoru – ukazuje, jestli je zvuk zapnutý,
/// a dá se na něj kliknout. Používá ho hra i hlavní menu.
/// </summary>
public static class SoundToggle
{
    /// <summary>Hráč klikl na <paramref name="point"/>. Vrací true, pokud to byl ukazatel zvuku.</summary>
    public static bool TryClick(Rectangle area, Point point)
    {
        if (!area.Contains(point))
            return false;

        Settings.ToggleSound();
        Sounds.Play("Sounds/ui_click", 0.6f);
        return true;
    }

    public static void Draw(SpriteBatch batch, Rectangle area)
    {
        bool muted = Sounds.Muted;
        bool hover = area.Contains(Input.MousePosition.ToPoint());

        batch.DrawRect(area, Color.Black * (hover ? 0.45f : 0.25f));
        batch.DrawFrame(area, 3, muted ? new Color(230, 80, 70) : new Color(120, 200, 100));

        var iconRect = new Rectangle(area.X + 8, area.Y + 10, 48, 48);
        var icon = muted ? SceneryArt.SoundOff : SceneryArt.SoundOn;
        if (icon != null)
            batch.Draw(icon, iconRect, Color.White);

        string label = muted ? "Zvuk vypnutý" : "Zvuk zapnutý";
        batch.DrawText(Assets.FontSmall, label, new Vector2(iconRect.Right + 8, area.Y + 5),
            muted ? new Color(255, 150, 140) : Color.White);
        batch.DrawText(Assets.FontSmall, "klikni nebo M", new Vector2(iconRect.Right + 8, area.Y + 35),
            Color.White * 0.65f);
    }
}
