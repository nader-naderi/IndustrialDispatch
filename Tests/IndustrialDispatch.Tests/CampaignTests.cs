using IndustrialDispatch.Simulation;
using Xunit;

namespace IndustrialDispatch.Tests;
public sealed class CampaignTests
{
    private static CampaignCatalog Load() => CampaignCatalog.Load(Path.Combine(AppContext.BaseDirectory, "Levels"));
    private static ContractSession Solve(Contract level, bool hints = false)
    {
        var session = new ContractSession(level);
        foreach (var route in level.Hints)
        {
            if (hints) Assert.NotNull(session.RequestHint());
            Assert.True(session.TryEdit(route.X, route.Y, route.Direction));
        }
        session.ToggleRun();
        for (int i=0;i<level.TickLimit;i++) session.Advance();
        return session;
    }

    [Fact] public void AllNineAuthoredContractsAreSolvableWithinBudgetAndDeadline()
    {
        var catalog = Load();
        Assert.Equal(9, catalog.Count);
        foreach (var level in catalog.Levels)
        {
            var play = Solve(level);
            Assert.Equal(ContractPhase.Won, play.Phase);
            Assert.NotNull(play.Result);
            Assert.True(play.Result.Value.Delivered >= level.DeliveryGoal);
            Assert.True(play.Result.Value.Ticks <= level.TickLimit);
            Assert.Equal(3, play.Result.Value.Stars);
            Assert.True(play.Result.Value.Ticks <= level.GoldTickTarget);
            Assert.True(play.Result.Value.BeltsUsed <= level.BeltBudget);
            Assert.True(play.World.Metrics.Conserved);
            Assert.True(play.DepotGoalsMet);
            Assert.True(play.SourceGoalsMet);
        }
    }

    [Fact] public void UnsolvedFirstContractLosesAndFreezes()
    {
        var play = new ContractSession(Load()[0]);
        Assert.Equal(ContractPhase.Planning, play.Phase);
        play.Advance(); Assert.Equal(0, play.World.Metrics.Tick);
        play.ToggleRun();
        for (int i=0;i<1000;i++) play.Advance();
        Assert.Equal(ContractPhase.Lost, play.Phase);
        Assert.Equal(play.Contract.TickLimit, play.World.Metrics.Tick);
        Assert.False(play.ToggleRun());
        Assert.False(play.SingleStep());
        Assert.Null(play.Result);
    }

    [Fact] public void BudgetChargesNewCellsOnlyAndRefundsRemoval()
    {
        var play = new ContractSession(Load()[0]);
        Assert.Equal(3, play.BeltsRemaining);
        Assert.True(play.TryEdit(4,1,Direction.East));
        Assert.True(play.TryEdit(4,1,Direction.South));
        Assert.Equal(2, play.BeltsRemaining);
        Assert.True(play.TryEdit(5,1,Direction.East));
        Assert.True(play.TryEdit(5,3,Direction.East));
        Assert.Equal(EditResult.BudgetExceeded, play.Edit(2,2,Direction.East));
        Assert.Equal(EditResult.Locked, play.Edit(1,1,null));
        Assert.True(play.TryEdit(4,1,null));
        Assert.Equal(1, play.BeltsRemaining);
    }

    [Fact] public void RunningLocksEditingPauseAndStepAreDeterministic()
    {
        var play = new ContractSession(Load()[0]);
        play.ToggleRun();
        Assert.Equal(EditResult.NotPlanning, play.Edit(4,1,Direction.East));
        play.Advance();
        play.ToggleRun();
        Assert.True(play.TryEdit(4,1,Direction.East));
        Assert.True(play.SingleStep());
        Assert.Equal(2, play.World.Metrics.Tick);
        Assert.Equal(ContractPhase.Paused, play.Phase);
    }

    [Fact] public void HintsDoNotModifyTheMapAndOnlyChargeOncePerHint()
    {
        var play = new ContractSession(Load()[0]);
        var hint = play.RequestHint();
        Assert.NotNull(hint);
        Assert.Equal(hint, play.RequestHint());
        Assert.Equal(1, play.HintsUsed);
        Assert.Equal(TileKind.Floor, play.World.TileAt(hint.Value.X,hint.Value.Y).Kind);
        Assert.True(play.TryEdit(hint.Value.X,hint.Value.Y,hint.Value.Direction));
        Assert.Null(play.ActiveHint);
        Assert.NotEqual(hint, play.RequestHint());
        Assert.Equal(2, play.HintsUsed);
    }

    [Fact] public void IndependentSolveScoresHigherThanHintedSolve()
    {
        var level = Load()[0]; var normal = Solve(level); var hinted = Solve(level, hints:true);
        Assert.True(normal.Result!.Value.Score > hinted.Result!.Value.Score);
        Assert.True(normal.Result.Value.Stars > hinted.Result.Value.Stars);
        Assert.Equal(normal.World.StateHash(), hinted.World.StateHash());
    }

    [Fact] public void IdenticalContractsAndCommandsReproduceRewards()
    {
        var level = Load()[3];
        var a = Solve(level); var b = Solve(level);
        Assert.Equal(a.Result, b.Result);
        Assert.Equal(a.World.StateHash(), b.World.StateHash());
    }

    [Fact] public void CampaignUnlocksSequentiallyAndNeverLowersBestResult()
    {
        var levels = Load(); var progress = new CampaignProgress();
        Assert.True(progress.IsUnlocked(levels,0)); Assert.False(progress.IsUnlocked(levels,1));
        var result = Solve(levels[0]).Result!.Value;
        progress.Record(levels[0].Id, result);
        Assert.True(progress.IsUnlocked(levels,1));
        Assert.Equal(1,progress.FirstUnfinished(levels));
        progress.Record(levels[0].Id,result with { Score = 0, Stars=1 });
        Assert.Equal(result.Score, progress.Best[levels[0].Id].Score);
    }

    [Fact] public void SaveRoundTripAndCorruptionRecovery()
    {
        string folder = Path.Combine(Path.GetTempPath(), "dispatch-tests-" + Guid.NewGuid().ToString("N"));
        try
        {
            var catalog = Load(); var store = new ProgressStore(Path.Combine(folder,"progress.json"));
            var progress = new CampaignProgress();
            progress.Record(catalog[0].Id, Solve(catalog[0]).Result!.Value);
            store.Save(progress);
            var (loaded, warning) = store.Load();
            Assert.Null(warning); Assert.Equal(progress.Best[catalog[0].Id],loaded.Best[catalog[0].Id]);
            progress.Record(catalog[1].Id, Solve(catalog[1]).Result!.Value);
            store.Save(progress);
            File.WriteAllText(store.Path,"{ corrupt");
            var recovered = store.Load();
            Assert.Equal("RECOVERED PREVIOUS SAVE",recovered.Warning);
            Assert.True(recovered.Progress.IsUnlocked(catalog,1));
            Assert.False(recovered.Progress.IsUnlocked(catalog,2));
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder,true); }
    }

    [Fact] public void MissingSaveIsNormalAndInvalidSaveDoesNotOverwritePrimary()
    {
        string folder = Path.Combine(Path.GetTempPath(),"dispatch-tests-"+ Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var store = new ProgressStore(Path.Combine(folder,"progress.json"));
            Assert.Null(store.Load().Warning);
            File.WriteAllText(store.Path,"bad");
            Assert.NotNull(store.Load().Warning);
            Assert.Equal("bad", File.ReadAllText(store.Path));
        }
        finally { Directory.Delete(folder,true); }
    }
}
