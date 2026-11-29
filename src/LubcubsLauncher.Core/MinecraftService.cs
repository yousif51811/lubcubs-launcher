using System.Diagnostics;
using System.Runtime.InteropServices;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.ProcessBuilder;
using CmlLib.Core.VersionLoader;
using CmlLib.Core.Installer.Forge;
namespace LubcubsLauncher.Core;
public interface IMinecraftService {
 Task<string> Prepare(string directory,ArchiveLayout layout,LauncherSettings settings,IProgress<WorkProgress>? progress,CancellationToken ct);
 Task<int> Launch(InstallManifest manifest,LauncherSettings settings,bool offline,IProgress<WorkProgress>? progress,CancellationToken ct);
}
public sealed class MinecraftService(AppPaths paths,AccountService accounts,DiagnosticLog log):IMinecraftService{
 public static void CheckPlatform(string minecraft){if(RuntimeInformation.ProcessArchitecture==Architecture.Arm64&&Version.Parse(minecraft)<new Version(1,19))throw new PlatformNotSupportedException(OperatingSystem.IsMacOS()?"This legacy map needs x64 Java and native libraries. Run the macOS Intel launcher under Rosetta 2, then install the map there.":"This legacy map requires an x64 operating environment. Use the x64 launcher on an x64 system.");}
 MinecraftLauncher Launcher(string directory,bool localOnly=false){var p=new MinecraftPath(Path.GetFullPath(directory)){Assets=Path.Combine(paths.Shared,"assets"),Library=Path.Combine(paths.Shared,"libraries"),Runtime=Path.Combine(paths.Shared,"runtime")};var parameters=MinecraftLauncherParameters.CreateDefault(p);if(localOnly)parameters.VersionLoader=new LocalJsonVersionLoader(p);return new MinecraftLauncher(parameters);}
 public async Task<string> Prepare(string directory,ArchiveLayout layout,LauncherSettings settings,IProgress<WorkProgress>? progress,CancellationToken ct){
  CheckPlatform(layout.Minecraft);var launcher=Launcher(directory);launcher.ByteProgressChanged+=(_,e)=>progress?.Report(new("Installing Minecraft",e.TotalBytes>0?(double)e.ProgressedBytes/e.TotalBytes:0));
  progress?.Report(new("Installing Minecraft",0,$"Minecraft {layout.Minecraft} • Java {layout.JavaMajor}"));
  await launcher.InstallAsync(layout.Minecraft,ct);
  var version=layout.Minecraft;
  if(layout.Forge!=null){progress?.Report(new("Installing Forge",0,layout.Forge));var installer=new ForgeInstaller(launcher);try{version=await installer.Install(layout.Minecraft,layout.Forge,new ForgeInstallOptions{CancellationToken=ct,JavaPath=string.IsNullOrWhiteSpace(settings.JavaOverride)?null:settings.JavaOverride,InstallerOutput=new Progress<string>(log.Write)});}catch(FileNotFoundException e)when(Path.GetFileName(e.FileName)=="version.json"){log.Write("Using legacy Forge install_profile.json adapter.");version=await LegacyForge.Install(paths,directory,layout.Minecraft,layout.Forge,ct);}await launcher.InstallAsync(version,ct);}
  using(var http=new HttpClient()){await new FriendsMods(paths,new Downloader(http)).Apply(directory,layout.Minecraft,layout.Forge,settings,false,progress,ct);}
  return version;
 }
 public static async Task ValidateJava(string executable,int expected,CancellationToken ct){
  var start=new ProcessStartInfo(executable){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};start.ArgumentList.Add("-version");
  using var p=Process.Start(start)??throw new IOException("Could not start Java.");using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(15));
  using var cancel=timeout.Token.Register(()=>{try{p.Kill(true);}catch(InvalidOperationException){}});var stdout=p.StandardOutput.ReadToEndAsync(timeout.Token);var stderr=p.StandardError.ReadToEndAsync(timeout.Token);await p.WaitForExitAsync(timeout.Token);var text=await stdout+await stderr;
  var match=System.Text.RegularExpressions.Regex.Match(text,@"version ""(?<major>\d+)(?:\.(?<minor>\d+))?");
  if(!match.Success||p.ExitCode!=0)throw new IOException("Cannot determine Java version. Select a valid Java executable in Settings.");
  var major=int.Parse(match.Groups["major"].Value);if(major==1)major=int.Parse(match.Groups["minor"].Value);
  if(major!=expected)throw new InvalidOperationException($"This map requires Java {expected}, but the selected runtime is Java {major}. Clear the Java override or select Java {expected}.");
 }
 public async Task<int> Launch(InstallManifest manifest,LauncherSettings settings,bool offline,IProgress<WorkProgress>? progress,CancellationToken ct){
  CheckPlatform(manifest.Minecraft);var launcher=Launcher(manifest.GameDirectory,true);
  // A prepared instance is launched directly: offline play must never invoke an installer.
  var session=await accounts.Session(settings,offline,ct);
  using(var http=new HttpClient()){await new FriendsMods(paths,new Downloader(http)).Apply(manifest.GameDirectory,manifest.Minecraft,manifest.Forge,settings,offline,progress,ct);}
  var java=string.IsNullOrWhiteSpace(settings.JavaOverride)?launcher.GetJavaPath(await launcher.GetVersionAsync(manifest.Version,ct)):settings.JavaOverride;
  if(string.IsNullOrWhiteSpace(java))throw new FileNotFoundException("Required Java runtime is missing. Repair the game files while online.");
  await ValidateJava(java,manifest.JavaMajor,ct);
  await GamePerformance.Apply(manifest.GameDirectory,manifest.Minecraft,settings.OptimizeGame,ct);
  var options=new MLaunchOption{Session=session,MaximumRamMb=GamePerformance.EffectiveRam(settings.RamMb,GC.GetGCMemoryInfo().TotalAvailableMemoryBytes),MinimumRamMb=512,ScreenWidth=settings.Width,ScreenHeight=settings.Height,JavaPath=java,GameLauncherName="LubcubsLauncher",GameLauncherVersion=AppVersion.Value};
  using var process=await launcher.BuildProcessAsync(manifest.Version,options,ct);
  process.StartInfo.UseShellExecute=false;process.StartInfo.RedirectStandardOutput=true;process.StartInfo.RedirectStandardError=true;
  process.OutputDataReceived+=(_,e)=>{if(e.Data!=null)log.Write(e.Data);};process.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)log.Write(e.Data);};
  log.Protect(session.AccessToken);ct.ThrowIfCancellationRequested();
  process.Start();progress?.Report(new("Playing",1,"Minecraft is open • Select your map in Singleplayer"));process.BeginOutputReadLine();process.BeginErrorReadLine();await process.WaitForExitAsync();process.WaitForExit();
  log.Write($"Game exited with code {process.ExitCode}");return process.ExitCode;
 }
}
