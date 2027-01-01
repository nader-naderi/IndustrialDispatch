using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using IndustrialDispatch.Simulation;

namespace IndustrialDispatch;

public sealed class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly bool _smoke;
    private readonly string? _screenshot;
    private SpriteBatch _batch = null!;
    private Texture2D _pixel = null!;
    private RenderTarget2D _canvas = null!;
    private const int CanvasWidth = 1280, CanvasHeight = 800;
    private Texture2D _factory = null!;
    private Texture2D _freight = null!;
    private PixelText _text = null!;
    private DispatchWorld _world = null!;
    private Scenario[] _scenarios = null!;
    private int _scenario, _speed = 1, _frames;
    private double _accumulator;
    private bool _paused, _atlas;
    private Direction _brush = Direction.East;
    private KeyboardState _previous;
    private string _message = "READY - PAINT CONVEYORS";
    private static readonly Color Ink = new(12, 19, 28);
    private static readonly Color Panel = new(24, 35, 48);
    private static readonly Color Line = new(53, 73, 91);
    private static readonly Color White = new(229, 239, 248);
    private static readonly Color Muted = new(150, 176, 195);
    private static readonly Color Amber = new(255, 190, 70);
    private static readonly Color Teal = new(80, 209, 195);

    public Game1(bool smoke = false, string? screenshot = null)
    {
        _smoke = smoke;
        _screenshot = screenshot;
        _graphics = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = CanvasWidth, PreferredBackBufferHeight = CanvasHeight };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
        Window.AllowUserResizing = false;
        Window.Title = "Industrial Dispatch | Simulation Laboratory";
    }
    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _text = new PixelText(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _canvas = new RenderTarget2D(GraphicsDevice, CanvasWidth, CanvasHeight, false, SurfaceFormat.Color, DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
        _factory = Content.Load<Texture2D>("Textures/Tilesets/Factory");
        _freight = Content.Load<Texture2D>("Textures/Props/Freight/Freight-1");
        string data = Path.Combine(AppContext.BaseDirectory, "Content", "Scenarios");
        _scenarios = new[] { Scenario.Load(Path.Combine(data, "repair.json")),
            Scenario.Load(Path.Combine(data, "parallel.json")), Scenario.Load(Path.Combine(data, "junction.json")) };
        Reset();
        if (_smoke)
        {
            // Exercise the same public editing API the player uses, then deliver cargo.
            if (!_world.TrySetBelt(4, 1, Direction.East) ||
                !_world.TrySetBelt(5, 1, Direction.East) ||
                !_world.TrySetBelt(5, 3, Direction.East))
                throw new InvalidOperationException("Smoke check: repair failed.");
            _message = "SMOKE REPAIR COMPLETE";
            _paused = false;
        }
    }
    private void Reset()
    {
        _world = new DispatchWorld(_scenarios[_scenario]);
        _accumulator = 0; _paused = true; _message = "READY - PAINT CONVEYORS";
    }
    private bool Pressed(KeyboardState state, Keys key) => state.IsKeyDown(key) && !_previous.IsKeyDown(key);
    private (int X, int Y, int Cell) Layout()
    {
        int width = CanvasWidth, height = CanvasHeight;
        int cell = Math.Max(10, Math.Min((width - 348) / _world.Width, (height - 150) / _world.Height));
        cell = Math.Min(64, cell);
        return (24, 104, cell);
    }

    private Point CanvasPosition(MouseState state)
    {
        Rectangle bounds = Window.ClientBounds;
        return new Point(state.X * CanvasWidth / Math.Max(1, bounds.Width),
            state.Y * CanvasHeight / Math.Max(1, bounds.Height));
    }

    protected override void Update(GameTime gameTime)
    {
        if (_smoke)
        {
            _world.Step();
            if (!_world.Metrics.Conserved) throw new InvalidOperationException("Smoke check: cargo balance.");
            if (_frames >= 30)
            {
                if (_world.Metrics.Delivered == 0) throw new InvalidOperationException("Smoke check: no deliveries after repair.");
                Console.WriteLine($"LAB-SMOKE OK: frames={_frames}, ticks={_world.Metrics.Tick}, delivered={_world.Metrics.Delivered}, hash={_world.StateHash()}");
                Exit();
            }
            return;
        }
        KeyboardState keys = Keyboard.GetState();
        MouseState mouse = Mouse.GetState();
        Point cursor = CanvasPosition(mouse);
        if (Pressed(keys, Keys.Escape)) Exit();
        if (Pressed(keys, Keys.Space)) { _paused = !_paused; _accumulator = 0; }
        if (Pressed(keys, Keys.N)) { _paused = true; _world.Step(); }
        if (Pressed(keys, Keys.R)) Reset();
        if (Pressed(keys, Keys.Tab)) { _scenario = (_scenario + 1) % _scenarios.Length; Reset(); }
        if (Pressed(keys, Keys.F2)) _atlas = !_atlas;
        if (Pressed(keys, Keys.OemPlus) || Pressed(keys, Keys.Add)) _speed = Math.Min(8, _speed * 2);
        if (Pressed(keys, Keys.OemMinus) || Pressed(keys, Keys.Subtract)) _speed = Math.Max(1, _speed / 2);
        if (Pressed(keys, Keys.D1)) _brush = Direction.North;
        if (Pressed(keys, Keys.D2)) _brush = Direction.East;
        if (Pressed(keys, Keys.D3)) _brush = Direction.South;
        if (Pressed(keys, Keys.D4)) _brush = Direction.West;
        if (!_atlas)
        {
            var (gx, gy, cell) = Layout();
            if (cursor.X >= gx && cursor.Y >= gy)
            {
                int x = (cursor.X - gx) / cell, y = (cursor.Y - gy) / cell;
                if (_world.Contains(x, y))
                {
                    if (mouse.LeftButton == ButtonState.Pressed)
                        _message = _world.TrySetBelt(x, y, _brush) ? "BELT ROUTED" : "CELL LOCKED";
                    if (mouse.RightButton == ButtonState.Pressed)
                        _message = _world.TrySetBelt(x, y, null) ? "BELT REMOVED" : "CELL LOCKED";
                }
            }
        }
        if (!_paused)
        {
            // Fixed simulation time, independent of render frequency. Cap catch-up.
            _accumulator += Math.Min(gameTime.ElapsedGameTime.TotalSeconds, .25) * _speed;
            double period = 1d / _world.TicksPerSecond;
            int steps = 0;
            while (_accumulator >= period && steps++ < 120) { _world.Step(); _accumulator -= period; }
        }
        _previous = keys;
        base.Update(gameTime);
    }

    private void Fill(Rectangle rect, Color color)
    {
        if (rect.Width > 0 && rect.Height > 0) _batch.Draw(_pixel, rect, color);
    }
    private void Label(string value, int x, int y, int scale = 2, Color? color = null) =>
        _text.Draw(_batch, value, x, y, scale, color ?? White);
    private void Border(Rectangle r, Color color)
    {
        Fill(new Rectangle(r.X, r.Y, r.Width, 2), color);
        Fill(new Rectangle(r.X, r.Bottom - 2, r.Width, 2), color);
        Fill(new Rectangle(r.X, r.Y, 2, r.Height), color);
        Fill(new Rectangle(r.Right - 2, r.Y, 2, r.Height), color);
    }
    private void Arrow(Rectangle r, Direction direction, Color color)
    {
        int length = Math.Max(4, r.Width / 3), w = Math.Max(2, r.Width / 13);
        int x = r.Center.X, y = r.Center.Y;
        var rotation = direction switch { Direction.East => 0f, Direction.South => MathHelper.PiOver2,
            Direction.West => MathHelper.Pi, _ => -MathHelper.PiOver2 };
        Vector2 center = new(x, y);
        _batch.Draw(_pixel, center, null, color, rotation, new Vector2(.5f, .5f),
            new Vector2(length * 2, w), SpriteEffects.None, 0f);
        Vector2 tip = center + new Vector2(MathF.Cos(rotation) * length, MathF.Sin(rotation) * length);
        foreach (float angle in new[] { rotation + MathHelper.Pi * .75f, rotation - MathHelper.Pi * .75f })
            _batch.Draw(_pixel, tip, null, color, angle, new Vector2(0, .5f), new Vector2(length * .75f, w), SpriteEffects.None, 0f);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_canvas);
        GraphicsDevice.Clear(Ink);
        _batch.Begin(samplerState: SamplerState.PointClamp);
        const int width = CanvasWidth, height = CanvasHeight;
        Fill(new Rectangle(0, 0, width, 82), Panel);
        Fill(new Rectangle(0, 80, width, 2), Amber);
        Label("INDUSTRIAL DISPATCH", 24, 18, 3, Amber);
        Label("DETERMINISTIC LOGISTICS LABORATORY", 24, 50, 2, Muted);
        var (gx, gy, cell) = Layout();
        if (_atlas)
        {
            float scale = Math.Min((width - 48f) / _factory.Width, (height - 180f) / _factory.Height);
            _batch.Draw(_factory, new Vector2(24, 100), null, Color.White, 0, Vector2.Zero, Math.Max(.05f, scale), SpriteEffects.None, 0);
            Label("FACTORY ATLAS - F2 TO RETURN", 24, height - 38, 2, Amber);
        }
        else
        {
            for (int y = 0; y < _world.Height; y++)
            for (int x = 0; x < _world.Width; x++)
            {
                var r = new Rectangle(gx + x * cell, gy + y * cell, cell - 2, cell - 2);
                Tile tile = _world.TileAt(x, y);
                Color color = tile.Kind switch { TileKind.Wall => new(48, 61, 72),
                    TileKind.Belt => new(40, 78, 93), TileKind.Source => new(29, 119, 111),
                    TileKind.Sink => new(134, 83, 35), _ => new(25, 38, 50) };
                Fill(r, color); Border(r, Line);
                if (tile.Kind is TileKind.Source or TileKind.Belt) Arrow(r, tile.Direction, tile.Kind == TileKind.Source ? White : Teal);
                if (tile.Kind == TileKind.Sink) Label("X", r.X + cell / 2 - 5, r.Y + cell / 2 - 7, cell >= 32 ? 2 : 1, Amber);
                if (_world.CargoAt(x, y) != 0)
                {
                    int size = Math.Max(4, cell * 2 / 5);
                    var cargo = new Rectangle(r.Center.X - size / 2, r.Center.Y - size / 2, size, size);
                    Fill(cargo, Amber); Border(cargo, White);
                    if (size >= 12) _batch.Draw(_freight, cargo, Color.White);
                }
            }
            Point cursor = CanvasPosition(Mouse.GetState());
            if (cursor.X >= gx && cursor.Y >= gy)
            {
                int x = (cursor.X - gx) / cell, y = (cursor.Y - gy) / cell;
                if (_world.Contains(x, y)) Border(new Rectangle(gx + x * cell, gy + y * cell, cell - 2, cell - 2), Amber);
            }
            int panelX = Math.Max(gx + _world.Width * cell + 24, width - 300);
            Fill(new Rectangle(panelX - 12, 94, 290, Math.Max(272, height - 160)), Panel);
            Label("SCENARIO", panelX, 112, 2, Muted); Label(_world.Name, panelX, 134, 2, Amber);
            var metrics = _world.Metrics;
            string[] names = { "TICK", "SPAWNED", "DELIVERED", "IN TRANSIT", "BLOCKED MOVES" };
            long[] values = { metrics.Tick, metrics.Spawned, metrics.Delivered, metrics.InTransit, metrics.BlockedMoves };
            for (int i = 0; i < names.Length; i++)
            {
                Label(names[i], panelX, 174 + i * 42, 1, Muted);
                Label(values[i].ToString(System.Globalization.CultureInfo.InvariantCulture), panelX, 186 + i * 42, 2, i == 2 ? Teal : White);
            }
            Label(metrics.Conserved ? "CARGO BALANCE: PASS" : "CARGO BALANCE: FAIL", panelX, 405, 2, metrics.Conserved ? Teal : Color.Red);
            Label((_paused ? "PAUSED " : "RUNNING ") + _speed + "X", panelX, 443, 2, Amber);
            Label("BRUSH: " + _brush, panelX, 474, 2, White);
            Label("SPACE PLAY/PAUSE", panelX, 520, 1, Muted);
            Label("N STEP / R RESET / TAB SCENARIO", panelX, 536, 1, Muted);
            Label("1-4 SELECT BELT DIRECTION", panelX, 552, 1, Muted);
            Label("LEFT PLACE / RIGHT REMOVE", panelX, 568, 1, Muted);
            Label("+/- SPEED / F2 ATLAS", panelX, 584, 1, Muted);
            Label("ESC EXIT", panelX, 600, 1, Muted);
            int footer = Math.Max(gy + _world.Height * cell + 16, height - 70);
            Label(_message, 24, footer, 2, Amber);
            Label("SOURCE / CONVEYOR / SINK     |     JSON SCENARIOS     |     FIXED TICKS", 24, footer + 28, 1, Muted);
        }
        _batch.End();
        _frames++;
        if (_smoke && _frames == 30 && _screenshot is not null)
        {
            GraphicsDevice.SetRenderTarget(null);
            using var file = File.Create(_screenshot);
            _canvas.SaveAsPng(file, width, height);
        }
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Ink);
        _batch.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(_canvas, GraphicsDevice.Viewport.Bounds, Color.White);
        _batch.End();
        base.Draw(gameTime);
    }

    protected override void UnloadContent()
    {
        _text.Dispose(); _canvas.Dispose(); _pixel.Dispose(); _batch.Dispose();
        base.UnloadContent();
    }
}
