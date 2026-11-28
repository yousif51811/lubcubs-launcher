using System.Diagnostics;
using System.Text.RegularExpressions;
namespace LubcubsLauncher.Core;
public record LocalArchiveIndex(string ArchivePath,Dictionary<string,string> Entries);
public sealed class LocalArchiveService(AppPaths paths){
 public async Task<LocalArchiveIndex?> Load()=>await JsonStore.Read<LocalArchiveIndex>(Path.Combine(paths.Cache,"local-archive.json"));
 public async Task<int> Register(string archive,IReadOnlyList<MapEntry> catalog,CancellationToken ct){
  if(!File.Exists(archive))throw new FileNotFoundException("Archive not found.",archive);
  if(!archive.EndsWith(".7z",StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Choose the Lubcubs .7z archive.");
  using var p=Start(["l","-slt","--",Path.GetFullPath(archive)]);var read=p.StandardOutput.ReadToEndAsync(ct);var error=p.StandardError.ReadToEndAsync(ct);using var cancel=ct.Register(()=>{try{p.Kill(true);}catch(InvalidOperationException){}});await p.WaitForExitAsync(ct);var output=await read;if(p.ExitCode!=0)throw new IOException("7-Zip could not read this archive: "+await error);
  var names=Regex.Matches(output,@"^Path = (.*\.zip)\r?$",RegexOptions.Multiline).Select(m=>m.Groups[1].Value.TrimEnd('\r')).ToArray();
  var entries=new Dictionary<string,string>();
  foreach(var map in catalog){var matches=names.Where(n=>n.Replace('\\','/').Split('/').Last()==map.Filename).ToArray();if(matches.Length==1)entries[map.Id]=matches[0];else{var exact=matches.Where(n=>n.Replace('\\','/').EndsWith(map.Folder+"/"+map.Filename,StringComparison.Ordinal)).ToArray();if(exact.Length==1)entries[map.Id]=exact[0];}}
  await JsonStore.Write(Path.Combine(paths.Cache,"local-archive.json"),new LocalArchiveIndex(Path.GetFullPath(archive),entries),ct);return entries.Count;
 }
 public async Task<bool> Extract(MapEntry map,string destination,IProgress<WorkProgress>? progress,CancellationToken ct){
  var index=await Load();if(index==null||!index.Entries.TryGetValue(map.Id,out var entry)||!File.Exists(index.ArchivePath))return false;
  progress?.Report(new("Reading local archive",0,"Solid 7z archives may take several minutes to seek. Your original is unchanged."));
  Directory.CreateDirectory(Path.GetDirectoryName(destination)!);var temp=destination+".local-part";
  try{
   using var p=Start(["x","-so","-spd","--",index.ArchivePath,entry]);using var cancel=ct.Register(()=>{try{p.Kill(true);}catch(InvalidOperationException){}});var error=p.StandardError.ReadToEndAsync(ct);
   await using(var output=new FileStream(temp,FileMode.Create)){await p.StandardOutput.BaseStream.CopyToAsync(output,ct);}
   await p.WaitForExitAsync(ct);if(p.ExitCode!=0)throw new IOException("7-Zip extraction failed: "+await error);
   if(!await Downloader.Valid(temp,map.Sha256,ct))throw new InvalidDataException("The local ZIP does not match MediaFire's published SHA-256. The archive was left unchanged.");
   File.Move(temp,destination,true);return true;
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 static Process Start(string[] args){
  foreach(var tool in new[]{"7zz","7z",OperatingSystem.IsWindows()?@"C:\Program Files\7-Zip\7z.exe":"/usr/local/bin/7zz","/opt/homebrew/bin/7zz"}){
   try{var info=new ProcessStartInfo(tool){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};foreach(var a in args)info.ArgumentList.Add(a);return Process.Start(info)!;}catch(System.ComponentModel.Win32Exception){}
  }
  throw new FileNotFoundException("Local .7z import needs 7-Zip (7z or 7zz) installed. Online map downloads do not need it.");
 }
}
