using System;
using System.Linq;
using IndustrialDispatch;

int screenshotFlag = Array.IndexOf(args, "--screenshot");
string? screenshot = screenshotFlag >= 0 && screenshotFlag + 1 < args.Length ? args[screenshotFlag + 1] : null;
using var game = new Game1(args.Contains("--smoke", StringComparer.Ordinal), screenshot);
game.Run();
