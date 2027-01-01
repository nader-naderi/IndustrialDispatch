using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using IndustrialDispatch.Simulation;

namespace IndustrialDispatch;

/// <summary>The playable contract campaign; original laboratory remains available with --lab.</summary>
public sealed partial class CampaignGame : Game
{
    private const int W = 1280, H = 800, Cell = 60, GridX = 28, GridY = 162;
    private static readonly Color Ink = new(12, 19, 26), Panel = new(25, 38, 48), Frame = new(58, 77, 89);
    private static readonly Color Paper = new(234, 241, 238), Dim = new(155, 181, 190);
    private static readonly Color Yellow = new(255, 195, 74), Mint = new(92, 212, 176), Red = new(250, 114, 110);
    private static readonly Rectangle RunButton = new(923, 552, 155, 40), StepButton = new(1086, 552, 164, 40);
    private static readonly Rectangle HintButton = new(923, 602, 155, 38), ResetButton = new(1086, 602, 164, 38);
    private static readonly Rectangle NextButton = new(465, 480, 340, 50), ReplayButton = new(465, 542, 340, 42);
    private readonly GraphicsDeviceManager _graphics;
    private readonly bool _smoke;
    private readonly string? _screenshot;
    private readonly int _smokeLevel;
    private SpriteBatch _batch = null!;
    private PixelText _font = null!;
    private Texture2D _pixel = null!;
    private CampaignArt _art = null!;
    private RenderTarget2D _canvas = null!;
    private CampaignCatalog _catalog = null!;
    private CampaignProgress _progress = null!;
    private ProgressStore? _store;
    private ContractSession _session = null!;
    private readonly Dictionary<long, Point> _previousCargo = new();
    private IReadOnlyList<SourceRoute> _routes = Array.Empty<SourceRoute>();
    private int _inspectedRevision = -1;
    private bool _showRoutes = true, _showPressure = true;
    private int _index, _speed = 1, _frames, _smokeTickFrame = -1, _delivered;
    private double _clock, _pulse;
    private string _message = "PLAN YOUR ROUTE.  PRESS SPACE TO DISPATCH.";
    private Direction _brush = Direction.East;
    private KeyboardState _previousKeys;
    private MouseState _previousMouse;
    private bool _recorded, _captured, _saveFailed, _smokePrepared, _outcomeCaptured;
    private Point _cursor, _keyboardCell;
    private bool _keyboardMode, _focusSuppressed;
    private Color _messageColor = Dim;
    public CampaignGame(bool smoke = false, string? screenshot = null, int smokeLevel = 1, bool menuSmoke = false)
    {
        _smoke = smoke; _screenshot = screenshot; _smokeLevel = smokeLevel; _menuSmoke=menuSmoke;
        InitializePreferences();
        _graphics = new GraphicsDeviceManager(this);
        var initial=_preferences.WindowSize;
        if(!_smoke)
        {
            var display=GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            initial=_preferences.WindowFit(display.Width,display.Height);
            _preferences=_preferences.ForDisplay(display.Width,display.Height);
        }
        _graphics.PreferredBackBufferWidth=initial.Width;
        _graphics.PreferredBackBufferHeight=initial.Height;
        Content.RootDirectory = "Content"; Window.Title = "Industrial Dispatch - Contract Campaign";
        Window.AllowUserResizing = true; IsMouseVisible = true;
    }
    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice); _font = new PixelText(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1); _pixel.SetData(new[]{Color.White});
        _art = new CampaignArt(Content);
        _canvas = new RenderTarget2D(GraphicsDevice,W,H,false,SurfaceFormat.Color,DepthFormat.None,0,RenderTargetUsage.PreserveContents);
        _catalog = CampaignCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Content", "Levels"));
        string? warning = null;
        if (_smoke) _progress = new CampaignProgress();
        else
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(local))
            {
                _store = new ProgressStore(Path.Combine(local, "IndustrialDispatch", "progress.json"));
                (_progress, warning) = _store.Load();
            }
            else { _progress = new CampaignProgress(); warning = "PROGRESS STORAGE UNAVAILABLE"; }
        }
        _navigation=new CampaignNavigation(_catalog,_progress);
        Begin(_progress.FirstUnfinished(_catalog));
        if (warning != null) _frontNotice=warning;
        if (_smoke&&!_menuSmoke)
        {
            Begin(_smokeLevel >= 1 && _smokeLevel <= _catalog.Count ? _smokeLevel - 1 : throw new ArgumentOutOfRangeException(nameof(_smokeLevel)));
            _navigation.BeginPlaying();
        }
    }
    private void PrepareSmokeRoute()
    {
            foreach (var route in _session.Contract.Hints)
                if (!_session.TryEdit(route.X,route.Y,route.Direction)) throw new InvalidOperationException("Campaign smoke could not route hint.");
            RefreshRoutes();
            if (System.Linq.Enumerable.Any(_routes,r=>!r.Connected))
                throw new InvalidOperationException("Campaign smoke topology is incomplete.");
            if (!_session.Undo()) throw new InvalidOperationException("Campaign smoke undo failed.");
            RefreshRoutes();
            if (!System.Linq.Enumerable.Any(_routes,r=>!r.Connected))
                throw new InvalidOperationException("Campaign smoke undo did not change coverage.");
            var last = _session.Contract.Hints[_session.Contract.Hints.Count-1];
            if (!_session.TryEdit(last.X,last.Y,last.Direction)) throw new InvalidOperationException("Campaign smoke redo edit failed.");
            RefreshRoutes();
            _session.ToggleRun(); SetMessage("SCRIPTED REFERENCE - DISPATCH RUNNING",Mint);
        _smokePrepared = true;
    }
    private void Begin(int index)
    {
        _index = index; _session = new ContractSession(_catalog[index]); ResetFeedback(); _ignorePointerUntilRelease=true;
        _clock = 0; _speed = 1; _recorded = false; _saveFailed = false; _delivered = 0; _keyboardCell = new Point(2,1); _keyboardMode = false; _previousCargo.Clear();
        _brush = Direction.East;
        _inspectedRevision = -1;
        RefreshRoutes();
        SetMessage("PLAN YOUR ROUTE. PRESS SPACE TO DISPATCH.", Dim);
    }
    private void RefreshRoutes()
    {
        if (_inspectedRevision == _session.EditRevision) return;
        _routes = RouteInspection.Inspect(_session.World);
        _inspectedRevision = _session.EditRevision;
    }
    private void SetMessage(string text, Color color) { _message=text; _messageColor=color; }
    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && !_previousKeys.IsKeyDown(key);
    private Point CanvasPosition(MouseState state)
    {
        var bounds = Window.ClientBounds;
        var fit=CanvasViewport.Fit(bounds.Width,bounds.Height);
        return fit.TryMap(state.X,state.Y,out int x,out int y)?new Point(x,y):new Point(-1,-1);
    }
    private bool Terminal => _session.Phase is ContractPhase.Won or ContractPhase.Lost;
    private void Toggle()
    {
        if (_session.ToggleRun())
        {
            _clock = 0;
            SetMessage(_session.Phase == ContractPhase.Running ? "DISPATCH ACTIVE - WATCH DELIVERY PROGRESS" : "PAUSED - REROUTE OR STEP", Mint);
        }
    }
    private void Hint()
    {
        var hint = _session.RequestHint();
        if (hint is { } h) { _brush=h.Direction; SetMessage($"HINT: PLACE {_brush} BELT IN THE HIGHLIGHTED CELL",Yellow); }
        else SetMessage(_session.CanEdit ? "REFERENCE ROUTE COMPLETE - START DISPATCH" : "PAUSE BEFORE REQUESTING A HINT",Yellow);
    }
    private void CheckOutcome()
    {
        if (_session.World.Metrics.Delivered > _delivered)
        {
            DeliveryFeedback(); _delivered = (int)_session.World.Metrics.Delivered; _pulse = _preferences.ReducedMotion?0:0.25;
        }
        if (_session.Phase == ContractPhase.Won && !_recorded)
        {
            _recorded = true; Cue(FeedbackCue.Complete);
            _progress.Record(_session.Contract.Id, _session.Result!.Value);
            if (_store != null)
            {
                try { _store.Save(_progress); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                { _saveFailed = true; SetMessage("PROGRESS COULD NOT BE SAVED - SESSION STILL AVAILABLE", Yellow); }
            }
        }
    }
    private void Next()
    {
        if (_session.Phase == ContractPhase.Won && _index+1 < _catalog.Count && _progress.IsUnlocked(_catalog,_index+1)) Begin(_index+1);
        else if (_session.Phase == ContractPhase.Lost) Begin(_index);
        else if (_session.Phase == ContractPhase.Won) _navigation.Home();
    }
    private void Cycle()
    {
        for(int i=1;i<_catalog.Count;i++)
        {
            int idx=(_index+i)%_catalog.Count;
            if(_progress.IsUnlocked(_catalog,idx)){ Begin(idx);return; }
        }
    }

    protected override void Update(GameTime gameTime)
    {
        _pulse = Math.Max(0,_pulse-gameTime.ElapsedGameTime.TotalSeconds);
        UpdateFeedback((float)gameTime.ElapsedGameTime.TotalSeconds);
        if(_smoke)
        {
            if(AdvanceMenuSmoke())return;
            // Render one real unedited planning frame before solving.
            if (_frames == 0) return;
            if (!_smokePrepared) PrepareSmokeRoute();
            if (_smokeTickFrame != _frames) { _smokeTickFrame = _frames; AdvanceFrame(); CheckOutcome(); }
            if (_session.Phase==ContractPhase.Lost) throw new InvalidOperationException("Campaign smoke lost selected contract.");
            if (_frames>=34 && _session.Phase==ContractPhase.Won && (_screenshot==null||_outcomeCaptured))
            {
                Console.WriteLine($"CAMPAIGN-SMOKE OK: frames={_frames}, delivered={_session.Result!.Value.Delivered}, stars={_session.Result.Value.Stars}, score={_session.Result.Value.Score}, contract={_session.Contract.Id}, depotGoalsMet={_session.DepotGoalsMet}, sourceGoalsMet={_session.SourceGoalsMet}");
                Console.WriteLine($"FEEDBACK-SMOKE OK: audioAttempts={_audioAttempts}, audioPlayed={_audioPlayed}, audioUnavailable={_audioUnavailable}, peakParticles={_peakParticles}, reducedMotion={_preferences.ReducedMotion}, soundEnabled={_preferences.SoundEffects}");
                if(!_preferences.ReducedMotion&&_peakParticles==0)throw new InvalidOperationException("No visual delivery feedback.");
                if(_preferences.ReducedMotion&&_peakParticles!=0)throw new InvalidOperationException("Reduced motion created particles.");
                Exit();
            }
            return;
        }
        var keys=Keyboard.GetState(); var mouse=Mouse.GetState();
        // Poll while inactive but do not execute menu or gameplay commands.
        if(!IsActive)
        {
            if(_navigation.Screen==CampaignScreen.Playing&&_session.Phase==ContractPhase.Running)
            {Toggle();SetMessage("PAUSED - WINDOW LOST FOCUS",Yellow);}
            _focusSuppressed=true;_ignorePointerUntilRelease=true;
            _cursor=new Point(-1,-1);_previousKeys=keys;_previousMouse=mouse;return;
        }
        if(_focusSuppressed)
        {
            _focusSuppressed=false;_previousKeys=keys;_previousMouse=mouse;return;
        }
        _cursor=CanvasPosition(mouse);
        if(mouse.X!=_previousMouse.X||mouse.Y!=_previousMouse.Y)_keyboardMode=false;
        bool clicked=mouse.LeftButton==ButtonState.Pressed && _previousMouse.LeftButton!=ButtonState.Pressed;
        if(_pendingDiscard!=ShiftDiscardAction.None)
        {
            UpdateDiscard(keys,clicked);
            _previousKeys=keys;_previousMouse=mouse;return;
        }
        if(_navigation.Screen!=CampaignScreen.Playing)
        {
            UpdateFrontEnd(keys,clicked);
            _previousKeys=keys;_previousMouse=mouse;
            return;
        }
        if(Pressed(keys,Keys.Escape))
        {
            if(_session.Phase==ContractPhase.Running)Toggle();
            _navigation.OpenPause();_ignorePointerUntilRelease=true;_previousKeys=keys;_previousMouse=mouse;return;
        }
        if(mouse.LeftButton==ButtonState.Released&&mouse.RightButton==ButtonState.Released)_ignorePointerUntilRelease=false;
        if(Pressed(keys,Keys.R)||!Terminal&&clicked&&ResetButton.Contains(_cursor))
        {RequestDiscard(ShiftDiscardAction.Retry);_previousKeys=keys;_previousMouse=mouse;return;}
        if(Pressed(keys,Keys.Tab))
        {RequestDiscard(ShiftDiscardAction.Cycle);_previousKeys=keys;_previousMouse=mouse;return;}
        if(Terminal)
        {
            if(Pressed(keys,Keys.Enter)||clicked&&NextButton.Contains(_cursor)) Next();
            else if(clicked&&ReplayButton.Contains(_cursor)) Begin(_index);
        }
        else
        {
            if(Pressed(keys,Keys.Space)||clicked&&RunButton.Contains(_cursor)) Toggle();
            if(Pressed(keys,Keys.N)||clicked&&StepButton.Contains(_cursor)){_clock=0;_session.SingleStep();}
            if(Pressed(keys,Keys.H)||clicked&&HintButton.Contains(_cursor))Hint();
            if(Pressed(keys,Keys.V)) _showRoutes = !_showRoutes;
            if(Pressed(keys,Keys.T)) _showPressure = !_showPressure;
            if(Pressed(keys,Keys.U))
                SetMessage(_session.Undo()?"EDIT UNDONE":"NO EDITS TO UNDO SINCE LAST TICK",_session.CanEdit?Mint:Yellow);

            // Only rotate over the playfield or compass controls, never in menus, outcome
            // overlays, letterbox space or while the game window is inactive.
            var boardBounds=new Rectangle(GridX,GridY,_session.World.Width*Cell,_session.World.Height*Cell);
            bool brushHover=false;
            for(int i=0;i<4;i++) brushHover|=BrushRect(i).Contains(_cursor);
            if(IsActive&&!_ignorePointerUntilRelease&&(boardBounds.Contains(_cursor)||brushHover))
                _brush=CompassBrush.Scroll(_brush,mouse.ScrollWheelValue-_previousMouse.ScrollWheelValue);
            if(Pressed(keys,Keys.D1))_brush=Direction.North;
            if(Pressed(keys,Keys.D2))_brush=Direction.East;
            if(Pressed(keys,Keys.D3))_brush=Direction.South;
            if(Pressed(keys,Keys.D4))_brush=Direction.West;
            if(Pressed(keys,Keys.Left)||Pressed(keys,Keys.Right)||Pressed(keys,Keys.Up)||Pressed(keys,Keys.Down))
            {
                _keyboardMode=true;
                _keyboardCell=new Point(Math.Clamp(_keyboardCell.X+(Pressed(keys,Keys.Right)?1:0)-(Pressed(keys,Keys.Left)?1:0),0,_session.World.Width-1),
                    Math.Clamp(_keyboardCell.Y+(Pressed(keys,Keys.Down)?1:0)-(Pressed(keys,Keys.Up)?1:0),0,_session.World.Height-1));
            }
            if(Pressed(keys,Keys.P)||Pressed(keys,Keys.Delete))
            {
                _keyboardMode=true;
                ApplyEdit(_keyboardCell.X,_keyboardCell.Y,Pressed(keys,Keys.Delete)?null:_brush);
            }
            if(Pressed(keys,Keys.OemPlus)||Pressed(keys,Keys.Add))_speed=Math.Min(4,_speed*2);
            if(Pressed(keys,Keys.OemMinus)||Pressed(keys,Keys.Subtract))_speed=Math.Max(1,_speed/2);
            for(int i=0;i<4;i++)if(clicked&&BrushRect(i).Contains(_cursor))_brush=(Direction)i;
            if(_cursor.X>=GridX&&_cursor.Y>=GridY)
            {
                int x=(_cursor.X-GridX)/Cell,y=(_cursor.Y-GridY)/Cell;
                if(!_ignorePointerUntilRelease&&_session.World.Contains(x,y) && (mouse.LeftButton==ButtonState.Pressed||mouse.RightButton==ButtonState.Pressed))
                {
                    _keyboardMode=false;_keyboardCell=new Point(x,y);
                    ApplyEdit(x,y,mouse.RightButton==ButtonState.Pressed?null:_brush);
                }
            }

            if(_session.Phase==ContractPhase.Running)
            {
                _clock+=Math.Min(gameTime.ElapsedGameTime.TotalSeconds,.25)*_speed;
                double period=1.0/_session.World.TicksPerSecond;
                int count=0;
                while(_clock>=period&&count++<120&&_session.Phase==ContractPhase.Running){_clock-=period;AdvanceFrame();}
            }
            RefreshRoutes();
            CheckOutcome();
        }
        _previousKeys=keys;_previousMouse=mouse;
        base.Update(gameTime);
    }

    private void AdvanceFrame()
    {
        _previousCargo.Clear();
        for (int y=0;y<_session.World.Height;y++)
        for (int x=0;x<_session.World.Width;x++)
        {
            long id=_session.World.CargoAt(x,y);
            if(id!=0)_previousCargo[id]=new Point(x,y);
        }
        _session.Advance();
    }

    private void ApplyEdit(int x,int y,Direction? direction)
    {
        int revision=_session.EditRevision;
        switch(_session.Edit(x,y,direction))
        {
            case EditResult.Accepted: if(_session.EditRevision!=revision){BurstAt(x,y,false);Cue(direction.HasValue?FeedbackCue.Build:FeedbackCue.Remove);} SetMessage("ROUTE EDITED",Mint);break;
            case EditResult.BudgetExceeded: Cue(FeedbackCue.Rejected);SetMessage("NO BELTS LEFT - REMOVE A BELT TO REFUND STOCK",Yellow);break;
            case EditResult.Locked: Cue(FeedbackCue.Rejected);SetMessage("FIXED STRUCTURE OR OCCUPIED BELT",Yellow);break;
            case EditResult.NotPlanning: Cue(FeedbackCue.Rejected);SetMessage("PAUSE THE SHIFT TO EDIT THE ROUTE",Yellow);break;
        }
    }

    private static Rectangle BrushRect(int i)=>new(923+i*83,495,77,43);
    private void Fill(Rectangle r,Color color){if(r.Width>0&&r.Height>0)_batch.Draw(_pixel,r,color);}
    private void Border(Rectangle r,Color color,int stroke=2)
    {
        Fill(new Rectangle(r.X,r.Y,r.Width,stroke),color);
        Fill(new Rectangle(r.X,r.Bottom-stroke,r.Width,stroke),color);
        Fill(new Rectangle(r.X,r.Y,stroke,r.Height),color);
        Fill(new Rectangle(r.Right-stroke,r.Y,stroke,r.Height),color);
    }
    private void Text(string s,int x,int y,int scale=2,Color? c=null)=>_font.Draw(_batch,s,x,y,scale,c??Paper);
    private void Wrap(string s,int x,int y,int max,int scale,Color color)
    {
        string row="";
        foreach(string word in s.Split(' ',StringSplitOptions.RemoveEmptyEntries))
        {
            if(row.Length>0&&row.Length+1+word.Length>max){Text(row,x,y,scale,color);y+=10*scale;row="";}
            row+=(row.Length==0?"":" ")+word;
        }
        if(row.Length>0)Text(row,x,y,scale,color);
    }
    private void Button(Rectangle r,string label,Color accent,bool enabled=true)
    {
        Color fill=!enabled?new Color(30,40,44):r.Contains(_cursor)?new Color(57,78,82):new Color(37,54,60);
        Fill(r,fill);Border(r,enabled?accent:Frame);
        int x=r.Center.X-label.Length*6, y=r.Center.Y-7;
        Text(label,x,y,2,enabled?accent:Dim);
    }
    private void Bar(int x,int y,int width,float portion,Color c)
    {
        Fill(new Rectangle(x,y,width,10),Ink);
        Fill(new Rectangle(x,y,(int)(width*Math.Clamp(portion,0f,1f)),10),c);
        Border(new Rectangle(x,y,width,10),Frame,1);
    }
    private void Arrow(Rectangle r,Direction direction,Color color)
    {
        float angle=direction switch{Direction.East=>0,Direction.South=>MathHelper.PiOver2,Direction.West=>MathHelper.Pi,_=>-MathHelper.PiOver2};
        float length=r.Width*.26f; Vector2 center=new(r.Center.X,r.Center.Y);
        _batch.Draw(_pixel,center,null,color,angle,new Vector2(.5f,.5f),new Vector2(length*2,4),SpriteEffects.None,0);
        Vector2 tip=center+new Vector2(MathF.Cos(angle)*length,MathF.Sin(angle)*length);
        _batch.Draw(_pixel,tip,null,color,angle+MathHelper.Pi*.75f,new Vector2(0,.5f),new Vector2(length*.8f,4),SpriteEffects.None,0);
        _batch.Draw(_pixel,tip,null,color,angle-MathHelper.Pi*.75f,new Vector2(0,.5f),new Vector2(length*.8f,4),SpriteEffects.None,0);
    }
    private void Board()
    {
        var world=_session.World;
        Rectangle outer=new(GridX-5,GridY-5,world.Width*Cell+10,world.Height*Cell+10);
        Fill(outer,new Color(22,31,37));Border(outer,Frame);
        for(int y=0;y<world.Height;y++)for(int x=0;x<world.Width;x++)
        {
            var r=new Rectangle(GridX+x*Cell,GridY+y*Cell,Cell-3,Cell-3);
            var tile=world.TileAt(x,y);
            Fill(r,new Color(27,39,45));
            _art.Tile(_batch,r,_session.Contract.Theme,tile.Kind);
            Border(r,tile.Kind==TileKind.Source?Mint:tile.Kind==TileKind.Sink?Yellow:Frame,1);
            if(tile.Kind==TileKind.Belt)Arrow(r,tile.Direction,Mint);
            if(tile.Kind==TileKind.Source)
            {
                _art.Vehicle(_batch,r,_index+x+y,tile.Direction);
                int sourceIndex=SourceIndex(x,y);
                Text(sourceIndex>=0?$"IN {(char)('A'+sourceIndex)}":"IN",r.X+4,r.Y+4,1,Paper);
                if(sourceIndex>=0)
                {
                    var goal=_session.Contract.SourceGoals[sourceIndex];long delivered=world.SourceAt(x,y).Delivered;
                    Fill(new Rectangle(r.X+1,r.Bottom-12,r.Width-2,11),Ink);
                    Text($"{delivered}/{goal.Minimum}",r.X+4,r.Bottom-10,1,delivered>=goal.Minimum?Mint:Yellow);
                }
                Arrow(new Rectangle(r.X+35,r.Y+3,19,19),tile.Direction,Paper);
            }
            if(tile.Kind==TileKind.Sink)
            {
                _art.Vehicle(_batch,r,_index+x+y+1,Direction.North);
                Border(r,_pulse>0?Paper:Yellow,_pulse>0?3:2);
                int goalIndex = DepotIndex(x,y);
                Text(goalIndex>=0?$"OUT {(char)('A'+goalIndex)}":"OUT",r.X+4,r.Y+4,1,Yellow);
                if(goalIndex>=0)
                {
                    var goal=_session.Contract.DepotGoals[goalIndex];
                    long delivered=world.DeliveredAt(x,y);
                    Fill(new Rectangle(r.X+1,r.Bottom-12,r.Width-2,11),Ink);
                    Text($"{delivered}/{goal.Minimum}",r.X+4,r.Bottom-10,1,delivered>=goal.Minimum?Mint:Yellow);
                }
            }
            if(_showRoutes && _session.CanEdit)
            {
                foreach(var route in _routes)
                {
                    if(route.Source == new GridCell(x,y))
                        Border(r,route.Connected?Mint:Yellow,3);
                    if(!route.Connected && route.End == new GridCell(x,y))
                    {
                        Border(r,Red,3);
                        Text(route.Status.ToString(),r.X+4,r.Y+45,1,Red);
                    }
                }
            }
            long wait=world.WaitAt(x,y);
            if(_showPressure&&wait>=2)
            {
                Border(r,wait>=5?Red:Yellow,3);
                Fill(new Rectangle(r.Right-29,r.Bottom-12,28,11),Ink);
                Text($"W{Math.Min(wait,99)}",r.Right-27,r.Bottom-10,1,wait>=5?Red:Yellow);
            }
            if(_session.ActiveHint is { } hint&&hint.X==x&&hint.Y==y)
            { Border(r,Yellow,3);Arrow(r,hint.Direction,Yellow); }
            if(!Terminal&&((_keyboardMode&&_keyboardCell.X==x&&_keyboardCell.Y==y)||(!_keyboardMode&&r.Contains(_cursor))))
            {
                Border(r,_session.CanEdit?Yellow:Dim,3);
                if(_session.CanEdit&&tile.Kind==TileKind.Floor)Arrow(r,_brush,Yellow);
            }
        }
        // Presentation-only interpolation, after drawing the entire grid.
        float blend = _session.Phase==ContractPhase.Running && !_smoke && !_preferences.ReducedMotion ?
            Math.Clamp((float)(_clock*world.TicksPerSecond),0f,1f) : 1f;
        for(int y=0;y<world.Height;y++)for(int x=0;x<world.Width;x++)
        {
            long id=world.CargoAt(x,y); if(id==0)continue;
            Point from=_previousCargo.TryGetValue(id,out Point prior)?prior:new Point(x,y);
            float px=MathHelper.Lerp(from.X,x,blend); float py=MathHelper.Lerp(from.Y,y,blend);
            var crate=new Rectangle(GridX+(int)(px*Cell)+Cell/2-14,GridY+(int)(py*Cell)+Cell/2-14,28,28);
            Fill(crate,new Color(127,83,39));_art.Freight(_batch,crate,id,_index);Border(crate,Yellow,1);
        }
    }
    private int SourceIndex(int x,int y)
    {
        var goals=_session.Contract.SourceGoals;
        for(int i=0;i<goals.Count;i++)if(goals[i].X==x&&goals[i].Y==y)return i;
        return -1;
    }
    private int DepotIndex(int x,int y)
    {
        var goals=_session.Contract.DepotGoals;
        for(int i=0;i<goals.Count;i++)if(goals[i].X==x&&goals[i].Y==y)return i;
        return -1;
    }
    private void PlanningGuide()
    {
        if (!_showRoutes)
        {
            Text("ROUTE CHECK OFF - V TO SHOW",28,707,2,Dim);
            return;
        }
        int connected=0;
        SourceRoute? firstProblem=null;
        foreach(var route in _routes)
        {
            if(route.Connected) connected++;
            else if(firstProblem is null) firstProblem=route;
        }
        string message;
        if(firstProblem is { } problem)
            message = problem.Status switch
            {
                RouteEnd.Gap => "FILL THE GAP ON A BELT PATH. AIM ARROWS FROM IN TO OUT.",
                RouteEnd.Wall => "A BELT POINTS AT A WALL. TURN THE ROUTE AROUND IT.",
                RouteEnd.OffMap => "A BELT POINTS OFF THE MAP. REDIRECT IT.",
                RouteEnd.Source => "ONE ROUTE POINTS INTO AN IN BAY. REDIRECT IT.",
                RouteEnd.Loop => "CARGO PATH LOOPS BACK. CHANGE A BELT TO REACH OUT.",
                _ => "CHECK THE ROUTE."
            };
        else message = _session.CanEdit
            ? "ALL BAYS CONNECTED. RUN TO TEST THE DEADLINE."
            : "ALL BAYS CONNECTED. DELIVERY RATE STILL MATTERS.";
        Text($"ROUTES {connected}/{_routes.Count}  {message}",28,707,2,firstProblem is null?Mint:Yellow);
    }
    private void Sidebar()
    {
        var m=_session.World.Metrics;var c=_session.Contract;
        Fill(new Rectangle(905,150,360,520),Panel);Border(new Rectangle(905,150,360,520),Frame);
        Text("CONTRACT CONTROL",923,167,2,Dim);
        Text("DELIVERED",923,200,2,Paper);
        Text($"{m.Delivered} / {c.DeliveryGoal}",923,228,4,_pulse>0?Yellow:Mint);
        Bar(923,261,326,(float)m.Delivered/c.DeliveryGoal,Mint);
        Text($"TIME LEFT  {Math.Max(0,c.TickLimit-m.Tick)} TICKS",923,289,2,Paper);
        Text($"GOLD BY TICK {c.GoldTickTarget}",923,308,1,Dim);
        Bar(923,321,326,(float)(c.TickLimit-m.Tick)/c.TickLimit,m.Tick>c.TickLimit*.75?Red:Yellow);
        Text($"BELTS IN STOCK  {_session.BeltsRemaining} / {c.BeltBudget}",923,342,2,Paper);
        Bar(923,367,326,c.BeltBudget==0?0:(float)_session.BeltsRemaining/c.BeltBudget,Yellow);
        if(c.SourceGoals.Count>0)
        {
            for(int i=0;i<c.SourceGoals.Count;i++)
            {
                var goal=c.SourceGoals[i];long delivered=_session.World.SourceAt(goal.X,goal.Y).Delivered;
                Text($"BAY {(char)('A'+i)} {delivered}/{goal.Minimum} {(delivered>=goal.Minimum?"MET":"OPEN")}",923,392+i*24,2,delivered>=goal.Minimum?Mint:Yellow);
            }

        }
        else if(c.DepotGoals.Count>0)
        {
            for(int i=0;i<c.DepotGoals.Count;i++)
            {
                var goal=c.DepotGoals[i];
                long delivered=_session.World.DeliveredAt(goal.X,goal.Y);
                Text($"DEPOT {(char)('A'+i)} {delivered}/{goal.Minimum} {(delivered>=goal.Minimum?"MET":"OPEN")}",923,392+i*24,2,delivered>=goal.Minimum?Mint:Yellow);
            }
        }
        else
        {
            Text($"IN TRANSIT   {m.InTransit}",923,392,2,Dim);
            Text($"BLOCKED      {m.BlockedMoves}",923,416,2,Dim);
            Text($"HINTS USED   {_session.HintsUsed}",923,440,2,Dim);
        }
        Text($"BRUSH  {_brush}      {_speed}X SPEED",923,474,2,Paper);
        for(int i=0;i<4;i++){var r=BrushRect(i);bool selected=_brush==(Direction)i;Button(r,$"{i+1} {((Direction)i).ToString()[0]}",selected?Yellow:Mint,!Terminal);if(selected)Border(r,Yellow,3);}
        Button(RunButton,_session.Phase==ContractPhase.Running?"PAUSE":"RUN",Mint,!Terminal);
        Button(StepButton,"STEP",Paper,!Terminal);Button(HintButton,"HINT",Yellow,_session.CanEdit);
        Button(ResetButton,"RETRY",Paper);
        if(c.DepotGoals.Count>0||c.SourceGoals.Count>0)Text($"TRANSIT {m.InTransit}  BLOCKED {m.BlockedMoves}  HINTS {_session.HintsUsed}",923,647,1,Dim);
        Text(m.Conserved?"CARGO ACCOUNTED FOR":"CARGO BALANCE ERROR",923,c.DepotGoals.Count>0||c.SourceGoals.Count>0?660:649,1,m.Conserved?Mint:Red);
    }
    private void Outcome()
    {
        Fill(new Rectangle(0,0,W,H),new Color(0,0,0,210));
        var modal=new Rectangle(335,190,610,440);Fill(modal,Panel);Border(modal,_session.Phase==ContractPhase.Won?Mint:Red,3);
        var c=_session.Contract;var m=_session.World.Metrics;
        if(_session.Result is { } r)
        {
            Text("CONTRACT COMPLETE",365,216,3,Mint);
            Text($"STARS {r.Stars}/3  SCORE {r.Score}",365,255,3,Yellow);
            Text($"CARGO {r.Delivered}/{c.DeliveryGoal}   TICKS {r.Ticks}/{c.TickLimit}",365,301,2,Paper);
            Text("DELIVERY GOAL - MET",365,338,2,Mint);
            Text($"GOLD DEADLINE {c.GoldTickTarget} - {(r.Ticks<=c.GoldTickTarget?"MET":"MISSED")}",365,362,2,r.Ticks<=c.GoldTickTarget?Mint:Yellow);
            Text($"NO HINTS - {(r.HintsUsed==0?"MET":"MISSED")}",365,386,2,r.HintsUsed==0?Mint:Yellow);
            Text(_saveFailed?"PROGRESS SAVE FAILED":_store==null?"SESSION RESULT - NO SAVE FILE":"BEST RESULT RECORDED",365,434,2,_saveFailed?Yellow:Dim);
            Button(NextButton,_index+1<_catalog.Count?"NEXT CONTRACT":"CAMPAIGN COMPLETE - MENU",Mint);
        }
        else
        {
            Text("CONTRACT FAILED",365,216,3,Red);
            Text($"CARGO {m.Delivered}/{c.DeliveryGoal}   TICKS {m.Tick}/{c.TickLimit}",365,262,2,Paper);
            Text("TIME RAN OUT - REVIEW THE ROUTES",365,296,2,Yellow);
            int y=330;
            for(int i=0;i<c.DepotGoals.Count;i++)
            {
                var goal=c.DepotGoals[i];long total=_session.World.DeliveredAt(goal.X,goal.Y);
                Text($"DEPOT {(char)('A'+i)} {total}/{goal.Minimum} - {(total>=goal.Minimum?"MET":"MISSED")}",365,y,2,total>=goal.Minimum?Mint:Red);y+=24;
            }
            for(int i=0;i<c.SourceGoals.Count;i++)
            {
                var goal=c.SourceGoals[i];long total=_session.World.SourceAt(goal.X,goal.Y).Delivered;
                Text($"BAY {(char)('A'+i)} {total}/{goal.Minimum} - {(total>=goal.Minimum?"MET":"MISSED")}",365,y,2,total>=goal.Minimum?Mint:Red);y+=24;
            }
            Text("RETRY TO RESTORE STOCK AND REPLAN.",365,434,2,Dim);
            Button(NextButton,"RETRY CONTRACT",Yellow);
        }
        Button(ReplayButton,"REPLAY / R",Paper);
        Text("ENTER CONTINUE / R RETRY / ESC MENU",365,598,1,Dim);
    }

    private void DrawGameplay()
    {
        Fill(new Rectangle(0,0,W,77),Panel);Fill(new Rectangle(0,75,W,2),Yellow);
        Text("INDUSTRIAL DISPATCH",28,16,3,Yellow);Text("CONTRACT CAMPAIGN / V0.7",28,49,2,Dim);
        Text($"CONTRACT {_index+1:00} / {_catalog.Count:00}",945,18,2,Paper);
        Text(_session.Phase.ToString(),945,45,2,_session.Phase==ContractPhase.Running?Mint:Yellow);
        Text(_session.Contract.Title,28,86,3,Paper);
        Text(_session.World.Policy==ArbitrationPolicy.RoundRobin?"FAIR MERGE":_session.Contract.Theme==ContractTheme.NightCity?"NIGHT CITY":_session.Contract.Theme.ToString(),945,96,2,Dim);
        Text(_showPressure?"W: WAIT TICKS":"PRESSURE OFF - T",945,124,2,Yellow);
        Wrap(_session.Contract.Brief,28,112,72,2,Dim);
        Board();DrawFeedback();Sidebar();
        Text(_message,28,683,2,_messageColor);
        PlanningGuide();
        Text("L/R MOUSE BUILD/REMOVE   ARROWS P/DEL   SPACE RUN/PAUSE   N STEP   H HINT",28,732,2,Paper);
        Text("WHEEL / 1-4 BRUSH  U UNDO  V ROUTES  T PRESSURE  R RETRY  TAB CONTRACT  +/- SPEED  ESC MENU",28,750,2,Dim);
        int total=0;for(int i=0;i<_catalog.Count;i++)if(_progress.Best.TryGetValue(_catalog[i].Id,out var best))total+=best.Stars;
        Text($"CAMPAIGN STARS  {total} / {_catalog.Count*3}      COMPLETE CONTRACTS TO UNLOCK THE NEXT SHIFT",28,770,2,Yellow);
        if(Terminal)Outcome();
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_canvas); GraphicsDevice.Clear(Ink);_batch.Begin(samplerState:SamplerState.PointClamp);
        switch(_navigation.Screen)
        {
            case CampaignScreen.Home:DrawHome();break;
            case CampaignScreen.Contracts:DrawContracts();break;
            case CampaignScreen.Settings:DrawSettings();break;
            case CampaignScreen.Pause:DrawGameplay();if(_pendingDiscard==ShiftDiscardAction.None)DrawPause();break;
            default:DrawGameplay();break;
        }
        if(_pendingDiscard!=ShiftDiscardAction.None)DrawDiscard();
        _batch.End();_frames++;
        GraphicsDevice.SetRenderTarget(null);
        if(_smoke&&_screenshot!=null)
        {
            if(_menuSmoke)
            {
                if(_frames==1)CaptureCanvas(Path.ChangeExtension(_screenshot,"home.png"));
                else if(_navigation.Screen==CampaignScreen.Settings)CaptureCanvas(Path.ChangeExtension(_screenshot,"settings.png"));
                else if(_navigation.Screen==CampaignScreen.Contracts)CaptureCanvas(Path.ChangeExtension(_screenshot,"contracts.png"));
            }
            if(_navigation.Screen==CampaignScreen.Playing&&!_smokePlanningCaptured)
            {
                CaptureCanvas(Path.ChangeExtension(_screenshot,"planning.png"));_smokePlanningCaptured=true;
            }
            if(_navigation.Screen==CampaignScreen.Playing&&Terminal&&!_outcomeCaptured)
            {CaptureCanvas(Path.ChangeExtension(_screenshot,"outcome.png"));_outcomeCaptured=true;}
            if(_navigation.Screen==CampaignScreen.Playing&&!_captured&&_smokePrepared&&_frames>=(_smokeLevel>5?25:12))
            {CaptureCanvas(_screenshot);_captured=true;}
        }
        GraphicsDevice.Clear(Ink);_batch.Begin(samplerState:SamplerState.PointClamp);
        var fit=CanvasViewport.Fit(GraphicsDevice.Viewport.Width,GraphicsDevice.Viewport.Height);
        if(fit.Width>0&&fit.Height>0)_batch.Draw(_canvas,new Rectangle(fit.X,fit.Y,fit.Width,fit.Height),Color.White);
        _batch.End();
        base.Draw(gameTime);
    }
    protected override void UnloadContent()
    {
        DisposeFeedback();_font.Dispose();_canvas.Dispose();_pixel.Dispose();_batch.Dispose();base.UnloadContent();
    }
}
