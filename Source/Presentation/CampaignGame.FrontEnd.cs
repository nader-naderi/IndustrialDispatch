using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using IndustrialDispatch.Simulation;

namespace IndustrialDispatch;

/// <summary>Logical 1280x800 front-end drawing and input; navigation rules live in the testable model.</summary>
public sealed partial class CampaignGame
{
    private CampaignNavigation _navigation = null!;
    private DisplayPreferences _preferences=DisplayPreferences.Default, _draft=DisplayPreferences.Default;
    private DisplayPreferencesStore? _settingsStore;
    private string? _frontNotice;
    private bool _ignorePointerUntilRelease, _smokePlanningCaptured;
    private readonly bool _menuSmoke;
    private int _frontSmokeStage, _frontSmokeFrame=-1;

    private void InitializePreferences()
    {
        if(_smoke)return;
        string folder=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if(string.IsNullOrEmpty(folder))return;
        _settingsStore=new DisplayPreferencesStore(Path.Combine(folder,"IndustrialDispatch","settings.json"));
        (_preferences,_frontNotice)=_settingsStore.Load();
        _showRoutes=_preferences.RouteGuide;
    }

    private void ApplyPreferences()
    {
        var mode=GraphicsDevice.Adapter.CurrentDisplayMode;
        var chosen=_draft.ForDisplay(mode.Width,mode.Height);
        // Keep the 16:10 ratio, including desktops smaller than the lowest preset.
        var fit=chosen.WindowFit(mode.Width,mode.Height);
        var old=_preferences;
        try
        {
            _graphics.PreferredBackBufferWidth=fit.Width;
            _graphics.PreferredBackBufferHeight=fit.Height;
            _graphics.ApplyChanges();
            _preferences=chosen;
            _showRoutes=_preferences.RouteGuide;
            _frontNotice=chosen.Preset!=_draft.Preset?"WINDOW SIZE REDUCED TO FIT DISPLAY":"SETTINGS APPLIED";
            try { _settingsStore?.Save(chosen); }
            catch(Exception ex) when(ex is IOException or UnauthorizedAccessException)
            { _frontNotice="SETTINGS APPLIED - COULD NOT SAVE"; }
        }
        catch(InvalidOperationException)
        {
            _preferences=old; _showRoutes=old.RouteGuide;
            _frontNotice="DISPLAY CHANGE UNAVAILABLE";
        }
        _navigation.Back();
    }

    private void AdjustSetting(int direction)
    {
        switch(_navigation.Selection)
        {
            case 0:_draft=_draft.CycleSize(direction);break;
            case 1:_draft=_draft with{RouteGuide=!_draft.RouteGuide};break;
            case 2:_draft=_draft with{ReducedMotion=!_draft.ReducedMotion};break;
            case 3:_draft=_draft with{SoundEffects=!_draft.SoundEffects};break;
        }
    }

    private void ActivateMenu()
    {
        var old=_navigation.Screen;
        if(old==CampaignScreen.Pause&&_navigation.Selection!=0)
        {RequestDiscard(_navigation.Selection==1?ShiftDiscardAction.ReturnToCenter:ShiftDiscardAction.Quit);return;}
        var command=_navigation.Activate();
        if(old!=CampaignScreen.Settings&&_navigation.Screen==CampaignScreen.Settings)_draft=_preferences;
        switch(command.Action)
        {
            case MenuAction.StartContract:
                Begin(command.Index);_ignorePointerUntilRelease=true;break;
            case MenuAction.SettingsEdit:AdjustSetting(1);break;
            case MenuAction.ApplySettings:ApplyPreferences();break;
            case MenuAction.Quit:Exit();break;
            case MenuAction.Locked:_frontNotice="COMPLETE EARLIER CONTRACTS TO UNLOCK";break;
        }
    }

    private static readonly Rectangle BackButton=new(1062,67,177,34);
    private static readonly Rectangle PreviousPage=new(810,704,200,26), NextPage=new(1028,704,200,26);
    private static Rectangle HomeItem(int i)=>new(60,246+i*96,565,80);
    private static Rectangle SettingItem(int i)=>new(160,174+i*96,960,90);
    private static Rectangle ContractItem(int i)=>new(46+(i%2)*605,159+((i%8)/2)*139,585,121);
    private static Rectangle PauseItem(int i)=>new(382,340+i*76,516,60);

