// SPDX-License-Identifier: LicenseRef-HUNGER-Buddy-Community-1.0
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

internal static class ServiceChecks {
    sealed class Reply : HttpMessageHandler {
        internal HttpStatusCode status=HttpStatusCode.OK;
        internal string content;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken cancel){
            if(request.RequestUri.Scheme!="https" || request.Method!=HttpMethod.Get)
                throw new Exception("Unexpected request");
            return Task.FromResult(new HttpResponseMessage(status){Content=new StringContent(content)});
        }
    }
    static void Expect<T>(Action action) where T:Exception {
        try{action();}catch(T){return;}
        throw new Exception("Expected "+typeof(T).Name);
    }
    internal static void Run(){
        string dir=Directory.CreateTempSubdirectory("buddy-test-").FullName;
        try{
            string path=Path.Combine(dir,"quick-setup.json");
            if(!SetupStore.Load(path).Market)throw new Exception("Missing settings defaults");
            File.WriteAllText(path,"{\"Recipes\":false}");
            if(SetupStore.Load(path).BookEnabled)throw new Exception("Legacy recipe key");
            File.WriteAllText(path,"{\"Hidden\":null}");
            Expect<JsonException>(()=>SetupStore.Load(path));
            SetupStore.Save(path,new SetupOptions{Market=false});
            using(var held=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                try{
                    SetupStore.Save(path,new SetupOptions());
                    throw new Exception("Overwrote locked settings");
                }catch(Exception e)when(e is IOException or UnauthorizedAccessException){}
            if(SetupStore.Load(path).Market || Directory.GetFiles(dir,"*.tmp").Length!=0)
                throw new Exception("Failed write damaged settings");
            Console.WriteLine("PASS settings defaults, migration, invalid JSON shape and locked file");

            string exe=Path.Combine(dir,"app.exe"),next=exe+".new";
            File.WriteAllText(exe,"old");
            File.WriteAllText(next,"new");
            Expect<TimeoutException>(()=>LauncherSwap.ReplaceAndStart(exe,next,p=>{
                File.Delete(p);
                throw new TimeoutException();
            }));
            if(File.ReadAllText(exe)!="old")throw new Exception("Missing executable not restored");
            File.WriteAllText(next,"new");
            bool started=false;
            LauncherSwap.ReplaceAndStart(exe,next,p=>started=File.ReadAllText(p)=="new");
            if(!started || Directory.GetFiles(dir,"*.bak").Length!=2 || Directory.GetFiles(dir,"*.bak").Any(p=>File.ReadAllText(p)!="old"))
                throw new Exception("Unexpected backup");
            File.WriteAllText(next,"broken");
            try{
                LauncherSwap.ReplaceAndStart(exe,next,p=>{
                    File.Delete(p);
                    Directory.CreateDirectory(p);
                    throw new TimeoutException();
                });
                throw new Exception("Expected rollback failure");
            }catch(LauncherSwap.RollbackFailure e){
                if(e.InnerException is not AggregateException both || both.InnerExceptions.Count!=2 ||
                    File.ReadAllText(Path.Combine(dir,e.Backup))!="new")throw;
            }
            Console.WriteLine("PASS successful swap, preserved backup and missing candidate rollback");
        }finally{Directory.Delete(dir,true);}

        var fake=new Reply();
        using var http=new HttpClient(fake);
        const string row="""{"Name":"Key","Quantity":1,"ItemId":"123","Price":100,"Count":1,"Side":"buy"}""";
        fake.content="["+row+","+row+"]";
        var snapshot=MarketClient.Download(http,default).GetAwaiter().GetResult();
        fake.content="["+row+",null]";
        Expect<JsonException>(()=>MarketClient.Download(http,default).GetAwaiter().GetResult());
        fake.status=HttpStatusCode.Forbidden;
        Expect<HttpRequestException>(()=>MarketClient.Download(http,default).GetAwaiter().GetResult());
        fake.status=HttpStatusCode.OK;
        fake.content="[]";
        Expect<OperationCanceledException>(()=>MarketClient.Download(http,new CancellationToken(true)).GetAwaiter().GetResult());
        if(snapshot["KEY"].Count!=2)throw new Exception("Market snapshot changed");
        Console.WriteLine("PASS offline market grouping, rejection, cancellation and snapshot isolation");
    }
}
