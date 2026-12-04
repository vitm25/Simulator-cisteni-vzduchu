using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SimulatorCisteniVzduchu.Systems;
using SimulatorCisteniVzduchu.UI;

namespace SimulatorCisteniVzduchu.Scenes;

/// <summary>
/// Hlavní menu: Pokračovat (když je uložená hra), Nová hra, Konec.
/// Na pozadí se krajina pomalu „nadechuje“ mezi zasmogovanou a čistou.
/// </summary>
public class MenuScene : Scene
{
    private static readonly Color Paper = new(245, 238, 215);
    private static readonly Color Ink = new(50, 40, 35);
    private static readonly Color HoverFrame = new(90, 170, 70);
    private static readonly Color DangerFrame = new(200, 60, 50);

    private const int ButtonWidth = 560;
    private const int ButtonHeight = 112;
    private const int ButtonGap = 18;
    private const int ButtonsTop = 390;

    private static readonly Rectangle SoundToggleRect = new(1630, 28, 260, 68);
    private static readonly Rectangle FactoryRect = new(1430, 600, 170, 240);
    private static readonly Rectangle PortraitRect = new(1690, 300, 170, 170);

    private enum Action { Continue, NewGame, Quit, ConfirmYes, ConfirmNo }

    private bool _hasSave;
    private string _saveInfo = "";
    private bool _confirmNewGame;
    private float _time;
    private SoundLoop _music;

    public MenuScene(AirGame game) : base(game) { }

    public override void Load()
    {
        SceneryArt.Load(Game.Content);
        VillainArt.Load(Game.Content);

        // Uložená hra → tlačítko Pokračovat s krátkým popisem, kde hráč skončil.
        var save = SaveSystem.Load();
        _hasSave = save != null;
        if (_hasSave)
        {
            var state = new GameState(Balance.Load());
            state.LoadFrom(save);
            _saveInfo = $"kyslík {NumberFormat.Percent(state.Oxygen, 1)}  ·  {FormatTime(state.PlaySeconds)}";
        }

        string track = Sounds.Exists("Music/music_menu") ? "Music/music_menu" : "Music/music_smog";
        _music = new SoundLoop(track) { TargetVolume = 0.4f };
    }

    public override void Unload() => _music?.Stop();

    private static string FormatTime(double seconds)
    {
        var t = TimeSpan.FromSeconds(seconds);
        if (t.TotalHours >= 1)
            return $"{(int)t.TotalHours} h {t.Minutes} min";
        return t.TotalMinutes >= 1 ? $"{(int)t.TotalMinutes} min" : "právě začatá";
    }

    // ---------------------------------------------------------------- tlačítka

    private (Action action, string label, string sub, Rectangle rect)[] Buttons()
    {
        int x = 960 - ButtonWidth / 2;
        Rectangle Row(int i) => new(x, ButtonsTop + i * (ButtonHeight + ButtonGap), ButtonWidth, ButtonHeight);

        if (_confirmNewGame)
        {
            const int half = 340;
            int y = ButtonsTop + 130;
            return new[]
            {
                (Action.ConfirmYes, "Ano", "", new Rectangle(960 - half - 10, y, half, 100)),
                (Action.ConfirmNo, "Ne", "", new Rectangle(960 + 10, y, half, 100)),
            };
        }

        return _hasSave
            ? new[]
            {
                (Action.Continue, "Pokračovat", _saveInfo, Row(0)),
                (Action.NewGame, "Nová hra", "", Row(1)),
                (Action.Quit, "Konec", "", Row(2)),
            }
            : new[]
            {
                (Action.NewGame, "Nová hra", "", Row(0)),
                (Action.Quit, "Konec", "", Row(1)),
            };
    }

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _time += dt;
        _music.Update(dt);

        if (Input.KeyPressed(Keys.Escape))
        {
            if (_confirmNewGame)
                _confirmNewGame = false;
            else
                Game.Exit();
            return;
        }

        if (!Input.LeftClicked)
            return;

        var point = Input.MousePosition.ToPoint();
        if (SoundToggle.TryClick(SoundToggleRect, point))
            return;