    private int MenuHit()
    {
        int start=_navigation.Screen==CampaignScreen.Contracts?_navigation.Selection/8*8:0;
        int stop=_navigation.Screen==CampaignScreen.Contracts?Math.Min(start+8,_navigation.Count):_navigation.Count;
        for(int i=start;i<stop;i++)
        {
            Rectangle rect=_navigation.Screen switch
            {
                CampaignScreen.Home=>HomeItem(i), CampaignScreen.Contracts=>ContractItem(i),
                CampaignScreen.Settings=>SettingItem(i),CampaignScreen.Pause=>PauseItem(i),_=>Rectangle.Empty
            };
            if(rect.Contains(_cursor))return i;
        }
        return -1;
    }

    private void UpdateFrontEnd(KeyboardState keys,bool clicked)
    {
        if(Pressed(keys,Keys.Escape)||clicked&&(_navigation.Screen is CampaignScreen.Contracts or CampaignScreen.Settings)&&BackButton.Contains(_cursor))
        {
            _navigation.Back();
            return;
        }
        bool contracts=_navigation.Screen==CampaignScreen.Contracts;
        if(contracts&&(Pressed(keys,Keys.PageUp)||clicked&&PreviousPage.Contains(_cursor))){_navigation.MovePage(-1);return;}
        if(contracts&&(Pressed(keys,Keys.PageDown)||clicked&&NextPage.Contains(_cursor))){_navigation.MovePage(1);return;}
        if(Pressed(keys,Keys.Up)){if(contracts)_navigation.MoveCard(0,-1);else _navigation.Move(-1);}
        if(Pressed(keys,Keys.Down)){if(contracts)_navigation.MoveCard(0,1);else _navigation.Move(1);}
        if(Pressed(keys,Keys.Left))
        {
            if(_navigation.Screen==CampaignScreen.Settings)AdjustSetting(-1);
            else if(contracts)_navigation.MoveCard(-1,0);
        }
        if(Pressed(keys,Keys.Right))
        {
            if(_navigation.Screen==CampaignScreen.Settings)AdjustSetting(1);
            else if(contracts)_navigation.MoveCard(1,0);
        }
        if(Pressed(keys,Keys.Tab))_navigation.Move(1);
        if(Pressed(keys,Keys.Enter)||Pressed(keys,Keys.Space))ActivateMenu();
        else if(clicked)
        {
            int i=MenuHit();
            if(i>=0){_navigation.Focus(i);ActivateMenu();}
        }
    }

    private void MenuHeader(string heading,string subtitle)
    {
        Fill(new Rectangle(0,0,W,116),Panel);Fill(new Rectangle(0,112,W,4),Yellow);
        Text("INDUSTRIAL DISPATCH",40,19,3,Yellow);
        Text(heading,40,58,4,Paper);
        Text(subtitle,42,99,1,Dim);
        Text("V0.7.0",1122,30,2,Dim);
    }

    private void MenuFooter(string hint)
    {
        Fill(new Rectangle(0,735,W,65),Panel);Fill(new Rectangle(0,733,W,2),Frame);
        Text(hint,40,745,2,Paper);
        if(!string.IsNullOrWhiteSpace(_frontNotice))Text(_frontNotice,40,770,1,Yellow);
    }

    private void MenuCard(Rectangle r,int index,string headline,string detail,bool enabled=true)
    {
        bool selected=_navigation.Selection==index;
        Fill(r,selected?new Color(40,58,65):Panel);
        Border(r,selected?Yellow:Frame,selected?3:1);
        if(selected)Fill(new Rectangle(r.X,r.Y,7,r.Height),Yellow);
        Text(headline,r.X+20,r.Y+14,3,enabled?Paper:Dim);
        Text(detail,r.X+20,r.Y+52,2,enabled?Dim:Color.Gray);
    }

    private (int Completed,int Stars) Totals()
    {
        int done=0,stars=0;
        for(int i=0;i<_catalog.Count;i++)if(_progress.Best.TryGetValue(_catalog[i].Id,out var best))
        {done++;stars+=best.Stars;}
        return(done,stars);
    }

