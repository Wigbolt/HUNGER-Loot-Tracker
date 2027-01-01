// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System.Drawing;

partial class Loot
{
    // Native 5120x2160 has different letter spacing after normalization.
    // Reuse the map masks at their measured offsets. Only the heading needs a variant.
    static readonly byte[] entering2160 = System.Convert.FromBase64String(
        "ijOCIznnmMQIigKAQQQhlMAIGgAIEYxgGqIQAClEUgJRAAAAAAAAAAAA");

    static bool WideEntry(Bitmap tile, Rectangle area) =>
        tile?.Tag is Size { Width: 5120, Height: 2160 } && tile.Size == area.Size;

    static string EntryLoadingMap(Bitmap tile) => LoadingMap(tile) ??
        (WideEntry(tile, LoadingArea) && !LoadingChateau(tile) &&
         StartTitle(tile, entering2160, 17, 10, 66, 5, 3, 90) &&
         StartTitle(tile, loadingFarmTitle, 20, 43, 108, 8, 4, 125) ? Farm : null);

    static string EntrySpawnMap(Bitmap tile) => SpawnMap(tile) ??
        (WideEntry(tile, SpawnArea) && !ArrivingChateau(tile) &&
         StartTitle(tile, spawnFarmTitle, 18, 14, 140, 9, 5, 190) ? Farm : null);
}
