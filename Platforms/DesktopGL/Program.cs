using System;
using System.Linq;
using IndustrialDispatch;
using Microsoft.Xna.Framework;

int screenshotFlag = Array.IndexOf(args, "--screenshot");
string? screenshot = screenshotFlag >= 0 && screenshotFlag + 1 < args.Length ? args[screenshotFlag + 1] : null;
bool labSmoke = args.Contains("--smoke", StringComparer.Ordinal);
bool lab = labSmoke || args.Contains("--lab", StringComparer.Ordinal);
int levelFlag = Array.IndexOf(args, "--campaign-smoke-level");
int smokeLevel = levelFlag >= 0 && levelFlag + 1 < args.Length && int.TryParse(args[levelFlag+1], out int level) ? level : 1;
bool menuSmoke=args.Contains("--menu-smoke",StringComparer.Ordinal);
bool campaignSmoke = menuSmoke || args.Contains("--campaign-smoke", StringComparer.Ordinal) || levelFlag >= 0;
using Game game = lab ? new Game1(labSmoke, screenshot) :
    new CampaignGame(campaignSmoke, screenshot, smokeLevel, menuSmoke);
try { game.Run(); }
catch (Exception error)
{
    // Do not swallow failures in CI. Interactive players can inspect a readable local log.
    try
    {
        string path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "IndustrialDispatch", "crash.log");
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        System.IO.File.WriteAllText(path, $"{DateTimeOffset.UtcNow:O}\n{error}");
    }
    catch (Exception io) when (io is System.IO.IOException or UnauthorizedAccessException) { }
    Console.Error.WriteLine(error);
    Environment.ExitCode = 1;
}
