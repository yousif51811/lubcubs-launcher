using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace LubcubsLauncher.Core;
public record MapEntry {
 public string Id {get;init;}=""; public string Filename {get;init;}=""; public string Title {get;init;}="";
 public string Creator {get;init;}=""; public string Folder {get;init;}=""; public string Category {get;init;}="Other";
 public string SourceUrl {get;init;}=""; public string? Sha256 {get;init;} public long Size {get;init;}
 public string? MinecraftHint {get;init;} public bool Available {get;init;}=true;
 public string SizeLabel => $"{Size / 1048576d:0} MB";
}
public record LaunchRecipe(string MapId,string Minecraft,string? Forge,int JavaMajor,string Evidence,string? Description=null,string? PlayerInfo=null,string[]? VerifiedPlatforms=null) {
 public string Readiness => VerifiedPlatforms?.Contains(Platform.Id)==true?"Verified":"Experimental";
}
public record InstallManifest(string MapId,string Version,string Minecraft,string? Forge,int JavaMajor,string GameDirectory,DateTime InstalledAt,string ArchiveHash);
public record WorkProgress(string Stage,double Fraction=0,string Detail="");
public record Profile(string Name,string Kind="Local",string? Uuid=null);
public sealed class LauncherSettings {
 public string InstallDirectory {get;set;}=Path.Combine(AppPaths.DefaultRoot,"instances");
 public int RamMb {get;set;}=GC.GetGCMemoryInfo().TotalAvailableMemoryBytes>=8L*1024*1024*1024?4096:2048;
 public int Width {get;set;}=1280; public int Height {get;set;}=720;
 public string? JavaOverride {get;set;}
 public bool InternetHosting {get;set;}
 public bool LanSupport {get;set;}=true;
 public bool RestoreSkins {get;set;}=true;
 public bool VoiceChat {get;set;}=true;
 public bool OptimizeGame {get;set;}=true;
 public bool PlayerChosen {get;set;}
 public bool HasPlayer=>PlayerChosen&&Profile.Kind=="Local"&&PlayerProfiles.ValidName(Profile.Name);
 public LauncherSettings Copy()=>(LauncherSettings)MemberwiseClone();
 public void RequirePlayer(){if(!HasPlayer)throw new InvalidOperationException("Choose a local player name before playing.");}
 public Profile Profile {get;set;}=new("Player");
 public void Validate(){if(RamMb<1024||RamMb>65536)throw new InvalidDataException("RAM must be between 1024 and 65536 MB."); if(Width<640||Height<480||Width>16384||Height>16384)throw new InvalidDataException("Resolution must be between 640×480 and 16384×16384."); if(!PlayerProfiles.ValidName(Profile.Name))throw new InvalidDataException("Use a player name of 1–16 letters, numbers or underscores."); if(!Path.IsPathFullyQualified(InstallDirectory))throw new InvalidDataException("Choose an absolute installation path."); if(!string.IsNullOrWhiteSpace(JavaOverride)&&!File.Exists(JavaOverride))throw new FileNotFoundException("Java override does not exist.");}
}
public static class AppVersion {public static string Value=>typeof(AppVersion).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute),false).OfType<System.Reflection.AssemblyInformationalVersionAttribute>().First().InformationalVersion.Split('+')[0];}
public static class Platform {public static string Id => $"{(OperatingSystem.IsWindows()?"win":OperatingSystem.IsMacOS()?"osx":"linux")}-{RuntimeInformation.ProcessArchitecture.ToString().ToLowerInvariant()}";}
public sealed class AppPaths(string? root=null) {
 public static string DefaultRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LubcubsLauncher");
 public string Root {get;}=root??DefaultRoot;
 public string Shared=>Path.Combine(Root,"shared"); public string Cache=>Path.Combine(Root,"cache"); public string Logs=>Path.Combine(Root,"logs");
 public void Ensure(){foreach(var p in new[]{Root,Shared,Cache,Logs})Directory.CreateDirectory(p);}
}
public static class JsonStore {
 public static readonly JsonSerializerOptions Options=new(){PropertyNamingPolicy=JsonNamingPolicy.CamelCase,PropertyNameCaseInsensitive=true,WriteIndented=true};
 public static async Task<T?> Read<T>(string path,CancellationToken ct=default){if(!File.Exists(path))return default;await using var s=File.OpenRead(path);return await JsonSerializer.DeserializeAsync<T>(s,Options,ct);}
 public static async Task Write<T>(string path,T value,CancellationToken ct=default){Directory.CreateDirectory(Path.GetDirectoryName(path)!);var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";try{await File.WriteAllTextAsync(temp,JsonSerializer.Serialize(value,Options),ct);File.Move(temp,path,true);}finally{if(File.Exists(temp))File.Delete(temp);}}
 public static async Task<T> Resource<T>(string name){using var s=typeof(JsonStore).Assembly.GetManifestResourceStream("LubcubsLauncher.Core.Data."+name)??throw new FileNotFoundException(name);return (await JsonSerializer.DeserializeAsync<T>(s,Options))!;}
}
public static class Readiness {public static string Of(MapEntry m,LaunchRecipe? r)=>!m.Available?"Unavailable":r?.Readiness??"Needs setup";}