    private void DrawHome()
    {
        MenuHeader("DISPATCH CENTER","BUILD ROUTES. MOVE FREIGHT. MEET THE DEADLINE.");
        var stats=Totals();
        Text("CAMPAIGN PROGRESS",60,152,2,Dim);
        Text($"{stats.Completed}/{_catalog.Count} CONTRACTS    {stats.Stars}/{_catalog.Count*3} STARS",60,185,3,Mint);
        MenuCard(HomeItem(0),0,stats.Completed==_catalog.Count?"REPLAY LAST SHIFT":"CONTINUE",$"NEXT: {_catalog[_progress.FirstUnfinished(_catalog)].Title}");
        MenuCard(HomeItem(1),1,"CONTRACTS","REPLAY UNLOCKED SHIFTS");
        MenuCard(HomeItem(2),2,"SETTINGS","WINDOW SIZE AND VISUAL OPTIONS");
        MenuCard(HomeItem(3),3,"QUIT","EXIT THE GAME");
        // Decorative dispatch yard uses the actual campaign sprites, not a mockup.
        Fill(new Rectangle(652,148,566,478),Panel);Border(new Rectangle(652,148,566,478),Frame);
        Text("ROUTE PREVIEW",674,172,3,Paper);
        for(int y=0;y<5;y++)for(int x=0;x<9;x++)
        {
            Rectangle r=new(674+x*57,224+y*57,54,54);
            bool line=y==2;bool end=x==0||x==8;
            var kind=line?(end?TileKind.Source:TileKind.Belt):y==0||y==4?TileKind.Wall:TileKind.Floor;
            _art.Tile(_batch,r,ContractTheme.City,kind);Border(r,Frame,1);
            if(line&&end){_art.Vehicle(_batch,r,x,Direction.East);Border(r,Yellow);}
            else if(line){Arrow(r,Direction.East,Mint);if(x%2==1)_art.Freight(_batch,new Rectangle(r.X+13,r.Y+13,28,28),x+1,0);}
        }
        Text($"{_catalog.Count} AUTHORED CONTRACTS",674,540,2,Yellow);
        Text("FACTORY / WAREHOUSE / CITY",674,575,2,Dim);
        Text("DETERMINISTIC LOGISTICS",674,600,2,Dim);
        MenuFooter("UP DOWN / ENTER OR CLICK");
    }

    private void DrawContracts()
    {
        MenuHeader("CONTRACT BOARD","CHOOSE AN UNLOCKED SHIFT. BEST STARS AND SCORES ARE SAVED.");
        Button(BackButton,"BACK",Paper);
        int page=_navigation.Selection/8;
        int start=page*8;
        for(int i=start;i<Math.Min(start+8,_catalog.Count);i++)
        {
            var c=_catalog[i];var r=ContractItem(i);bool unlocked=_progress.IsUnlocked(_catalog,i);
            bool has=_progress.Best.TryGetValue(c.Id,out var best);bool select=_navigation.Selection==i;
            Fill(r,select?new Color(40,58,65):Panel);Border(r,select?Yellow:Frame,select?3:1);
            if(select)Fill(new Rectangle(r.X,r.Y,7,r.Height),Yellow);
            Text($"{i+1:00}  {c.Title}",r.X+18,r.Y+16,2,unlocked?Paper:Dim);
            string state=!unlocked?"LOCKED":has?"COMPLETE":"READY";
            Text(state,r.X+18,r.Y+43,2,!unlocked?Dim:has?Mint:Yellow);
            Text($"STARS {(has?best.Stars:0)}/3",r.X+182,r.Y+43,2,Yellow);
            Text(has?$"BEST SCORE {best.Score}":"NO SAVED RESULT",r.X+18,r.Y+73,2,Dim);
            Text($"{c.DeliveryGoal} CARGO / {c.TickLimit} TICKS",r.X+18,r.Y+101,1,Dim);
        }
        Text($"PAGE {page+1} OF {(_catalog.Count+7)/8}",48,717,1,Dim);
        Button(PreviousPage,"PREV PAGE",Paper,page>0);
        Button(NextPage,"NEXT PAGE",Paper,page+1<(_catalog.Count+7)/8);
        MenuFooter("ARROWS SELECT / PGUP PGDN / ENTER START / ESC BACK");
    }