        foreach (var (action, _, _, rect) in Buttons())
        {
            if (!rect.Contains(point))
                continue;

            Sounds.Play("Sounds/ui_click", 0.6f);
            switch (action)
            {
                case Action.Continue:
                    Game.Scenes.ChangeScene(new GameScene(Game));
                    break;
                case Action.NewGame:
                    if (_hasSave)
                        _confirmNewGame = true;   // nejdřív se zeptáme, ať hráč omylem nepřijde o postup
                    else
                        Game.Scenes.ChangeScene(new GameScene(Game, newGame: true));
                    break;
                case Action.ConfirmYes:
                    SaveSystem.Delete();
                    Game.Scenes.ChangeScene(new GameScene(Game, newGame: true));
                    break;
                case Action.ConfirmNo:
                    _confirmNewGame = false;
                    break;
                case Action.Quit:
                    Game.Exit();
                    break;
            }
            return;
        }
    }

    // ---------------------------------------------------------------- kreslení

    public override void Draw(GameTime gameTime, SpriteBatch batch)
    {
        Game.GraphicsDevice.Clear(new Color(125, 120, 105));
        batch.Begin(samplerState: SamplerState.LinearClamp);

        DrawBackground(batch);
        DrawTitle(batch);

        // Kytka vlevo, továrna a SMOGOTRON vpravo
        if (SceneryArt.Flower != null)
        {
            var flower = SceneryArt.Flower;
            float sway = MathF.Sin(_time * 1.3f) * 0.025f;
            batch.Draw(flower, new Vector2(400, 850), null, Color.White, sway,
                new Vector2(flower.Width / 2f, flower.Height), 0.95f, SpriteEffects.None, 0);
        }
        VillainArt.DrawFactory(batch, FactoryRect, _time, 1, 0);
        batch.DrawRect(PortraitRect, new Color(20, 18, 20));
        var head = PortraitRect;
        head.Inflate(-12, -12);
        VillainArt.DrawHead(batch, head, _time);
        DrawBubble(batch, new Rectangle(1355, 335, 320, 66), "Stejně to nezvládneš!");

        DrawButtons(batch);
        SoundToggle.Draw(batch, SoundToggleRect);

        batch.DrawText(Assets.FontSmall, "F11 – okno / celá obrazovka     Esc – konec",
            new Vector2(20, AirGame.ScreenHeight - 40), Color.White * 0.8f);

        batch.End();
    }

    private void DrawBackground(SpriteBatch batch)
    {
        var screen = new Rectangle(0, 0, AirGame.ScreenWidth, AirGame.ScreenHeight);
        if (SceneryArt.SkySmog != null)
            batch.Draw(SceneryArt.SkySmog, screen, Color.White);
        if (SceneryArt.SkyClean != null)
        {
            // Krajina se pomalu „nadechuje“: smog → čistý vzduch → smog…
            float clean = 0.5f + 0.5f * MathF.Sin(_time * 0.35f);
            batch.Draw(SceneryArt.SkyClean, screen, Color.White * clean);
        }
    }

    private void DrawTitle(SpriteBatch batch)
    {
        if (SceneryArt.Title != null)
        {
            var title = SceneryArt.Title;
            float bob = MathF.Sin(_time * 1.6f) * 4;
            batch.Draw(title, new Vector2(960 - title.Width / 2f, 40 + bob), Color.White);
            return;
        }
        batch.DrawTextCentered(Assets.FontBig, "Simulátor čištění vzduchu", new Vector2(960, 150), Color.White, 1.6f);
    }

    private void DrawButtons(SpriteBatch batch)
    {
        var mouse = Input.MousePosition.ToPoint();

        if (_confirmNewGame)
        {
            var panel = new Rectangle(960 - 380, ButtonsTop - 20, 760, 280);
            batch.DrawRect(panel, new Color(60, 50, 40) * 0.92f);
            batch.DrawFrame(panel, 5, new Color(30, 25, 20));
            batch.DrawTextCentered(Assets.FontMain, "Začít úplně od začátku?", new Vector2(960, ButtonsTop + 32), Paper, 1.5f);
            batch.DrawTextCentered(Assets.FontSmall, $"Rozehraná hra se smaže ({_saveInfo}).", new Vector2(960, ButtonsTop + 88), Paper * 0.85f);
        }

        foreach (var (action, label, sub, rect) in Buttons())
        {
            bool hover = rect.Contains(mouse);
            bool danger = action is Action.ConfirmYes;
            batch.DrawRect(rect, hover ? Color.White : Paper);
            batch.DrawFrame(rect, hover ? 6 : 4, hover ? (danger ? DangerFrame : HoverFrame) : new Color(30, 25, 20));

            if (string.IsNullOrEmpty(sub))
            {
                Plain(batch, Assets.FontBig, label, rect.Center.ToVector2(), Ink);
            }
            else
            {
                Plain(batch, Assets.FontBig, label, new Vector2(rect.Center.X, rect.Y + 44), Ink);
                Plain(batch, Assets.FontSmall, sub, new Vector2(rect.Center.X, rect.Bottom - 22), Ink * 0.7f);
            }
        }
    }

    private static void DrawBubble(SpriteBatch batch, Rectangle rect, string text)
    {
        batch.DrawRect(rect, new Color(245, 238, 215));
        batch.DrawFrame(rect, 4, new Color(200, 40, 40));
        Plain(batch, Assets.FontSmall, text, rect.Center.ToVector2(), new Color(190, 30, 30));
    }

    /// <summary>Vycentrovaný text bez stínu (na světlém papíře by stín rozmazal písmo).</summary>
    private static void Plain(SpriteBatch batch, SpriteFont font, string text, Vector2 center, Color color)
    {
        Vector2 size = font.MeasureString(text);
        batch.DrawString(font, text, center - size / 2, color);
    }
}
