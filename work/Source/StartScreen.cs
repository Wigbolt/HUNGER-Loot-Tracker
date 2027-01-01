// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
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
        // Below 720p downsampling softens white lettering. Compare relative luminance
        // against the same binary mask, only on entry tiles with enough contrast.
        bool small=tile.Tag is Size display && DisplayScale(display)<.5f && cols>=66;
        double dot=0,sum=0,square=0,count=0,n=cols*rows;
        int overlap=0,total=0;
        for(int i=0;i<cols*rows;i++) {
            bool expected=(letters[i>>3] & (1<<(i%8)))!=0;
            int green=tile.GetPixel(x+i%cols*step,y+i/cols*step).G;
            if(small){
                sum+=green;
                square+=green*green;
                if(expected){dot+=green;count++;}
            }
            bool actual=green>=threshold;
            if(expected) total++;
            if(actual) total++;
            if(expected && actual) overlap++;
        }
        if(2*overlap>=.73*total)return true;
        if(!small || count<=0 || count>=n || dot/count-(sum-dot)/(n-count)<25)return false;
        double deviation=Math.Sqrt(Math.Max(1,(square-sum*sum/n)*(count-count*count/n)));
        return dot-sum*count/n >= (cols<=89?.45:.60)*deviation;
    }

    // At 16:10 an element can be positioned proportionally between the old anchors.
    // Scan the full vertical gap in one capture, keeping the original text threshold.
    const int ExtraRows=160;
    static bool TallHud(Size size)=>size.Width*10==size.Height*16 && RaidDisplay(size);
    static Rectangle EntryArea(Size size,Rectangle r)
    {
        if(TallHud(size) && (r==QueueArea || r==SpawnArea || r==LaunchArea))
            r.Height+=ExtraRows;
        return r;
    }

    static unsafe bool BandTitle(Bitmap tile,byte[] letters,int x,int y,int cols,int rows,int step,int threshold)
    {
        if(x<0 || y<0 || cols<1 || rows<1 || step<1 || x+(cols-1)*step>=tile.Width ||
           y+ExtraRows+(rows-1)*step>=tile.Height)return false;
        var bits=tile.LockBits(new Rectangle(Point.Empty,tile.Size),System.Drawing.Imaging.ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try {
            for(int offset=0;offset<=ExtraRows;offset++){
                int overlap=0,total=0;
                for(int row=0,i=0;row<rows;row++){
                    byte* p=(byte*)bits.Scan0+(y+offset+row*step)*bits.Stride+4*x+1;
                    for(int col=0;col<cols;col++,i++,p+=4*step){
                        bool expected=(letters[i>>3] & (1<<(i%8)))!=0;
                        bool actual=*p>=threshold;
                        if(expected)total++;
                        if(actual)total++;
                        if(expected && actual)overlap++;
                    }
                }
                if(total>0 && 2*overlap>=.73*total)return true;
            }
            return false;
        } finally { tile.UnlockBits(bits); }
    }

    static bool ReturnTitle(Bitmap tile,int x,int y)=>
        StartTitle(tile,returningTitle,x,y,84,9,3,118) || StartTitle(tile,tallReturn,x,y,84,9,3,118) ||
        (Native1050(tile) && StartTitle(tile,return1050,x,y,84,9,3,118));
    static bool IsReturning(Bitmap tile)=>tile!=null && tile.Size==ReturnArea.Size && ReturnTitle(tile,210,125);

    static readonly byte[] smallPlottingTitle=Convert.FromBase64String(
        "SgDCSVIQZQoQJQGUSASRASBKlSRAAAiRCCIkgYQYiYACECoQRJJCCVFCKa0FAAAAAAAAAAAAAAA=");
    static bool IsQueue(Bitmap tile)
    {
        if(tile!=null && tile.Width==QueueArea.Width && tile.Height==QueueArea.Height+ExtraRows)
            return (Native1050(tile) && StartTitle(tile,queue1050,16,96,89,5,3,118)) ||
                   StartTitle(tile,tallQueue,16,96,89,5,3,118) ||
                   BandTitle(tile,plottingTitle,16,17,89,5,3,118) ||
                   BandTitle(tile,tallQueue,16,17,89,5,3,118) ||
                   BandTitle(tile,smallPlottingTitle,16,17,89,5,3,98);
        return tile!=null && tile.Size==QueueArea.Size &&
            (StartTitle(tile,plottingTitle,16,17,89,5,3,118) ||
             StartTitle(tile,smallPlottingTitle,16,17,89,5,3,98));
    }

    static readonly byte[] spawnForestTitle=Convert.FromBase64String(
        "AAAAAAAAAAAAAAAAAAAAAAAQbIDBADbgA7ABALgANsAHMAMkxgDDADJABhABABABMYAEIAIkwgDjADJABJAAAFCAYYAMIAEMwwDnAB5ABvAAAHCAYYAE4AEYwwDVADLAA5AAABCAYYAHIAAwRgDdACJABhAAABgAIYAEIAAgbIDLADJADDADABgAM4AMcAY2GADAAADgDAAAADgADMAZAAAI");
    // Reuse the same two capture regions across maps. Masks sampled from the 1440p recording.
    static readonly byte[] loadingBridgeTitle=Convert.FromBase64String(
        "AADgAAbMAwAAAAAAAIADA2YwA0MwwQLggQ0MTMCAEIRBEAgwANBAAgMRUCAAYRAAChwANFDAQAQQCGAYBIACDAAFHDAQgQRCEAYDIAACQAINDEQggxGMgAmIkACQQAIDE9yBAz7AAR8cAB644+EEAAAAPAAAAAAAAAAAAA==");
    static readonly byte[] spawnBridgeTitle=Convert.FromBase64String(
        "AAAAAwAGAAAIAAAAABAcAACAADyADGAGsAEQAIAN+AAcYAfwAGbACGAEEAECAIAMsAEMYAwQAAJAGGAEkAAGAIAMMAEMYAgYAANAGGAE8AAcAIAHsAEMYAiYAANAGCAEkAAQAIAM8AAMYAwYASbACGAGEAAyAIAIoAEMYAwQATSADOAPMAMSAIANMAMeYAfwAAAAPgAAAAAMAAAAeAMeAAAA");
    // Native 2304 x 1440 text spacing differs from a scaled 16:9 loading screen.
    static readonly byte[] tallFarmLoad=Convert.FromBase64String(
        "AAAAAAAAwAAAAAAAAGCBAQkMYCAJwA0GZGAMAhiQgQAGEAAIYEAGxuAAAQEIgAABgAQEJOAKHDRwgAAJEABokMADqgBBAgkIkAABgAAJJKAJEGKQwQwYEAAIiMEGkEFwhjN8mIEDwIEZzjg8");
    static string LoadingMap(Bitmap tile)
    {
        if(tile==null || tile.Size!=LoadingArea.Size || !EnteringTitle(tile) || LoadingChateau(tile))return null;
        if(StartTitle(tile,loadingFarmTitle,17,44,108,8,4,125) ||
            StartTitle(tile,tallFarmLoad,17,44,108,8,4,125) ||
            (Native1050(tile) && StartTitle(tile,load1050,17,44,108,8,4,125)))return Farm;
        if(StartTitle(tile,tallForestLoad,17,44,110,8,4,125))return Forest;
        return StartTitle(tile,loadingBridgeTitle,17,44,110,9,4,125) ||
            StartTitle(tile,tallBridgeLoad,17,44,110,9,4,125)?Bridge:null;
    }

    // A fade can put every stroke below 190. Only after all bright masks miss,
    // require contrast and normalized mask correlation in both halves of a name.
    static unsafe string FadedSpawn(Bitmap tile)
    {
        var bits=tile.LockBits(new Rectangle(Point.Empty,tile.Size),System.Drawing.Imaging.ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        try {
            bool Match(byte[] mask,int x,int cols,int y,int start,int step=1){
                int sum=0,square=0,dot=0,count=0,n=0;
                for(int row=0;row<9;row++){
                    byte* p=(byte*)bits.Scan0+(y+row*5)*bits.Stride+4*x+1;
                    for(int col=start;col<start+cols/2;col+=step){
                        int i=row*cols+col,g=p[20*col];
                        sum+=g;square+=g*g;n++;
                        if((mask[i>>3]&(1<<(i%8)))!=0){dot+=g;count++;}
                    }
                }
                if(count==0 || count==n)return false;
                double ink=(double)dot/count,contrast=ink-(double)(sum-dot)/(n-count);
                if(step!=1)return contrast>=20; // sparse rejection for the tall search band
                if(ink<80 || ink>=190 || contrast<40)return false;
                double covariance=dot-(double)sum*count/n;
                return covariance>=.60*Math.Sqrt((square-(double)sum*sum/n)*(count-(double)count*count/n));
            }
            bool Title(byte[] mask,int x,int cols,int offset){
                for(int y=13;y<=13+offset;y++)
                    if(Match(mask,x,cols,y,0,4) && Match(mask,x,cols,y,0) && Match(mask,x,cols,y,cols/2))
                        return true;
                return false;
            }
            int band=tile.Height-SpawnArea.Height;
            // Fading titles can overlap. Require one map across the whole band,
            // counting alternate masks of the same name only once.
            bool native=Native1050(tile);
            bool farm=(native && Title(spawn1050,16,140,0)) || Title(spawnFarmTitle,16,140,band);
            bool bridge=Title(spawnBridgeTitle,4,144,band);
            bool forest=Title(spawnForestTitle,4,144,band);
            if((farm?1:0)+(bridge?1:0)+(forest?1:0)!=1)return null;
            if(Title(chateauSpawn,4,144,band) || (native && Title(home1050,4,144,0)))return null;
            return farm?Farm:bridge?Bridge:Forest;
        } finally { tile.UnlockBits(bits); }
    }

    static string SpawnMap(Bitmap tile)
    {
        if(tile!=null && tile.Width==SpawnArea.Width && tile.Height==SpawnArea.Height+ExtraRows){
            if(Native1050(tile) && StartTitle(tile,spawn1050,16,13,140,9,5,190))return Farm;
            if(BandTitle(tile,spawnFarmTitle,16,13,140,9,5,190))return Farm;
            if(BandTitle(tile,spawnBridgeTitle,4,13,144,9,5,190))return Bridge;
            return BandTitle(tile,spawnForestTitle,4,13,144,9,5,190)?Forest:FadedSpawn(tile);
        }
        if(tile==null || tile.Size!=SpawnArea.Size)return null;
        if(StartTitle(tile,spawnFarmTitle,16,13,140,9,5,190))return Farm;
        if(StartTitle(tile,spawnBridgeTitle,4,13,144,9,5,190))return Bridge;
        return StartTitle(tile,spawnForestTitle,4,13,144,9,5,190)?Forest:FadedSpawn(tile);
    }
}
