// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Text.Json;

internal static class UserData {
    internal static string PositionPath=>Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HungerLootTracker","position.txt");

    internal static T ReadJson<T>(string path)=>JsonSerializer.Deserialize<T>(File.ReadAllText(path));
    internal static void SaveJson<T>(string path,T value)=>Write(path,JsonSerializer.Serialize(value));
    internal static void Write(string path,string content){
        string directory=Path.GetDirectoryName(Path.GetFullPath(path));
        Directory.CreateDirectory(directory);
        string temporary=Path.Combine(directory,Path.GetRandomFileName()+".tmp");
        // Only clean up a file we created. Publish after the writer closes successfully.
        var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        try{
            using(stream)
            using(var writer=new StreamWriter(stream))writer.Write(content);
            File.Move(temporary,path,true);
        }catch{
            try{File.Delete(temporary);}
            catch(Exception cleanup)when(cleanup is IOException or UnauthorizedAccessException){
                System.Diagnostics.Trace.WriteLine("Temporary settings cleanup failed ("+cleanup.GetType().Name+")");
            }
            throw;
        }
    }
}
