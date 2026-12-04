using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SimulatorCisteniVzduchu.Systems;
using SimulatorCisteniVzduchu.UI;

namespace SimulatorCisteniVzduchu.Scenes;

/// <summary>
/// Koncová animace o 5 snímcích. Pokud existují obrázky
/// Content/Ending/ending_01.png … ending_05.png (stačí je uložit do složky),
/// použijí se. Jinak se nakreslí jednoduchý placeholder.
/// </summary>
public class EndingScene : Scene
{
    private const int FrameCount = 5;
    private const float FrameDuration = 2.2f;

    private static readonly Vector2 PlanetCenter = new(960, 560);
    private const float PlanetRadius = 250;

    private readonly Texture2D[] _frames = new Texture2D[FrameCount];
    private readonly Vector2[] _stars = new Vector2[90];
    private float _time;
    private int _lastFrame = -1;
    private readonly SoundLoop _spaceWind = new("Sounds/ending_silence_wind", fadePerSecond: 0.25f);

    /// <summary>Statistiky dohrané hry (null = koncovka bez statistik).</summary>
    private readonly GameStats _stats;
    private bool _showStats;
    private float _statsTime;

    public EndingScene(AirGame game, GameStats stats = null) : base(game)
    {
        _stats = stats;
    }

    public override void Unload() => _spaceWind.Stop();

    /// <summary>Zvuky, které zazní na začátku jednotlivých snímků.</summary>
    private void OnFrameStart(int frame)
    {
        switch (frame)
        {
            case 1: // SMOGOTRON vytáhne zápalku
                Sounds.Play("Sounds/villain_laugh");
                break;
            case 2: // škrt!
                Sounds.Play("Sounds/match_strike");
                Sounds.Play("Sounds/match_burn", 0.7f);
                break;
            case 3: // BUUUM
                Sounds.Play("Sounds/planet_explosion");
                break;
            case 4: // ticho ve vesmíru
                _spaceWind.TargetVolume = 0.6f;
                break;
        }
    }

    private int CurrentFrame => Math.Min((int)(_time / FrameDuration), FrameCount - 1);
    private bool AnimationDone => _time >= FrameDuration * FrameCount;

    public override void Load()
    {
        for (int i = 0; i < FrameCount; i++)
            _frames[i] = Assets.TryLoadTexture(Game.Content, $"Ending/ending_{i + 1:00}");

        var random = new Random(42);
        for (int i = 0; i < _stars.Length; i++)
            _stars[i] = new Vector2(random.Next(0, AirGame.ScreenWidth), random.Next(0, AirGame.ScreenHeight));
    }

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        if (_showStats)
            _statsTime += dt;

        if (Input.KeyPressed(Keys.Escape))
        {
            Game.Scenes.ChangeScene(new MenuScene(Game));
            return;
        }

        // Mezerník / Enter / klik: během animace přeskočí na další snímek,
        // po ní ukáže statistiky a potom vrátí do hlavního menu.
        bool alt = Input.KeyDown(Keys.LeftAlt) || Input.KeyDown(Keys.RightAlt);
        bool next = Input.KeyPressed(Keys.Space) || Input.LeftClicked || (Input.KeyPressed(Keys.Enter) && !alt);
        if (next)
        {
            if (!AnimationDone)
                _time = (CurrentFrame + 1) * FrameDuration;
            else if (!_showStats && _stats != null)
                _showStats = true;
            else
                Game.Scenes.ChangeScene(new MenuScene(Game));
        }

