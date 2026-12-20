// SPDX-License-Identifier: GPL-3.0-only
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
            "Header","Edge","Filled","SameCounter","Signature","ReadQuantity","ObserveContainerSling"
        };
        foreach(var m in typeof(Loot).GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic))
            if(names.Contains(m.Name) && !m.ContainsGenericParameters)
                RuntimeHelpers.PrepareMethod(m.MethodHandle);
        Batch.Evaluate(new float[400]);
        // No HWND, Graphics or mutable sprite cache crosses threads.
        _=findOffsets.Value;
        // Deserialize immutable data here rather than during the first hover.
        if(setup.Recipes)_=Catalog;
        foreach(var m in typeof(CompositionHud).GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            if(m.Name is "Present" or "Layer" or "Slide")RuntimeHelpers.PrepareMethod(m.MethodHandle);
        foreach(var method in typeof(PriceLayer).GetMethods(BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)){
            if(method.Name is "SelectCraft" or "PopupDrop" or "DrawCraft" or "RecipeImage" or
                "MakeStrip" or "MakeDetail" or "Tile" or "BorrowSprite" or "BuildSprite" or
                "ApplyMatte" or "PaintPrices" or "TrySlide" or "DrawLayer" or "FitLayer" or "RefreshTags")
                RuntimeHelpers.PrepareMethod(method.MethodHandle);
        }
    }
}
