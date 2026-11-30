using System.IO.Compression;
namespace LubcubsLauncher.Core;

public record FriendsMod(string Id,string Title,string Filename,string Url,string Sha256,string ClassPrefix,string Source);
/// <summary>Pinned optional additions for the archive's Forge 1.12.2 instances.</summary>
public sealed class FriendsMods(AppPaths paths,Downloader downloader,IReadOnlyList<FriendsMod>? specifications=null)
{
 public static bool Supported(string minecraft,string? forge)=>minecraft=="1.12.2"&&!string.IsNullOrWhiteSpace(forge);
 public static readonly IReadOnlyList<FriendsMod> Catalog=Array.AsReadOnly(new[]{
  new FriendsMod("lan","LAN Server Properties","lanserverproperties-1.0.jar","https://mediafilez.forgecdn.net/files/2994/188/lanserverproperties-1.0.jar","15577c28814cda5ce0d6c0e9039a093a6227e2c9ec3716dae9c840ec0a99e263","rikka/lanserverproperties/","https://www.curseforge.com/minecraft/mc-mods/lan-server-properties/files/2994188"),
  new FriendsMod("skins","CustomSkinLoader","CustomSkinLoader_Universal-15.1.jar","https://cdn.modrinth.com/data/idMHQ4n2/versions/yyYvYfZI/CustomSkinLoader_Universal-15.1.jar","c8769a38b3cc1da2a7b2f5827d1a53a24cd1ef6d0784b1eb545569f5882a2ffb","customskinloader/","https://modrinth.com/mod/customskinloader/version/yyYvYfZI"),
  new FriendsMod("voice","Simple Voice Chat","voicechat-forge-1.12.2-2.6.27.jar","https://cdn.modrinth.com/data/9eGKb6K1/versions/YCa5DHCu/voicechat-forge-1.12.2-2.6.27.jar","4c9608b9f131e33a8705216dec158674cc6dc6ca551cbbbadb367e50a032f8d2","de/maxhenkel/voicechat/","https://modrinth.com/mod/simple-voice-chat/version/YCa5DHCu"),
  new FriendsMod("hosting","e4all internet hosting (beta)","e4all_forge-2.5.0+1.12.x.jar","https://cdn.modrinth.com/data/fB1gJLGX/versions/uiDLAdOe/e4all_forge-2.5.0%2B1.12.x.jar","e9c49fae796f4d236841bf4db8f8476ecf4e9a429b256cc59d7b2b1c4ade1370","link/e4mc/","https://modrinth.com/mod/e4all/version/uiDLAdOe")
 });
 public async Task Apply(string game,string minecraft,string? forge,LauncherSettings settings,bool offline,IProgress<WorkProgress>? progress,CancellationToken ct)
 {
  if(!Supported(minecraft,forge))return;
  var mods=Path.Combine(game,"mods");Directory.CreateDirectory(mods);
  foreach(var mod in specifications??Catalog){
   ct.ThrowIfCancellationRequested();var target=Path.Combine(mods,"lubcubs-"+mod.Filename);
   var enabled=mod.Id switch{"lan"=>settings.LanSupport&&!settings.InternetHosting,"skins"=>settings.RestoreSkins,"voice"=>settings.VoiceChat,"hosting"=>settings.InternetHosting,_=>false};
   if(!enabled){if(File.Exists(target)){if(!await Downloader.Valid(target,mod.Sha256,ct))throw new IOException($"{mod.Title} was modified. Move {target} out of mods manually to disable it.");File.Delete(target);}continue;}
   if(mod.Id=="hosting"&&Directory.EnumerateFiles(mods,"*.jar",SearchOption.AllDirectories).Any(p=>Contains(p,"rikka/lanserverproperties/")))throw new IOException("e4all replaces LAN Server Properties. Move the map/user-provided LAN Server Properties JAR out of mods before enabling internet hosting. Your file was kept unchanged.");
   // Respect map/user-provided versions, including Forge's version-specific mod folder.
   var folders=new[]{mods,Path.Combine(mods,minecraft)}.Where(Directory.Exists);
   if(folders.SelectMany(p=>Directory.EnumerateFiles(p,"*.jar")).Any(p=>p!=target&&Contains(p,mod.ClassPrefix))){
    if(File.Exists(target)){if(!await Downloader.Valid(target,mod.Sha256,ct))throw new IOException($"Duplicate modified {mod.Title}: {target}");File.Delete(target);}continue;
   }
   if(File.Exists(target)){
    if(await Downloader.Valid(target,mod.Sha256,ct))continue;
    throw new IOException($"{mod.Title} was modified. Move {target} aside before reinstalling it.");
   }
   var cache=Path.Combine(paths.Cache,"friends-mods",mod.Filename);
   if(!File.Exists(cache)||!await Downloader.Valid(cache,mod.Sha256,ct)){
    if(offline)throw new IOException($"{mod.Title} is not cached. Play online once to download friends mods, or disable it in Settings.");
    progress?.Report(new("Installing friends mods",0,mod.Title));
    await downloader.Download(new Uri(mod.Url),cache,mod.Sha256,progress,ct);
   }
   var temp=target+".tmp";
   try{File.Copy(cache,temp,true);ct.ThrowIfCancellationRequested();File.Move(temp,target,true);}finally{if(File.Exists(temp))File.Delete(temp);}
  }
 }
 static bool Contains(string jar,string prefix){try{using var zip=ZipFile.OpenRead(jar);return zip.Entries.Any(e=>e.FullName.StartsWith(prefix,StringComparison.Ordinal)&&e.FullName.EndsWith(".class",StringComparison.Ordinal));}catch(InvalidDataException){return false;}}
}
