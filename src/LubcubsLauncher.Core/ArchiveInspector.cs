using System.IO.Compression;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace LubcubsLauncher.Core;
public sealed record ArchiveLayout(string Root,bool WorldOnly,string Minecraft,string? Forge,int JavaMajor,string Evidence);
public static class ArchiveInspector {
 public static async Task Extract(string archive,string target,CancellationToken ct){
  Directory.CreateDirectory(target);var root=Path.GetFullPath(target)+Path.DirectorySeparatorChar;
  using var zip=ZipFile.OpenRead(archive);long total=0;
  if(zip.Entries.Count>200000)throw new InvalidDataException("Archive has too many entries.");
  foreach(var entry in zip.Entries){ct.ThrowIfCancellationRequested();var name=entry.FullName.Replace('\\','/');
   if(name.StartsWith('/')||name.Split('/').Any(x=>x==".."||x.Contains(':'))||((entry.ExternalAttributes>>16)&0xF000)==0xA000)throw new InvalidDataException("Unsafe path or symbolic link in archive.");
   var path=Path.GetFullPath(Path.Combine(target,name));if(!path.StartsWith(root,StringComparison.Ordinal))throw new InvalidDataException("Archive path escapes destination.");
   total=checked(total+entry.Length);if(total>20L*1024*1024*1024)throw new InvalidDataException("Archive expands beyond 20 GB.");
   if(name.EndsWith('/')){Directory.CreateDirectory(path);continue;}
   Directory.CreateDirectory(Path.GetDirectoryName(path)!);await using var input=entry.Open();await using var output=new FileStream(path,FileMode.CreateNew);await input.CopyToAsync(output,ct);
  }
 }
 public static ArchiveLayout Inspect(string extracted,MapEntry map,LaunchRecipe? recipe){
  var worldDirs=Directory.GetFiles(extracted,"level.dat",SearchOption.AllDirectories).Select(Path.GetDirectoryName).OfType<string>().ToArray();
  if(worldDirs.Length==0)throw new InvalidDataException("No Minecraft world found in this archive.");
  var gameRoots=Directory.GetDirectories(extracted,"saves",SearchOption.AllDirectories).Where(s=>worldDirs.Any(w=>w.StartsWith(s+Path.DirectorySeparatorChar,StringComparison.Ordinal))).Select(Path.GetDirectoryName).OfType<string>().Distinct().ToArray();
  if(gameRoots.Length>1)throw new InvalidDataException("Multiple game folders found; a map-specific recipe is needed.");
  var worldOnly=gameRoots.Length==0;if(worldOnly&&worldDirs.Length!=1)throw new InvalidDataException("Multiple loose worlds need a map-specific recipe.");
  var root=worldOnly?worldDirs[0]:gameRoots[0];
  var versions=new HashSet<string>();var forges=new HashSet<string>();
  var hasMods=Directory.Exists(Path.Combine(root,"mods"))&&Directory.EnumerateFiles(Path.Combine(root,"mods"),"*.jar",SearchOption.AllDirectories).Any();
  foreach(var file in Directory.GetFiles(root,"*.json",SearchOption.AllDirectories).Where(f=>f.Contains(Path.DirectorySeparatorChar+"versions"+Path.DirectorySeparatorChar)||Path.GetFileName(f) is "manifest.json" or "mmc-pack.json")){
   try{var j=JsonNode.Parse(File.ReadAllText(file));var mc=j?["inheritsFrom"]?.ToString()??j?["minecraft"]?["version"]?.ToString();if(mc!=null&&Regex.IsMatch(mc,@"^1\.\d+(\.\d+)?$"))versions.Add(mc);
    var id=j?["id"]?.ToString()??"";var fm=Regex.Match(id,@"forge[-]?([\d.]+)",RegexOptions.IgnoreCase);if(fm.Success)forges.Add(fm.Groups[1].Value);
    foreach(var l in j?["minecraft"]?["modLoaders"]?.AsArray()??[]){var loader=l?["id"]?.ToString();if(loader?.StartsWith("forge-")==true)forges.Add(loader[6..]);}
    foreach(var component in j?["components"]?.AsArray()??[]){if(component?["uid"]?.ToString()=="net.minecraft")versions.Add(component["version"]!.ToString());if(component?["uid"]?.ToString()=="net.minecraftforge")forges.Add(component["version"]!.ToString());}
   }catch(System.Text.Json.JsonException){}
  }
  var log=Path.Combine(root,"logs","latest.log");if(File.Exists(log)){var text=File.ReadAllText(log);foreach(Match m in Regex.Matches(text,@"Forge Mod Loader version ([\d.]+) for Minecraft ([\d.]+)")){forges.Add(m.Groups[1].Value);versions.Add(m.Groups[2].Value);}}
  // The world’s current FML ModList is authoritative; old registry snapshots are ignored.
  foreach(var world in worldDirs.Where(w=>!Path.GetFileName(w).Contains("Backup",StringComparison.OrdinalIgnoreCase))){var metadata=NbtMetadata.Read(Path.Combine(world,"level.dat"));if(metadata.Minecraft!=null&&Regex.IsMatch(metadata.Minecraft,@"^1\.\d+(\.\d+)?$"))versions.Add(metadata.Minecraft);if(metadata.Forge!=null)forges.Add(metadata.Forge);}
  if(versions.Count>1||forges.Count>1)throw new InvalidDataException("Conflicting game/Forge metadata; needs a checked recipe.");
  var version=recipe?.Minecraft??versions.SingleOrDefault();
  if(version==null)throw new InvalidDataException($"No authoritative Minecraft version in archive. Filename suggests {map.MinecraftHint??"unknown"}; needs a recipe.");
  if(recipe!=null&&versions.Any(v=>v!=recipe.Minecraft))throw new InvalidDataException("Recipe and archive Minecraft versions disagree.");
  var forge=recipe?.Forge??forges.SingleOrDefault();
  if(recipe?.Forge!=null&&forges.Any(v=>v!=recipe.Forge))throw new InvalidDataException("Recipe and archive Forge versions disagree.");
  if(hasMods&&forge==null)throw new InvalidDataException("Mods found, but no exact Forge version. Needs setup.");
  var major=recipe?.JavaMajor??JavaMajor(version);
  return new(root,worldOnly,version,forge,major,recipe?.Evidence??"Detected from archive metadata / original log");
 }
 public static int JavaMajor(string minecraft){var v=Version.Parse(minecraft);return v>=new Version(1,20,5)?21:v>=new Version(1,18)?17:v>=new Version(1,17)?16:8;}
 public static void CopyGame(ArchiveLayout layout,string target){
  if(layout.WorldOnly){CopyTree(layout.Root,Path.Combine(target,"saves",Path.GetFileName(layout.Root)));return;}
  // Deliberately exclude publisher credentials, old logs, executables and unrelated launcher files.
  var allowed=new[]{"saves","mods","config","addons","addonpacks","resourcepacks","resources","scripts","structures","shaderpacks","customnpcs","schematics"};
  foreach(var folder in allowed){var source=Path.Combine(layout.Root,folder);if(Directory.Exists(source))CopyTree(source,Path.Combine(target,folder));}
  foreach(var file in Directory.GetFiles(layout.Root)){var n=Path.GetFileName(file);if(n is "options.txt" or "optionsof.txt" or "additions_client_data.dat")File.Copy(file,Path.Combine(target,n),true);}
 }
 public static void CopyTree(string source,string dest){Directory.CreateDirectory(dest);foreach(var f in Directory.GetFiles(source))File.Copy(f,Path.Combine(dest,Path.GetFileName(f)),true);foreach(var d in Directory.GetDirectories(source))CopyTree(d,Path.Combine(dest,Path.GetFileName(d)));}
}
