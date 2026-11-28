using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace LubcubsLauncher.Core;
public sealed class MediaFireClient(HttpClient http) {
 public const string RootKey="xzqi4b4qsw3qn";
 public async Task<IReadOnlyList<JsonNode>> Content(string key,string kind,CancellationToken ct){
  if(!Regex.IsMatch(key,"^[a-z0-9]{10,20}$"))throw new InvalidDataException("Invalid MediaFire key.");
  var items=new List<JsonNode>();
  for(var chunk=1;chunk<=10000;chunk++){
   JsonNode? body=null;
   for(var attempt=0;attempt<4;attempt++){
    using var response=await http.GetAsync($"https://www.mediafire.com/api/1.5/folder/get_content.php?folder_key={key}&content_type={kind}&chunk={chunk}&chunk_size=1000&response_format=json",ct);
    if(response.StatusCode==HttpStatusCode.TooManyRequests|| (int)response.StatusCode>=500){if(attempt==3)response.EnsureSuccessStatusCode();await Task.Delay(TimeSpan.FromSeconds(Math.Min(response.Headers.RetryAfter?.Delta?.TotalSeconds??Math.Pow(2,attempt),60)),ct);continue;}
    response.EnsureSuccessStatusCode();body=JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))?["response"];break;
   }
   if(body?["result"]?.ToString()=="Error")throw new IOException("MediaFire: "+body["message"]);
   var content=body?["folder_content"]??throw new InvalidDataException("MediaFire returned no folder listing.");
   items.AddRange(content[kind]?.AsArray().OfType<JsonNode>()??[]);
   if(content["more_chunks"]?.ToString()!="yes")return items;
  }
  throw new InvalidDataException("MediaFire pagination limit reached.");
 }
 public async Task<List<MapEntry>> Index(IProgress<WorkProgress>? progress,CancellationToken ct){
  var visited=new HashSet<string>();var maps=new Dictionary<string,MapEntry>();
  async Task Walk(string key,string folder){
   if(!visited.Add(key))return;
   progress?.Report(new("Indexing archive",0,$"{maps.Count} maps • {folder}"));
   foreach(var f in await Content(key,"files",ct)){
    var name=f["filename"]!.ToString();if(!name.EndsWith(".zip",StringComparison.OrdinalIgnoreCase))continue;
    var id=f["quickkey"]!.ToString();var hint=Regex.Match(name,@"\b1\.\d+(?:\.\d+)?\b");
    var entry=new MapEntry{Id=id,Filename=name,Title=Regex.Replace(name[..^4],@"^1\.\d+(?:\.\d+)?\s*-?\s*", ""),Creator=folder.Split('/')[0],Folder=folder,SourceUrl=f["links"]?["normal_download"]?.ToString().Replace("/file_premium/","/file/")??$"https://www.mediafire.com/file/{id}/file",Sha256=f["hash"]?.ToString(),Size=long.Parse(f["size"]!.ToString()),MinecraftHint=hint.Success?hint.Value:null,Category=Category(name)};
    maps.TryAdd(id,entry);
   }
   foreach(var f in await Content(key,"folders",ct))await Walk(f["folderkey"]!.ToString(),string.IsNullOrEmpty(folder)?f["name"]!.ToString():folder+"/"+f["name"]);
  }
  await Walk(RootKey,"");return maps.Values.OrderBy(m=>m.Title).ToList();
 }
 public static string Category(string name){var s=name.ToLowerInvariant();return s.Contains("tycoon")?"Tycoon":s.Contains("simulator")?"Simulator":s.Contains("crack")||s.Contains("escape")?"Adventure":s.Contains("training")||s.Contains("hide and seek")||s.Contains("defence")||s.Contains("board game")?"Minigame":"Other";}
 public async Task<Uri> Resolve(MapEntry map,CancellationToken ct){
  // File IDs, not catalog-supplied hosts, determine the landing page.
  if(!Regex.IsMatch(map.Id,"^[a-z0-9]{10,20}$"))throw new InvalidDataException("Invalid file ID.");
  using var response=await http.GetAsync($"https://www.mediafire.com/file/{map.Id}/file",ct);
  if(response.StatusCode==HttpStatusCode.NotFound)throw new FileNotFoundException("This map is no longer available on MediaFire.");
  response.EnsureSuccessStatusCode();var html=await response.Content.ReadAsStringAsync(ct);
  var doc=new HtmlAgilityPack.HtmlDocument();doc.LoadHtml(html);
  var link=doc.DocumentNode.SelectSingleNode("//a[@id='downloadButton']")?.GetAttributeValue("href",null);
  if(link==null)throw new IOException("MediaFire did not provide a public download. Open the source page to check access restrictions or a challenge.");
  var uri=new Uri(WebUtility.HtmlDecode(link));
  if(uri.Scheme!="https"||!uri.Host.EndsWith(".mediafire.com",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Unexpected download host.");
  return uri;
 }
}
public sealed class CatalogService(AppPaths paths,MediaFireClient media){
 public async Task<List<MapEntry>> Load(){try{return await JsonStore.Read<List<MapEntry>>(Path.Combine(paths.Cache,"catalog.json"))??await JsonStore.Resource<List<MapEntry>>("catalog.json");}catch(System.Text.Json.JsonException){return await JsonStore.Resource<List<MapEntry>>("catalog.json");}}
 public async Task<List<MapEntry>> Refresh(IProgress<WorkProgress>? progress,CancellationToken ct){var old=await Load();var fresh=await media.Index(progress,ct);var ids=fresh.Select(m=>m.Id).ToHashSet();fresh.AddRange(old.Where(m=>!ids.Contains(m.Id)).Select(m=>m with{Available=false}));await JsonStore.Write(Path.Combine(paths.Cache,"catalog.json"),fresh,ct);await JsonStore.Write(Path.Combine(paths.Cache,"catalog-meta.json"),new{refreshedAt=DateTime.UtcNow},ct);return fresh;}
}
