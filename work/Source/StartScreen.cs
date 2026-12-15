// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;

partial class Loot
{
    // Local capture rectangles in the normalized 2560 x 1440 frame.
    static readonly Rectangle QueueArea=new Rectangle(936,1008,296,48);
    static readonly Rectangle LoadingArea=new Rectangle(64,1264,464,88);
    static readonly Rectangle SpawnArea=new Rectangle(916,412,728,68);
    // Same bounds as DeathArea. Reuse its captured tile.
    static readonly Rectangle ReturnArea=new Rectangle(944,512,672,200);

    // Monochrome title samples in row-major order, least significant bit first.
    static readonly byte[] returningTitle=Convert.FromBase64String(
        "AAAAAAAAQAAAAAABAEAAACAJAAAAEAgAAAAAgYAAAOCoVETlSBGoSA0BikhFVIQEkbLEACCpVFQVSCGpSw3UAAAAAAgAAAAAAAAAAACQAAAAAAAAAAAAAAYAAAAAAAA=");
    static readonly byte[] plottingTitle=Convert.FromBase64String(
        "TpjvWWIAZ44B5gGUSAQRJSBKkSRCAhiRCCIMgYwRyYAEECoRRJACCUESCSkFAAAAAAAAAAAAAAA=");
    static readonly byte[] enteringTitle=Convert.FromBase64String(
        "GFOBgznHGIwICgCCQABFBEUoGhgEYQwhGKIoICCEUARRAAAAAAAAAAAA");
    static readonly byte[] loadingFarmTitle=Convert.FromBase64String(
        "AAAAAAAAgAAAAAAAACaBARsYQGATABMI0IAxAhiwgQAEMAAwgAAJGOMAAQsIoAADAAsUEAAxHCTwgAAKMADwQAEHMINBAgsIgAEDAAMw0EAmECAwgQgRMAAwIAIZJOZghzN8uIMHgAd3OONw");
    static readonly byte[] spawnFarmTitle=Convert.FromBase64String(
        "CAAAAAAAAAAAAQAAAAAAAAAAAQjAB3AAMMA2AMANMIAPYCACgAFIAAYAA2AAAIgAA5ABDGMAHIAMIAAwAAYAgARwABHAOBxAAUgAAoAGYAAAeIAFkAGcAwE8gAcgAHgABgCABHgAD0A1MkACSABCgARgAAAIgAyQAXQjAWeADGAGzAAGAIAAzAAxYDIMAACcASMAAAAAABwAADgDAAM=");

    static bool StartTitle(Bitmap tile,byte[] letters,int x,int y,int cols,int rows,int step,int threshold)
    {
        int overlap=0,total=0;
        for(int i=0;i<cols*rows;i++) {
            bool expected=(letters[i>>3] & (1<<(i%8)))!=0;
            bool actual=tile.GetPixel(x+i%cols*step,y+i/cols*step).G>=threshold;
            if(expected) total++;
            if(actual) total++;
            if(expected && actual) overlap++;
        }
        return 2*overlap>=.73*total;
    }

    static bool IsReturning(Bitmap tile)
    {
        return tile!=null && tile.Size==ReturnArea.Size &&
            StartTitle(tile,returningTitle,210,125,84,9,3,118);
    }

    static bool IsQueue(Bitmap tile)
    {
        return tile!=null && tile.Size==QueueArea.Size &&
            StartTitle(tile,plottingTitle,16,17,89,5,3,118);
    }

    static bool IsLoadingFarm(Bitmap tile)
    {
        return tile!=null && tile.Size==LoadingArea.Size &&
            StartTitle(tile,enteringTitle,17,10,66,5,3,90) &&
            StartTitle(tile,loadingFarmTitle,17,44,108,8,4,125);
    }

    static bool IsSpawnFarm(Bitmap tile)
    {
        return tile!=null && tile.Size==SpawnArea.Size &&
            StartTitle(tile,spawnFarmTitle,16,13,140,9,5,190);
    }
}
