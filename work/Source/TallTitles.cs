// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Drawing;

partial class Loot
{
    // English glyphs from native 2304 x 1440 frames after CaptureRegion normalization.
    // Font spacing differs from a downscaled 2560 x 1440 screenshot.
    static readonly byte[] tallBridgeLoad=Convert.FromBase64String("AADgAAdAAAAAAAAAAIADAyYwg2GwQQHwQAIGS8CAAIZBAAQYAGiQgYAQUDCAYRAABQwACiQgIAQUDGAYhMACBoADBwgIgQxCGAYhEAADIEECAkIgghGMwAlMSABIsIGBMMyBAT7AgB8MAA/OcPAEAAAAPAAAAAAAAAAAAA==");
    static readonly byte[] bridgeCauseHeading=Convert.FromBase64String("AAA7jAfg8ICHD4APAKAhyCgkQMYCJCwQKTZAgCFjUAARA5AxYCCIAAGFBMMBRDxAxoGBYAMEHBIIBRAxAAkDDoIJoNDYKCTAwgA2TCQIJgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==");
    static readonly byte[] tallDreg=Convert.FromBase64String("AAAAAAAAAMAPAAAgBgAACAMAAMJe+4CwGRsgbIYGiJnhAD/GfQAAADIAAEAM");
    static readonly byte[] tallForestLoad=Convert.FromBase64String("AAAAAAAAAAAAAAAAAIAFGxgGH2xgA2CCDSQwIWAMzIAFEhgAGDAGCQg4CIIi4IECFgAUBEEAChyCoAp44IAFAAdBcIAChCHIBBZoYABgwBAkIABBBJKBBRKYABggAhnMOMDA4fDAHD8AD3DgDB8=");
    static readonly byte[] tallCauseHeading=Convert.FromBase64String("AAAbxAfg+MCHB8AHAPAgTCAWQEYCNiQIBTNAwDAhGIAZBYhQYBBIgAHDhOEAYhwgwsFBIAEkHBOIAZgRgAgFB4EE8EhoPCbAwwAebDQMMgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==");
    static readonly byte[] tallSuicide=Convert.FromBase64String("AAAAAAAAAABAAHyAAGEAZIAAQQAMAABAABjavGkacJIkTQ5gkgRNAkSSBE0CbN69+R4AAAAAAA==");
    static readonly byte[] tallFailed=Convert.FromBase64String("PDZ+OBB4/DA8zAAeBsPA40HBAYECwwQCQ4YBYGAgCBQkHAgQGCgEIDBEOAAOBoLAQUaBAYGCwgQCQ4QGIKAgCBQkPDQQaGx4IDAsyAAGCcPCYwM=");
    static readonly byte[] tallForestFooter=Convert.FromBase64String("FgBAAAAZAACABAAQAEAAAABgYFSUM5A4zuxwND3lHDybexGQSUmbAEEmwoRsUtJmQJCJICFR9JRxECjiywAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==");
    static readonly byte[] tallQueue=Convert.FromBase64String("TgjnGYYAzhkCmA2QSAQQAUCQUpIIAjCRCCBGADFnJBIcECIRQJSEAkJJJAlpDCGMCQRljCKa0RI=");
    static readonly byte[] tallExtract=Convert.FromBase64String("HBZWKBBorDA4zAAUHMygEFioUAIOCBQIAhAIMgwAAREmUAgIEAgHAgQGCAEIBBEOgIAIGygEDAicAAMCBQUJBIIICUBAhBIEAgAEykIBgYSGBQKDggBgQUENAokFAgE=");
    static readonly byte[] tallReturn=Convert.FromBase64String("AAAAAAAAgAAAAKAAAEAAAEAKAAAAiqRMUAwRggORFGBc6kqlkCIokhMBSqCkVAogojKJAaDMakrlsEKrt5+pAAAAAAgAAAAAAAAAAACgAAAAAAAAAAAAAAAAAAAAAAA=");
    static readonly byte[] tallEntering=Convert.FromBase64String("CVGBIzmGMYkpCACEQAgCKMEkGjAGYRjANIIoQCiEoABCAAAAAAAAAAAA");
    static readonly byte[] chateauLoad=Convert.FromBase64String("QAAAAAAcAAAAYAAAANAmnMEEgAjOwEASbGBgiAEiIAAQghEwgAABGBBCgAgoAARgBBAgQAEMhBBgAgoAAfABBBiwQAIhBoiAAMAYRCADBgSQQAgBIzADYIIRyIABE2Jw4sAdfABw4A5zcOCHGTA=");
    static readonly byte[] chateauSpawn=Convert.FromBase64String("gAAAAAAAAAAAAAAAAAAAAAAA/oBzgA8AAA84ByCAP+AHYABjEAAhABEAgAwQAjAABEAEYABjEAAhAAEAwAAQAnAABEACYABjEAAzAAcAQAAwA1AABMAD0ABjEAA/AAEAwADwA3gABEAC8AAjEAAjAAEAwAAQAsgABEAAkABjMABjADEAgAwwBswABEAMmAFuAABgAAAAAAAABgAAAAAAAAAA");
    static readonly byte[] tallParty=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACAAAAAAAAAAIAAAAAAAAAAAAAAAAAAAc89uQHANj3hSiiJk4kUokAUIeKEuSnBQpkkQyEYGJCIQoSQqSsEgS");
    static readonly byte[] tallPartyIcon=Convert.FromBase64String("AAAGAnsDvAEecOCYd+w39hv6BfwAPAA=");
    static readonly byte[] tallFarm=Convert.FromBase64String("EgAGAEQAAEgAGAAQAABgMG7EQECcCqOoKAEFMyoYIoIEBEyoQIqIEhA4oSJ5It5B8IwKAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==");

    static readonly byte[] tallSolo=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAAAAAAeAAA8AEAwAcAAA4EADgwAPDAAMABAwAHDAAeMAD4wADgAwGABwQAAAA=");
    static bool EnteringTitle(Bitmap b)=>StartTitle(b,enteringTitle,17,10,66,5,3,90) ||
        StartTitle(b,tallEntering,17,8,66,5,3,90) ||
        (Native1050(b) && StartTitle(b,enter1050,17,8,66,5,3,90));
    // Native 32:9 has wider letter spacing on the left-anchored Château loading line.
    static readonly byte[] wideChateauLoad=Convert.FromBase64String("wAAAAABgAAAAAAEAANwknIMJABOcAwKbMAEBAwFGYAFAAEaAAAYIwMBAgBFYABiAEVCAAQogIBDgBxYABuAHFGCAAgoIBAiBAQAhGAEMGCCABAIBRmAGwAhGIAIGiBCB4cA5+ADgwDvcwQMf7sA=");
    static bool LoadingChateau(Bitmap b)=>StartTitle(b,chateauLoad,17,44,110,8,4,125) ||
        (b.Tag is Size s && s.Width*9==s.Height*32 && StartTitle(b,wideChateauLoad,17,44,110,8,4,125)) ||
        (Native1050(b) && StartTitle(b,hub1050,17,44,110,8,4,125));
    static bool ArrivingChateau(Bitmap b)=>StartTitle(b,chateauSpawn,4,13,144,9,5,190) ||
        (Native1050(b) && StartTitle(b,home1050,4,13,144,9,5,190));
}
