// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Drawing;
using System.Reflection;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Collections.Generic;

class Smoke
{
    static void Main(string[] args)
    {
        var launcher = File.ReadAllBytes(args[0]);
        int limit=Path.GetFileName(args[0]).StartsWith("HungerBuddy-",StringComparison.Ordinal)?128:32;
        if(launcher.Length>limit*1024*1024)
            throw new Exception($"Launcher exceeds the {limit} MiB updater limit");
        using var pe = new PEReader(new MemoryStream(launcher));
        var assembly = File.ReadAllBytes(args[1]);
        if (pe.PEHeaders.CoffHeader.Machine != Machine.Amd64 || launcher.AsSpan().IndexOf(assembly) < 0)
            throw new Exception("Expected x64 launcher containing the exact managed build");
        var asm = Assembly.Load(assembly);
        Console.WriteLine("BUILD mvid="+asm.ManifestModule.ModuleVersionId.ToString("N"));
        var resources = new[]{"guide.dat","currency.dat","maps.dat","wordmark.dat","chateau.jpg","catalog.dat","finds.dat","eyes.dat","digits.dat","notification.wav","trader.dat","trader90.dat"};
        if(File.Exists(Path.Combine(args[2],"crafting.json")))resources=[..resources,"crafting.json"];
        if(File.Exists(Path.Combine(args[2],"skins.json")))resources=[..resources,"skins.json"];
        var portraits = new[]{"Eva","Gabriel","Hugo","Marie","Otto","Serine"};
        var assets = new[]{("buddy-sans.br","BuddySans.dat"),
            ("third-party-notices",Path.Combine("..","..","THIRD_PARTY_NOTICES.md")),
            ("shop-portraits","ShopPortraits.jpg")};
        if (asm.GetManifestResourceNames().Length != resources.Length+portraits.Length+assets.Length) throw new Exception("Resource count");
        foreach (var file in resources)
            CheckResource(Path.GetFileNameWithoutExtension(file),file,file is "crafting.json" or "skins.json" or "catalog.dat");
        foreach (var hero in portraits)
            CheckResource("character-"+hero,Path.Combine("CharacterPortraits",hero+".jpg"));
        foreach (var (name,file) in assets) CheckResource(name,file);
        Console.WriteLine("PASS embedded portraits: "+string.Join(", ",portraits));
        Console.WriteLine("PASS bundled UI font, third-party notices and shop portraits");

        void CheckResource(string name,string file,bool compressed=false)
        {
            using var stream = asm.GetManifestResourceStream(name) ?? throw new Exception("Missing embedded resource "+name);
            using var bytes = new MemoryStream();
            if(compressed){
                using var unpack=new System.IO.Compression.BrotliStream(stream,System.IO.Compression.CompressionMode.Decompress);
                unpack.CopyTo(bytes);
            }else stream.CopyTo(bytes);
            if (bytes.Length == 0 || !bytes.ToArray().AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(args[2],file))))
                throw new Exception("Embedded resource mismatch " + file);
        }
        var tracker = asm.GetType("Loot",true);
        var geometry = asm.GetType("DisplayGeometry",true);
        object Call(Type owner,string method,params object[] values) =>
            (owner.GetMethod(method,BindingFlags.Static|BindingFlags.NonPublic) ??
             throw new MissingMethodException(owner.Name,method)).Invoke(null,values);
        foreach (var (w,h,zoom,left,offset) in new[]{
            (1920,1080,.75,0,0),(2304,1440,.9,0,80),(1920,1440,.75,0,240),
            (1280,1024,.5,0,304),(1680,1050,.65625,0,80),(3440,1440,1.0,440,0),
            (3840,1080,.75,960,0),(5120,1440,1.0,1280,0),(3840,2160,1.5,0,0)})
        {
            var size = new Size(w,h);
            var scale = Call(geometry,"DisplayScale",size);
            if (Math.Abs(Convert.ToDouble(scale)-zoom)>.00001 || (int)Call(geometry,"ViewLeft",size,scale)!=left ||
                (int)Call(geometry,"ContainerOffset",size)!=offset) throw new Exception("Layout " + size);
        }
        var parse = asm.GetType("Loot+HudStyle",true).GetMethod("Parse");
        object Style(string value) => parse.Invoke(null,new object[]{value});
        bool Show(object hud,bool full,bool loot) => (bool)hud.GetType().GetMethod("ShowIn").Invoke(hud,new object[]{full,loot});
        var old = Style("Georgia|21|20|True|Left|False|True");
        if ((int)old.GetType().GetField("counter").GetValue(old)!=21 || !(bool)old.GetType().GetField("frame").GetValue(old) ||
            !Show(old,false,false)) throw new Exception("Legacy preferences");
        for (int mode=0;mode<4;mode++)
        {
            string encoded = $"Georgia|48|40|True|Right|True|True|{mode}|28|140|40|6000|False";
            var style = Style(encoded);
            if ((string)style.GetType().GetMethod("Encode").Invoke(style,null)!=encoded || !Show(style,true,false) ||
                Show(style,false,false)!=(mode==0) || Show(style,false,true)!=(mode!=2)) throw new Exception("HUD mode "+mode);
        }
        void Updates(string installed,string expected,params string[] tags)
        {
            var data = new List<object>();
            void Add(string tag,bool draft,string name,string state) =>
                data.Add(new{tag_name=tag,draft,assets=new[]{new{name,state,browser_download_url="https://github.com/Wigbolt/HUNGER-Buddy/releases/download/"+tag+"/"+name}}});
            foreach (var tag in tags) Add(tag,false,(tag=="v2.0.0"?"HungerBuddy-":"LootTracker-")+tag.Substring(1)+"-win-x64.zip","uploaded");
            Add("v9.0.0",true,"LootTracker-9.0.0-win-x64.zip","uploaded");
            Add("v8.0.0",false,"Source-8.0.0.zip","uploaded");
            Add("v7.0.0",false,"LootTracker-7.0.0-win-x64.zip","starter");
            using var input = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(data));
            if ((string)Call(tracker,"FindUpdate",input,installed)!=expected) throw new Exception("Update selection "+installed);
        }
        Updates("1.0.0-rc.177","v1.0.0","v1.0.0-rc.177","v1.0.0");
        Updates("1.0.0","v1.0.1","v1.0.0-rc.177","v1.0.1");
        Updates("1.0.1",null,"v1.0.0","v1.0.0-rc.177","v1.0.1");
        Updates("1.0.0-rc.139","v2.0.0","v2.0.0");
        Updates("1.0.0-rc.9","v1.0.0-rc.10","v1.0.0-rc.10","v1.0.0-rc.8","v2.0.0/elsewhere");
        Updates("1.0.0-rc.44","v1.0.0","v1.0.0","v1.0.0-rc.99");
        Updates("1.0.0",null,"v1.0.0","v1.0.0-rc.99");
        Updates("1.0.0","v2.0.0-rc.1","v2.0.0-rc.1","v1.0.1");
    }
}
