using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using IndustrialDispatch.Simulation;

namespace IndustrialDispatch;

public sealed partial class CampaignGame
{
    private ShiftDiscardAction _pendingDiscard;
    private bool _discardSelected;
    private static readonly Rectangle KeepShiftButton=new(380,435,240,54), DiscardShiftButton=new(660,435,240,54);

    private void RequestDiscard(ShiftDiscardAction action)
    {
        if(action==ShiftDiscardAction.Cycle)
        {
            bool other=false;
            for(int i=0;i<_catalog.Count;i++)other|=i!=_index&&_progress.IsUnlocked(_catalog,i);
            if(!other){SetMessage("NO OTHER CONTRACT UNLOCKED",Yellow);return;}
        }
        if(!ShiftDiscardGuard.NeedsConfirmation(_session.Phase,_session.World.Metrics.Tick,_session.EditRevision,_session.HintsUsed))
        {ExecuteDiscard(action);return;}
        if(_session.Phase==ContractPhase.Running)Toggle();
        _pendingDiscard=action;_discardSelected=false;_ignorePointerUntilRelease=true;
    }
    private void ExecuteDiscard(ShiftDiscardAction action)
    {
        _pendingDiscard=ShiftDiscardAction.None;_ignorePointerUntilRelease=true;
        switch(action)
        {
            case ShiftDiscardAction.Retry: Begin(_index);break;
            case ShiftDiscardAction.Cycle: Cycle();break;
            case ShiftDiscardAction.ReturnToCenter: _navigation.Home();break;
            case ShiftDiscardAction.Quit: Exit();break;
        }
    }
    private void UpdateDiscard(KeyboardState keys,bool clicked)
    {
        if(Pressed(keys,Keys.Left)||Pressed(keys,Keys.Right)||Pressed(keys,Keys.Tab))
            _discardSelected=!_discardSelected;
        bool cancel=Pressed(keys,Keys.Escape)||clicked&&KeepShiftButton.Contains(_cursor);
        bool confirm=clicked&&DiscardShiftButton.Contains(_cursor);
        if(Pressed(keys,Keys.Enter)||Pressed(keys,Keys.Space))
        {if(_discardSelected)confirm=true;else cancel=true;}
        if(cancel)
        {
            _pendingDiscard=ShiftDiscardAction.None;_ignorePointerUntilRelease=true;
            SetMessage("SHIFT KEPT - RESUME WHEN READY",Mint);return;
        }
        if(confirm)ExecuteDiscard(_pendingDiscard);
    }
    private void DrawDiscard()
    {
        Fill(new Rectangle(0,0,W,H),new Color(0,0,0,220));
        var modal=new Rectangle(345,250,590,295);Fill(modal,Panel);Border(modal,Yellow,3);
        Text("DISCARD CURRENT SHIFT?",375,280,3,Yellow);
        Text(_pendingDiscard switch
        { ShiftDiscardAction.Retry=>"RETRY THIS CONTRACT", ShiftDiscardAction.Cycle=>"SWITCH TO NEXT UNLOCKED CONTRACT",
          ShiftDiscardAction.ReturnToCenter=>"RETURN TO DISPATCH CENTER", _=>"QUIT THE GAME"},375,326,2,Paper);
        Text("CURRENT ROUTE AND TICKS WILL BE LOST.",375,368,2,Dim);
        Text("SAVED BEST RESULTS WILL BE KEPT.",375,390,2,Dim);
        Button(KeepShiftButton,"KEEP SHIFT",_discardSelected?Paper:Mint);
        Button(DiscardShiftButton,"DISCARD",_discardSelected?Yellow:Paper);
        Border(_discardSelected?DiscardShiftButton:KeepShiftButton,Yellow,3);
        Text("LEFT RIGHT / ENTER / ESC CANCEL",375,514,1,Dim);
    }
}
