using LubcubsLauncher.Core;
namespace LubcubsLauncher.Desktop;
public static class LauncherCli {
 public static async Task<int> Run(string[] args){
  string? Arg(string flag){var i=Array.IndexOf(args,flag);return i>=0&&i+1<args.Length?args[i+1]:null;}
  var paths=new AppPaths(Arg("--data"));paths.Ensure();using var http=new HttpClient{Timeout=TimeSpan.FromMinutes(10)};var media=new MediaFireClient(http);var catalog=new CatalogService(paths,media);var log=new DiagnosticLog(paths);var accounts=new AccountService(paths,log);var minecraft=new MinecraftService(paths,accounts,log);var local=new LocalArchiveService(paths);var installer=new InstallService(paths,media,new Downloader(http),local,minecraft);
  using var cts=new CancellationTokenSource();Console.CancelKeyPress+=(_,e)=>{e.Cancel=true;cts.Cancel();};var progress=new Progress<WorkProgress>(p=>Console.WriteLine($"{p.Stage} {p.Fraction:P0} {p.Detail}"));
  try{
   if(args.Contains("--tailscale-status")){var ts=await new TailscaleService(paths,http).Status(cts.Token);Console.WriteLine($"{ts.State}: {ts.Devices.Count(d=>d.Online)} online peer(s)");return 0;}
   var maps=await catalog.Load();if(args.Contains("--refresh")){maps=await catalog.Refresh(progress,cts.Token);Console.WriteLine($"Indexed {maps.Count} maps.");}
   if(Arg("--import") is { } archive){Console.WriteLine($"Matched {await local.Register(archive,maps,cts.Token)} local maps.");}
   if(Arg("--inspect") is { } zip){var map=maps.FirstOrDefault(m=>m.Filename==Path.GetFileName(zip))??new MapEntry{Filename=Path.GetFileName(zip)};var target=Path.Combine(paths.Cache,"inspect-"+Guid.NewGuid().ToString("N"));try{await ArchiveInspector.Extract(zip,target,cts.Token);var recipes=await JsonStore.Resource<List<LaunchRecipe>>("recipes.json");Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(ArchiveInspector.Inspect(target,map,recipes.FirstOrDefault(r=>r.MapId==map.Id)),JsonStore.Options));}finally{if(Directory.Exists(target))Directory.Delete(target,true);}}
   if(Arg("--map") is { } id){var settings=new LauncherSettings{InstallDirectory=Path.Combine(paths.Root,"instances"),InternetHosting=args.Contains("--internet-hosting")};if(args.Contains("--launch")){settings.Profile=new(Arg("--username")??"");settings.PlayerChosen=true;settings.RequirePlayer();}var map=maps.Single(m=>m.Id==id);var recipes=await JsonStore.Resource<List<LaunchRecipe>>("recipes.json");var manifest=await installer.Install(map,recipes.FirstOrDefault(r=>r.MapId==id),settings,false,progress,cts.Token);Console.WriteLine("Installed: "+manifest.GameDirectory);if(args.Contains("--launch"))return await minecraft.Launch(manifest,settings,args.Contains("--offline"),progress,cts.Token);}
   if(args.Contains("--validate-catalog")){var entries=await PresentationCatalog.Load();foreach(var map in maps){if(!entries.TryGetValue(map.Id,out var entry)||entry.Media.Length==0||entry.Media.Any(m=>m.Width<=0||m.Height<=0))throw new InvalidDataException("Missing artwork metadata for "+map.Id);}}
   if(args.Contains("--list"))foreach(var m in maps)Console.WriteLine($"{m.Id}\t{m.Filename}\t{m.Creator}");return 0;
  }catch(Exception e){Console.Error.WriteLine(DiagnosticLog.Redact(e.ToString()));return 1;}
 }
}