    private void DrawSettings()
    {
        MenuHeader("SETTINGS","WINDOW PRESETS AND PRESENTATION PREFERENCES");
        Button(BackButton,"CANCEL",Paper);
        var size=_draft.WindowSize;
        MenuCard(SettingItem(0),0,"WINDOW SIZE",$"{size.Width} X {size.Height}  |  RESIZABLE WITH LETTERBOX");
        MenuCard(SettingItem(1),1,"ROUTE GUIDE",$"{(_draft.RouteGuide?"ON":"OFF")}  |  SHOW GAPS AND CONNECTED LOADING BAYS");
        MenuCard(SettingItem(2),2,"REDUCED MOTION",$"{(_draft.ReducedMotion?"ON":"OFF")}  |  DISABLE INTERPOLATION / PULSES / PARTICLES");
        MenuCard(SettingItem(3),3,"SOUND EFFECTS",$"{(_draft.SoundEffects?"ON":"OFF")}  |  {(_audioUnavailable?"AUDIO DEVICE UNAVAILABLE":"BUILD / DELIVERY / COMPLETION CUES")}");
        MenuCard(SettingItem(4),4,"APPLY AND BACK","SAVE PRESENTATION PREFERENCES LOCALLY");
        Text("DISPLAY PRESETS MAY FALL BACK ON SMALLER SCREENS.",160,672,2,Dim);
        MenuFooter("UP DOWN SELECT / LEFT RIGHT OR ENTER CHANGE / ESC CANCEL");
    }

    private void DrawPause()
    {
        Fill(new Rectangle(0,0,W,H),new Color(0,0,0,215));
        var modal=new Rectangle(345,220,590,395);Fill(modal,Panel);Border(modal,Yellow,3);
        Text("SHIFT MENU",382,248,4,Yellow);
        Text("SIMULATION PAUSED",382,292,2,Dim);
        Text("LEAVING DISCARDS UNSAVED SHIFT WORK.",382,316,1,Dim);
        string[] labels={"RESUME SHIFT","RETURN TO DISPATCH CENTER","QUIT GAME"};
        for(int i=0;i<labels.Length;i++)
        {
            var r=PauseItem(i);bool selected=_navigation.Selection==i;
            Fill(r,selected?new Color(40,58,65):Ink);Border(r,selected?Yellow:Frame,selected?3:1);
            Text(labels[i],r.X+15,r.Center.Y-7,2,selected?Paper:Dim);
        }
        Text("ESC RESUME / SPACE RUN WHEN READY",382,581,1,Dim);
    }

    private bool AdvanceMenuSmoke()
    {
        if(!_menuSmoke||_frontSmokeStage>=4)return false;
        if(_frames<2||_frames-_frontSmokeFrame<2)return true;
        _frontSmokeFrame=_frames;
        switch(_frontSmokeStage++)
        {
            case 0:_navigation.Focus(2);ActivateMenu();break;
            case 1:
                _navigation.Focus(0);AdjustSetting(-1);
                _navigation.Focus(2);AdjustSetting(1);
                _navigation.Focus(3);AdjustSetting(1);
                _navigation.Focus(4);ActivateMenu();
                if(_preferences.Preset!=0||!_preferences.ReducedMotion||_preferences.SoundEffects)throw new InvalidOperationException("Menu smoke could not apply settings.");
                break;
            case 2:_navigation.Focus(1);ActivateMenu();_navigation.Focus(1);break;
            case 3:
                ActivateMenu();if(_navigation.Screen!=CampaignScreen.Contracts)throw new InvalidOperationException("Locked contract opened.");
                _navigation.Focus(0);ActivateMenu();
                if(_navigation.Screen!=CampaignScreen.Playing||_index!=0)throw new InvalidOperationException("Menu smoke could not start repair.");
                Console.WriteLine("MENU-SMOKE OK: settings applied, locked contract blocked, first contract launched.");
                break;
        }
        return true;
    }

    private void CaptureCanvas(string path)
    { using var image=File.Create(path);_canvas.SaveAsPng(image,W,H); }
}