        while (_lastFrame < CurrentFrame)
        {
            _lastFrame++;
            // Při rychlém přeskakování nepouštíme zvuky snímků, které hráč přeskočil.
            if (_lastFrame == CurrentFrame)
                OnFrameStart(_lastFrame);
        }
        _spaceWind.Update(dt);
    }

    public override void Draw(GameTime gameTime, SpriteBatch batch)
    {
        Game.GraphicsDevice.Clear(Color.Black);
        batch.Begin(samplerState: SamplerState.LinearClamp);

        int frame = CurrentFrame;
        if (_frames[frame] != null)
            batch.Draw(_frames[frame], new Rectangle(0, 0, AirGame.ScreenWidth, AirGame.ScreenHeight), Color.White);
        else
            DrawPlaceholder(batch, frame);

        if (_showStats)
        {
            DrawStats(batch);
        }
        else if (AnimationDone)
        {
            float blink = 0.6f + 0.4f * MathF.Sin(_time * 4);
            string prompt = _stats != null ? "Klikni nebo Enter – statistiky" : "Klikni nebo Enter – hlavní menu";
            batch.DrawTextCentered(Assets.FontMain, prompt, new Vector2(960, 1020), Color.White * blink);
        }

        batch.End();
    }

    // ---------- Statistiky po koncovce ----------

    private void DrawStats(SpriteBatch batch)
    {
        // Poslední snímek (trosky ve vesmíru) ztmavíme a přes něj dáme papírovou tabulku.
        batch.DrawRect(new Rectangle(0, 0, AirGame.ScreenWidth, AirGame.ScreenHeight), Color.Black * 0.6f);

        var paper = new Color(245, 238, 215);
        var ink = new Color(50, 40, 35);
        var panel = new Rectangle(460, 110, 1000, 820);
        float pop = Math.Min(1, _statsTime / 0.25f);   // tabulka krátce „vyjede“
        panel.Offset(0, (int)((1 - pop) * 60));

        batch.DrawRect(panel, paper * pop);
        batch.DrawFrame(panel, 6, new Color(30, 25, 20) * pop);
        batch.DrawTextCentered(Assets.FontBig, "Statistiky", new Vector2(panel.Center.X, panel.Y + 70), ink * pop);

        var rows = new (string label, string value)[]
        {
            ("Čas hraní", FormatTime(_stats.PlaySeconds)),
            ("Kliknutí na kytku", NumberFormat.Whole(_stats.Clicks)),
            ("Vyčištěno smogu", NumberFormat.Whole(_stats.TotalCleaned)),
            ("Smog z továren záporáka", NumberFormat.Whole(_stats.TotalPolluted)),
            ("Koupená vylepšení", NumberFormat.Whole(_stats.UpgradesBought)),
            ("Zničené továrny", $"{_stats.FactoriesDestroyed} z {_stats.FactoriesBuilt}"),
            ("Zbývající planety", "0"),
        };

        for (int i = 0; i < rows.Length; i++)
        {
            float y = panel.Y + 170 + i * 82;
            // Řádky se objevují postupně jeden po druhém.
            float alpha = Math.Clamp((_statsTime - 0.3f - i * 0.18f) / 0.25f, 0, 1);
            if (alpha <= 0)
                continue;

            bool last = i == rows.Length - 1;
            Color color = (last ? new Color(190, 30, 30) : ink) * alpha;
            batch.DrawString(Assets.FontMain, rows[i].label, new Vector2(panel.X + 70, y), color);
            Vector2 size = Assets.FontMain.MeasureString(rows[i].value);
            batch.DrawString(Assets.FontMain, rows[i].value, new Vector2(panel.Right - 70 - size.X, y), color);
            if (!last)
                batch.DrawRect(new Rectangle(panel.X + 60, (int)y + 58, panel.Width - 120, 2), ink * 0.15f * alpha);
        }

        float blink = 0.6f + 0.4f * MathF.Sin(_time * 4);
        batch.DrawTextCentered(Assets.FontMain, "Klikni nebo Enter – hlavní menu", new Vector2(960, 1020), Color.White * blink);
    }

    private static string FormatTime(double seconds)
    {
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalHours >= 1)
            return $"{(int)t.TotalHours} h {t.Minutes} min {t.Seconds} s";
        return $"{(int)t.TotalMinutes} min {t.Seconds} s";
    }

    // ---------- Placeholder snímky (dokud nejsou obrázky z Malování) ----------

    private void DrawPlaceholder(SpriteBatch batch, int frame)
    {
        switch (frame)
        {
            case 0: // Země je čistá
                DrawSpace(batch, new Color(15, 20, 50));
                DrawPlanet(batch);
                batch.DrawTextCentered(Assets.FontBig, "Kyslík v atmosféře: 100 %!", new Vector2(960, 140), Color.White);
                batch.DrawTextCentered(Assets.FontMain, "Vzduch na Zemi je dokonale čistý...", new Vector2(960, 900), Color.White);
                break;

            case 1: // Záporák vytáhne zápalku
                DrawSpace(batch, new Color(15, 20, 50));
                DrawPlanet(batch);
                DrawVillain(batch);
                DrawMatch(batch, lit: false);
                batch.DrawTextCentered(Assets.FontMain, "SMOGOTRON 3000: „Když ne smog... tak aspoň OHEŇ!“",
                    new Vector2(960, 140), new Color(255, 120, 120));
                break;

            case 2: // Škrt!
                DrawSpace(batch, new Color(40, 20, 30));
                batch.DrawCircle(PlanetCenter, PlanetRadius + 70, new Color(255, 140, 40) * 0.5f);
                DrawPlanet(batch);
                DrawVillain(batch);
                DrawMatch(batch, lit: true);
                batch.DrawTextCentered(Assets.FontBig, "ŠKRT!", new Vector2(960, 140), new Color(255, 200, 80));
                break;

            case 3: // Výbuch
                DrawSpace(batch, new Color(255, 120, 30));
                batch.DrawCircle(PlanetCenter, 700, new Color(255, 200, 60));
                batch.DrawCircle(PlanetCenter, 480, new Color(255, 240, 150));
                batch.DrawCircle(PlanetCenter, 260, Color.White);
                batch.DrawTextCentered(Assets.FontBig, "BUUUUUM!", PlanetCenter, new Color(200, 40, 20), 1.6f);
                break;

            default: // Trosky
                DrawSpace(batch, Color.Black);
                var random = new Random(7);
                for (int i = 0; i < 40; i++)
                {
                    var pos = PlanetCenter + new Vector2(random.Next(-700, 700), random.Next(-380, 380));
                    var color = i % 3 == 0 ? new Color(60, 140, 60) : new Color(110, 100, 90);
                    batch.DrawCircle(pos, random.Next(6, 30), color);
                }
                batch.DrawTextCentered(Assets.FontBig, "Vzduch je čistý. Až moc.", new Vector2(960, 470), Color.White);
                batch.DrawTextCentered(Assets.FontBig, "KONEC", new Vector2(960, 590), new Color(255, 220, 90));
                break;
        }

        batch.DrawText(Assets.FontSmall,
            $"(placeholder – nakresli Content/Ending/ending_{frame + 1:00}.png)",
            new Vector2(20, 20), Color.White * 0.5f);
    }

    private void DrawSpace(SpriteBatch batch, Color background)
    {
        batch.DrawRect(new Rectangle(0, 0, AirGame.ScreenWidth, AirGame.ScreenHeight), background);
        foreach (var star in _stars)
            batch.DrawRect(new Rectangle((int)star.X, (int)star.Y, 3, 3), Color.White * 0.8f);
    }

    private static void DrawPlanet(SpriteBatch batch)
    {
        batch.DrawCircle(PlanetCenter, PlanetRadius + 18, new Color(170, 230, 255) * 0.6f); // atmosféra
        batch.DrawCircle(PlanetCenter, PlanetRadius, new Color(50, 110, 220));
        batch.DrawCircle(PlanetCenter + new Vector2(-80, -60), 100, new Color(70, 170, 70));
        batch.DrawCircle(PlanetCenter + new Vector2(110, 70), 80, new Color(70, 170, 70));
        batch.DrawCircle(PlanetCenter + new Vector2(-30, 150), 50, new Color(70, 170, 70));
    }

    private void DrawVillain(SpriteBatch batch)
    {
        VillainArt.DrawHead(batch, new Rectangle(1450, 470, 240, 240), _time);
    }

    private static void DrawMatch(SpriteBatch batch, bool lit)
    {
        batch.DrawRect(new Rectangle(1300, 610, 150, 14), new Color(220, 190, 130));
        batch.DrawCircle(new Vector2(1300, 617), 14, new Color(180, 40, 30));
        if (lit)
        {
            batch.DrawCircle(new Vector2(1290, 600), 34, new Color(255, 140, 30));
            batch.DrawCircle(new Vector2(1290, 605), 20, new Color(255, 230, 120));
        }
    }
}
