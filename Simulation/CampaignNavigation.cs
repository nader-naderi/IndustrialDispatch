namespace IndustrialDispatch.Simulation;

public enum CampaignScreen { Home, Contracts, Settings, Playing, Pause }
public enum MenuAction { None, StartContract, SettingsEdit, ApplySettings, Quit, Locked }
public readonly record struct MenuDecision(MenuAction Action, int Index = -1);

/// <summary>Platform-neutral menu flow. Locked contracts cannot be started through any input path.</summary>
public sealed class CampaignNavigation
{
    private readonly CampaignCatalog _catalog;
    private readonly CampaignProgress _progress;
    public CampaignScreen Screen { get; private set; } = CampaignScreen.Home;
    public int Selection { get; private set; }
    public int Count => Screen switch
    {
        CampaignScreen.Home => 4, CampaignScreen.Settings => 5,
        CampaignScreen.Contracts => _catalog.Count, CampaignScreen.Pause => 3, _ => 0
    };
    public CampaignNavigation(CampaignCatalog catalog, CampaignProgress progress)
    { _catalog=catalog; _progress=progress; }

    public void Focus(int index) { if (index >= 0 && index < Count) Selection=index; }
    public void Move(int delta)
    {
        if (Count > 0) Selection=((Selection+delta)%Count+Count)%Count;
    }
    public void MoveCard(int horizontal,int vertical)
    {
        if(Screen!=CampaignScreen.Contracts)return;
        int start=Selection/8*8,local=Selection%8;
        int row=Math.Clamp(local/2+Math.Sign(vertical),0,3);
        int column=Math.Clamp(local%2+Math.Sign(horizontal),0,1);
        int next=start+row*2+column;
        if(next<Math.Min(start+8,Count))Selection=next;
    }
    public void MovePage(int delta)
    {
        if(Screen!=CampaignScreen.Contracts)return;
        int pages=(Count+7)/8;
        int page=Math.Clamp(Selection/8+delta,0,pages-1);
        Selection=Math.Min(page*8+Selection%8,Count-1);
    }
    private void Open(CampaignScreen screen,int selection=0) { Screen=screen; Selection=selection; }
    public void BeginPlaying() => Open(CampaignScreen.Playing);
    public void OpenPause() { if (Screen==CampaignScreen.Playing) Open(CampaignScreen.Pause); }
    public void Home() => Open(CampaignScreen.Home);
    public void Back()
    {
        if (Screen==CampaignScreen.Pause) BeginPlaying();
        else if (Screen is CampaignScreen.Contracts or CampaignScreen.Settings) Home();
    }

    public MenuDecision Activate()
    {
        switch(Screen)
        {
            case CampaignScreen.Home:
                if(Selection==0) { int i=_progress.FirstUnfinished(_catalog); BeginPlaying(); return new(MenuAction.StartContract,i); }
                if(Selection==1) Open(CampaignScreen.Contracts,_progress.FirstUnfinished(_catalog));
                else if(Selection==2) Open(CampaignScreen.Settings);
                else return new(MenuAction.Quit);
                break;
            case CampaignScreen.Contracts:
                if(!_progress.IsUnlocked(_catalog,Selection)) return new(MenuAction.Locked,Selection);
                int index=Selection; BeginPlaying(); return new(MenuAction.StartContract,index);
            case CampaignScreen.Settings:
                return Selection==4?new(MenuAction.ApplySettings):new(MenuAction.SettingsEdit,Selection);
            case CampaignScreen.Pause:
                if(Selection==0) BeginPlaying();
                else if(Selection==1) Home();
                else return new(MenuAction.Quit);
                break;
        }
        return new(MenuAction.None);
    }
}

/// <summary>Compass brush rotation is presentation input, not a simulation rule.</summary>
public static class CompassBrush
{
    public static Direction Scroll(Direction current, int wheelDelta)
    {
        if(wheelDelta==0) return current;
        int steps=wheelDelta/120;
        if(steps==0) steps=Math.Sign(wheelDelta);
        return (Direction)(((int)current+steps%4+4)%4);
    }
}


public enum ShiftDiscardAction { None, Retry, Cycle, ReturnToCenter, Quit }
public static class ShiftDiscardGuard
{
    public static bool NeedsConfirmation(ContractPhase phase,long ticks,int editRevision,int hintsUsed)
        =>phase is not (ContractPhase.Won or ContractPhase.Lost)&&(ticks>0||editRevision>0||hintsUsed>0);
}
