using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
namespace LubcubsLauncher.Core;
public sealed class Downloader(HttpClient http){
 public async Task Download(Uri url,string destination,string? sha256,IProgress<WorkProgress>? progress,CancellationToken ct){
  Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
  if(File.Exists(destination)&&await Valid(destination,sha256,ct))return;
  var partial=destination+".part";
  for(var attempt=0;attempt<4;attempt++){
   try{
    var offset=File.Exists(partial)?new FileInfo(partial).Length:0;
    using var request=new HttpRequestMessage(HttpMethod.Get,url);if(offset>0)request.Headers.Range=new RangeHeaderValue(offset,null);
    using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
    if(response.StatusCode==HttpStatusCode.RequestedRangeNotSatisfiable){File.Delete(partial);throw new IOException("Download range changed; restarting.");}
    response.EnsureSuccessStatusCode();
    var append=offset>0&&response.StatusCode==HttpStatusCode.PartialContent&&response.Content.Headers.ContentRange?.From==offset;
    if(!append)offset=0;
    var total=response.Content.Headers.ContentLength+offset;
    await using(var output=new FileStream(partial,append?FileMode.Append:FileMode.Create,FileAccess.Write,FileShare.None,81920,true)){
     await using var stream=await response.Content.ReadAsStreamAsync(ct);var buffer=new byte[81920];int read;long count=offset;var last=DateTime.MinValue;
     while((read=await stream.ReadAsync(buffer,ct))>0){await output.WriteAsync(buffer.AsMemory(0,read),ct);count+=read;if(DateTime.UtcNow-last>TimeSpan.FromMilliseconds(150)){last=DateTime.UtcNow;progress?.Report(new("Downloading",total>0?(double)count/total.Value:0,$"{count/1048576d:0.0} / {total/1048576d:0.0} MB"));}}
     if(total.HasValue&&count!=total.Value)throw new IOException("Download ended early.");
    }
    if(!await Valid(partial,sha256,ct)){File.Delete(partial);throw new InvalidDataException("SHA-256 did not match the published file hash.");}
    File.Move(partial,destination,true);return;
   }catch(Exception e)when(e is HttpRequestException or IOException && attempt<3){await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2,attempt)),ct);}
  }
 }
 public static async Task<bool> Valid(string path,string? hash,CancellationToken ct){if(string.IsNullOrEmpty(hash))return true;await using var s=File.OpenRead(path);return Convert.ToHexString(await SHA256.HashDataAsync(s,ct)).Equals(hash,StringComparison.OrdinalIgnoreCase);}
}
