// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

internal static class FixtureInput
{
    internal static Point Position = new(-1,-1);
    internal static MouseButtons Buttons { get; set; }
    internal static Keys Modifiers => Keys.None;
    internal static long? VideoTime { get; set; }
    internal static long Now=>VideoTime??Environment.TickCount64;

    // Only the benchmark process exits if a game starts during a long replay.
    static System.Threading.Timer monitor;
    internal static void GuardBenchmark()
    {
        void Check(object state)
        {
            foreach(var name in new[]{"Hunger-Win64-Shipping","Hunger"})
            {
                var games=Process.GetProcessesByName(name);
                foreach(var game in games)game.Dispose();
                if(games.Length==0)continue;
                Console.Error.WriteLine("Benchmark deferred while HUNGER is running. Discard incomplete samples.");
                Environment.Exit(75);
            }
        }
        Check(null);
        monitor=new System.Threading.Timer(Check,null,1000,1000);
    }
}
