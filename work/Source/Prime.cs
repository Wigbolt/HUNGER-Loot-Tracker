// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.Runtime.CompilerServices;
using System.Reflection;
using System.Collections.Generic;
partial class Loot {
    // Compile hot methods and read the embedded icon index on the existing background task.
    internal static void PrepareScanner(){
        var names=new HashSet<string>{
            "Live","Scan","ReadPanel","CachedAmount","ReadGear","InspectGear","ReadPrices","UpdatePrices","PrepareLines","PresentLines","Sections","Identify","Inspect","Display","Calculate",
            "SetBase","ConfirmGain","ReadItems","Amount","ReadAmount","SampleIcon","StrongSplit","Recognize","StackDigits","ReadPair",
            "CachedMatch","IconFeatures","CachePixels","CopySnapshot","Match","Searching",
            "Row","WriteLog","ReconcileBox","Accept","RetryBagIcon","AddFind","SlotDetails",
            "GearBounds","Side","VisibleBagSize","HighlightRim","CheckedCount","EmptyCorners",
            "ResolveStartingGear","ResolveStartingStacks","ResolveTitleLoot","FormatMoney","UpdateHover",
            "Header","Edge","Filled","SameCounter","Signature","ReadQuantity","ObserveContainerSling",
            "PreviewBytes","PackedRead","StackPoints","Threshold","ReadHubItem","HubFilled"
        };
        foreach(var m in typeof(Loot).GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic))
            if(names.Contains(m.Name) && !m.ContainsGenericParameters)
                RuntimeHelpers.PrepareMethod(m.MethodHandle);
        Batch.Evaluate(new float[400]);
        // No HWND, Graphics or mutable sprite cache crosses threads.
        _=findOffsets.Value;
        // Deserialize immutable data here rather than during the first hover.
        if(setup.Recipes){
            _=Catalog;
            PriceLayer.PrepareRecipeSlide();
        }
        foreach(var m in typeof(CompositionHud).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            if(m.Name is "Present" or "Layer" or "Slide")RuntimeHelpers.PrepareMethod(m.MethodHandle);
        foreach(var method in typeof(PriceLayer).GetMethods(BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)){
            if(method.Name is "SelectCraft" or "PopupDrop" or "DrawCraft" or "RecipeImage" or
                "MakeStrip" or "MakeDetail" or "Tile" or "BorrowSprite" or "BuildSprite" or
                "ApplyMatte" or "CardWidth" or "Center" or "Output" or "PaintPrices" or "TrySlide" or "DrawLayer" or "FitLayer" or "RefreshTags")
                RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }
    }
    partial class PriceLayer {
        internal static void PrepareRecipeSlide(){
            // The first recipe paint used to compile the SpriteKey dictionary
            // and queue on the UI thread. Exercise only private, disposable-free
            // collections here. Never touch the live cache or create a window.
            var map=new Dictionary<SpriteKey,System.Drawing.Bitmap>(8);
            var order=new Queue<SpriteKey>(8);
            var key=new SpriteKey(string.Empty,System.Drawing.Size.Empty);
            if(!map.TryGetValue(key,out _)){
                map.Add(key,null);
                order.Enqueue(key);
            }
            _=map.TryGetValue(key,out _);
            RuntimeHelpers.PrepareMethod(typeof(SlideWindow).GetMethod(nameof(SlideWindow.Render)).MethodHandle);
        }
    }
}
