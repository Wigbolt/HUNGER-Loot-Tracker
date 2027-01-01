// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
internal static class ResolutionChecks
{
    // Keep the historical workload and order for timing comparisons.
    internal static readonly (int Width, int Height)[] Benchmark = {
        (640,480),(1280,720),(1366,768),(1600,900),(1920,1080),(2560,1440),(3840,2160),
        (1280,1024),(1440,1080),(1600,1200),(1920,1440),(1680,1050),(1728,1080),(1920,1200),(2304,1440),(2560,1600),
        (2560,1080),(3440,1440),(3840,1600),(3840,1080),(5120,1440)
    };

    internal static readonly (int Width, int Height)[] All = [
        ..Benchmark, (800,600),(960,540),(1024,768),(1152,864),(1280,800),(1280,960),
        (1360,768),(1440,900),(1536,864),(2048,1152),(2160,1440),(2880,1800),
        (3200,1800),(5120,2160),(5120,2880),(7680,2160),(7680,4320)
    ];
}
