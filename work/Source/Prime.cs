// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Runtime.CompilerServices;
using System.Reflection;
using System.Collections.Generic;
partial class Loot {
    // Prepare recognition methods in the background. No raid state, image data or user settings are touched.
    internal static void PrepareScanner(){
        var names=new HashSet<string>{
            "Live","Scan","ReadPanel","CachedAmount","ReadGear","InspectGear","ReadPrices","UpdatePrices","PrepareLines","PresentLines","Sections","Identify","Inspect","Display","Calculate",
            "SetBase","ConfirmGain","ReadItems","ReadAmount","Recognize","StackDigits","ReadPair",
            "CachedMatch","IconFeatures","CachePixels","CopySnapshot","Match","Searching",
            "Row","WriteLog","ReconcileBox","Accept","RetryBagIcon","AddFind","SlotDetails",
            "Header","Edge","Filled","SameCounter","Signature","ReadQuantity","ObserveContainerSling"
        };
        foreach(var m in typeof(Loot).GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic))
            if(names.Contains(m.Name) && !m.ContainsGenericParameters)
                RuntimeHelpers.PrepareMethod(m.MethodHandle);
        Batch.Evaluate(new float[400]);
    }
}
