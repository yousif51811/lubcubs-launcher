using System.Security.Cryptography;
namespace LubcubsLauncher.Core;
public sealed class InstallService(AppPaths paths,MediaFireClient media,Downloader downloader,LocalArchiveService local,IMinecraftService minecraft){
 readonly SemaphoreSlim gate=new(1,1);
 public static string InstanceDirectory(LauncherSettings settings,string id){if(!System.Text.RegularExpressions.Regex.IsMatch(id,"^[a-z0-9]{10,20}$"))throw new InvalidDataException("Invalid map ID.");return Path.Combine(settings.InstallDirectory,id);}
 public static string ManifestPath(LauncherSettings settings,string id)=>Path.Combine(InstanceDirectory(settings,id),"lubcubs-instance.json");
 public static async Task<InstallManifest?> Installed(LauncherSettings settings,string id)=>await JsonStore.Read<InstallManifest>(ManifestPath(settings,id));
 public async Task<InstallManifest> Install(MapEntry map,LaunchRecipe? recipe,LauncherSettings settings,bool fresh,IProgress<WorkProgress>? progress,CancellationToken ct){
  settings.Validate();await gate.WaitAsync(ct);
  string? stage=null;
  try{
   var existing=await Installed(settings,map.Id);if(existing!=null&&!fresh)return existing;
   var target=InstanceDirectory(settings,map.Id);Directory.CreateDirectory(settings.InstallDirectory);
   stage=target+".stage-"+Guid.NewGuid().ToString("N");var unpack=Path.Combine(stage,"unpack");var game=Path.Combine(stage,"game");Directory.CreateDirectory(game);
   var zip=Path.Combine(paths.Cache,map.Id+".zip");
   if(!File.Exists(zip)||!await Downloader.Valid(zip,map.Sha256,ct)){
    if(!await local.Extract(map,zip,progress,ct)){
     if(!map.Available)throw new FileNotFoundException("Map is unavailable online and has no local archive copy.");
     var url=await media.Resolve(map,ct);await downloader.Download(url,zip,map.Sha256,progress,ct);
    }
   }
   progress?.Report(new("Inspecting map",0,map.Filename));await ArchiveInspector.Extract(zip,unpack,ct);var layout=ArchiveInspector.Inspect(unpack,map,recipe);
   ArchiveInspector.CopyGame(layout,game);Directory.Delete(unpack,true);
   var version=await minecraft.Prepare(game,layout,settings,progress,ct);
   var manifest=new InstallManifest(map.Id,version,layout.Minecraft,layout.Forge,layout.JavaMajor,Path.Combine(target,"game"),DateTime.UtcNow,map.Sha256??Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(zip))));
   await JsonStore.Write(Path.Combine(stage,"lubcubs-instance.json"),manifest,ct);ct.ThrowIfCancellationRequested();
   // Existing instance is moved whole; saves can never be overwritten by install.
   string? backup=null;if(Directory.Exists(target)){backup=target+".backup-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff");Directory.Move(target,backup);}
   try{Directory.Move(stage,target);stage=null;}catch{if(backup!=null&&!Directory.Exists(target))Directory.Move(backup,target);throw;}
   progress?.Report(new("Ready to play",1));return manifest;
  }finally{if(stage!=null&&Directory.Exists(stage))Directory.Delete(stage,true);gate.Release();}
 }
 public async Task Repair(InstallManifest manifest,LauncherSettings settings,IProgress<WorkProgress>? progress,CancellationToken ct){await gate.WaitAsync(ct);try{var layout=new ArchiveLayout(manifest.GameDirectory,false,manifest.Minecraft,manifest.Forge,manifest.JavaMajor,"Installed recipe");await minecraft.Prepare(manifest.GameDirectory,layout,settings,progress,ct);}finally{gate.Release();}}
}
