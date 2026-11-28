using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace LubcubsLauncher.Core;
public static class LegacyForge {
 // Older official Forge installers embed versionInfo instead of version.json.
 public static async Task<string> Install(AppPaths paths,string game,string minecraft,string forge,CancellationToken ct){
  if(!Regex.IsMatch(minecraft,@"^1\.\d+(\.\d+)?$")||!Regex.IsMatch(forge,@"^\d+(\.\d+){2,4}$"))throw new InvalidDataException("Invalid Forge version.");
  var coordinate=$"{minecraft}-{forge}";var jar=Path.Combine(paths.Cache,$"forge-{coordinate}-installer.jar");
  using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(5)};
  await new Downloader(http).Download(new Uri($"https://maven.minecraftforge.net/net/minecraftforge/forge/{coordinate}/forge-{coordinate}-installer.jar"),jar,null,null,ct);
  using var zip=ZipFile.OpenRead(jar);var profileEntry=zip.GetEntry("install_profile.json")??throw new InvalidDataException("Forge installer has no install profile.");
  using var input=profileEntry.Open();var profile=await JsonNode.ParseAsync(input,cancellationToken:ct)??throw new InvalidDataException("Invalid Forge profile.");
  var version=profile["versionInfo"]??throw new InvalidDataException("Installer is not in legacy format.");var id=version["id"]!.ToString();
  if(!Regex.IsMatch(id,@"^[\w.\-]+$"))throw new InvalidDataException("Invalid installed Forge ID.");
  var versionDir=Path.Combine(game,"versions",id);Directory.CreateDirectory(versionDir);await File.WriteAllTextAsync(Path.Combine(versionDir,id+".json"),version.ToJsonString(),ct);
  var embedded=profile["install"]?["filePath"]?.ToString()??throw new InvalidDataException("Forge universal file missing.");var entry=zip.GetEntry(embedded)??throw new InvalidDataException("Forge universal archive missing.");
  var lib=Path.Combine(paths.Shared,"libraries","net","minecraftforge","forge",coordinate,$"forge-{coordinate}.jar");Directory.CreateDirectory(Path.GetDirectoryName(lib)!);
  await using(var source=entry.Open())await using(var output=File.Create(lib)){await source.CopyToAsync(output,ct);}
  return id;
 }
}
