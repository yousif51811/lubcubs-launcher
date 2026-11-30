using System.Diagnostics;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace LubcubsLauncher.Core;

public record TailscaleDevice(string Name,string OS,string Address,bool Online,bool IsSelf=false,string Connection="");
public record TailscaleStatus(bool Installed,string State,string Message,TailscaleDevice? Self=null,IReadOnlyList<TailscaleDevice>? Peers=null,string? AuthUrl=null)
{
 public bool Connected=>State=="Running";
 public IReadOnlyList<TailscaleDevice> Devices=>Peers??[];
}
public interface ITailscaleService
{
 Task<TailscaleStatus> Status(CancellationToken ct);
 Task Install(IProgress<string>? progress,CancellationToken ct);
 Task Start(CancellationToken ct);
 Task Connect(Action<string> loginUrl,CancellationToken ct);
 Task Disconnect(CancellationToken ct);
}
public record CommandResult(int Code,string Output,string Error);
public interface ITailscaleCommands
{
 string? FindCli();
 Task<CommandResult> Run(string executable,IReadOnlyList<string> arguments,TimeSpan timeout,CancellationToken ct,Action<string>? output=null);
 Task Elevated(string executable,IReadOnlyList<string> arguments,CancellationToken ct);
}
public sealed class TailscaleCommands:ITailscaleCommands
{
 public async Task<CommandResult> Run(string executable,IReadOnlyList<string> arguments,TimeSpan timeout,CancellationToken ct,Action<string>? output=null){
  var start=new ProcessStartInfo(executable){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};foreach(var a in arguments)start.ArgumentList.Add(a);if(Path.GetFileName(executable).Equals("Tailscale",StringComparison.OrdinalIgnoreCase)||Path.GetFileName(executable).Equals("tailscale.exe",StringComparison.OrdinalIgnoreCase))start.Environment["TAILSCALE_BE_CLI"]="1";
  using var process=Process.Start(start)??throw new IOException("Could not start Tailscale.");using var deadline=CancellationTokenSource.CreateLinkedTokenSource(ct);deadline.CancelAfter(timeout);
  using var cancel=deadline.Token.Register(()=>{try{if(!process.HasExited)process.Kill(true);}catch(InvalidOperationException){}});
  async Task<string> Read(StreamReader reader){var text=new System.Text.StringBuilder();while(await reader.ReadLineAsync(deadline.Token) is {} line){text.AppendLine(line);output?.Invoke(line);}return text.ToString();}
  var stdout=Read(process.StandardOutput);var stderr=Read(process.StandardError);
  try{await process.WaitForExitAsync(deadline.Token);return new(process.ExitCode,await stdout,await stderr);}catch(OperationCanceledException)when(!ct.IsCancellationRequested){throw new IOException("Tailscale timed out. Finish its setup or sign-in and refresh.");}finally{try{await Task.WhenAll(stdout,stderr);}catch(OperationCanceledException){}}
 }
 public async Task Elevated(string executable,IReadOnlyList<string> arguments,CancellationToken ct){
  ProcessStartInfo start;
  if(OperatingSystem.IsWindows())start=new(executable){UseShellExecute=true,Verb="runas"};
  else{if(!File.Exists("/usr/bin/pkexec"))throw new IOException("Automatic setup needs a graphical administrator prompt (pkexec). Install Tailscale from tailscale.com/download, then refresh.");start=new("/usr/bin/pkexec"){UseShellExecute=false};start.ArgumentList.Add(executable);}
  foreach(var a in arguments)start.ArgumentList.Add(a);
  try{using var process=Process.Start(start)??throw new IOException("Could not start system setup.");await process.WaitForExitAsync(ct);if(process.ExitCode!=0&&process.ExitCode!=3010)throw new IOException("System setup was cancelled or failed. Finish installation in the official Tailscale app, then refresh.");}
  catch(System.ComponentModel.Win32Exception){throw new IOException("The administrator prompt was cancelled or could not open.");}
 }

 public string? FindCli(){
  var name=OperatingSystem.IsWindows()?"tailscale.exe":"tailscale";
  var known=OperatingSystem.IsWindows()?new[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Tailscale","tailscale.exe")}:
   OperatingSystem.IsMacOS()?new[]{"/Applications/Tailscale.app/Contents/MacOS/Tailscale","/usr/local/bin/tailscale","/opt/homebrew/bin/tailscale"}:new[]{"/usr/bin/tailscale","/usr/local/bin/tailscale","/bin/tailscale"};
  return known.Concat((Environment.GetEnvironmentVariable("PATH")??"").Split(Path.PathSeparator,StringSplitOptions.RemoveEmptyEntries).Where(Path.IsPathFullyQualified).Select(p=>Path.Combine(p,name))).FirstOrDefault(File.Exists);
 }
}
public sealed class TailscaleService(AppPaths paths,HttpClient http,ITailscaleCommands? commandRunner=null):ITailscaleService
{
 readonly ITailscaleCommands commands=commandRunner??new TailscaleCommands();
 public static bool TrustedLink(string? value)=>Uri.TryCreate(value,UriKind.Absolute,out var u)&&u.Scheme=="https"&&u.Port==443&&u.UserInfo.Length==0&&(u.Host=="tailscale.com"||u.Host.EndsWith(".tailscale.com",StringComparison.OrdinalIgnoreCase));
 public static string? LoginLink(string value){var match=Regex.Match(value,@"https://[A-Za-z0-9.-]+/a/[A-Za-z0-9_-]+");return match.Success&&TrustedLink(match.Value)?match.Value:null;}
 public static string JoinAddress(string address,string port){if(!IPAddress.TryParse(address,out var ip)||!int.TryParse(port,out var number)||number is <1 or >65535)throw new InvalidDataException("Enter the LAN port shown in Minecraft chat (1–65535).");return ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetworkV6?$"[{ip}]:{number}":$"{ip}:{number}";}
 static string String(JsonElement e,string key)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
 static bool Boolean(JsonElement e,string key)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.True;
 static TailscaleDevice Device(JsonElement e,bool self=false){
  var ips=e.TryGetProperty("TailscaleIPs",out var list)&&list.ValueKind==JsonValueKind.Array?list.EnumerateArray().Where(x=>x.ValueKind==JsonValueKind.String).Select(x=>x.GetString()!).Where(x=>IPAddress.TryParse(x,out _)).ToArray():[];
  var address=ips.FirstOrDefault(x=>!x.Contains(':'))??ips.FirstOrDefault()??"";
  var name=String(e,"HostName");if(name.Length==0)name=String(e,"DNSName").TrimEnd('.');
  var connection=Boolean(e,"Active")?(String(e,"CurAddr").Length>0?"Direct":String(e,"Relay").Length>0?"Relayed":""):"";
  return new(name,String(e,"OS"),address,Boolean(e,"Online"),self,connection);
 }
 public static TailscaleStatus Parse(string json){
  using var document=JsonDocument.Parse(json);var root=document.RootElement;var state=String(root,"BackendState");if(state.Length==0)throw new InvalidDataException("Tailscale returned an unrecognized status. Update Tailscale and refresh.");
  var peers=root.TryGetProperty("Peer",out var p)&&p.ValueKind==JsonValueKind.Object?p.EnumerateObject().Where(x=>x.Value.ValueKind==JsonValueKind.Object).Select(x=>Device(x.Value)).OrderByDescending(x=>x.Online).ThenBy(x=>x.Name).ToArray():[];
  var self=root.TryGetProperty("Self",out var s)&&s.ValueKind==JsonValueKind.Object?Device(s,true):null;
  var message=state switch{"Running"=>"Connected to Tailscale","NeedsLogin"=>"Sign in to connect this computer","NeedsMachineAuth"=>"Approve this device in the Tailscale admin console","Stopped"=>"Installed • disconnected","Starting"=>"Starting Tailscale…",_=>"Tailscale needs attention: "+state};
  var auth=String(root,"AuthURL");return new(true,state,message,self,peers,TrustedLink(auth)?auth:null);
 }
 public async Task<TailscaleStatus> Status(CancellationToken ct){
  var cli=commands.FindCli();if(cli==null)return new(false,"NotInstalled","Install Tailscale to connect with friends.");
  try{var result=await commands.Run(cli,["status","--json"],TimeSpan.FromSeconds(8),ct);try{return Parse(result.Output);}catch(Exception e)when(e is JsonException or InvalidDataException){return new(true,"Unavailable","Tailscale is installed, but its service is unavailable. Select Start Tailscale or finish setup in its app.");}}
  catch(Exception e)when(e is IOException or System.ComponentModel.Win32Exception){return new(true,"Unavailable","Cannot reach Tailscale. Start its service/app, then refresh.");}
 }
 string Cli()=>commands.FindCli()??throw new IOException("Install Tailscale first.");
 public async Task Start(CancellationToken ct){
  if(OperatingSystem.IsMacOS()){var r=await commands.Run("/usr/bin/open",["-a","Tailscale"],TimeSpan.FromSeconds(15),ct);if(r.Code!=0)throw new IOException("Open the Tailscale app and approve its VPN configuration.");}
  else if(OperatingSystem.IsWindows())await commands.Elevated(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System),"WindowsPowerShell","v1.0","powershell.exe"),["-NoProfile","-NonInteractive","-Command","$ErrorActionPreference='Stop'; Start-Service -Name Tailscale"],ct);
  else await commands.Elevated("/usr/bin/systemctl",["start","tailscaled"],ct);
 }
 public async Task Connect(Action<string> loginUrl,CancellationToken ct){
  var state=await Status(ct);if(!state.Installed)throw new IOException("Install Tailscale first.");if(state.State=="Unavailable"){await Start(ct);await Task.Delay(1000,ct);}
  string? last=null;void Output(string line){var url=LoginLink(line);if(url!=null&&url!=last){last=url;loginUrl(url);}}
  var result=await commands.Run(Cli(),["up","--json","--timeout=120s"],TimeSpan.FromSeconds(130),ct,Output);
  if(result.Code!=0&&OperatingSystem.IsLinux()&&(result.Error.Contains("Access denied",StringComparison.OrdinalIgnoreCase)||result.Error.Contains("permission",StringComparison.OrdinalIgnoreCase))){
   // Give this OS user permission to operate Tailscale without keeping the launcher elevated.
   await commands.Elevated(Cli(),["set","--operator="+Environment.UserName],ct);
   result=await commands.Run(Cli(),["up","--json","--timeout=120s"],TimeSpan.FromSeconds(130),ct,Output);
  }
  if(result.Code!=0)throw new IOException("Tailscale did not connect. Finish browser/device approval and refresh, or open the Tailscale app. Existing network settings were not reset.");
 }
 public async Task Disconnect(CancellationToken ct){
  var r=await commands.Run(Cli(),["down"],TimeSpan.FromSeconds(15),ct);
  if(r.Code!=0&&OperatingSystem.IsLinux()&&(r.Error.Contains("Access denied",StringComparison.OrdinalIgnoreCase)||r.Error.Contains("permission",StringComparison.OrdinalIgnoreCase))){await commands.Elevated(Cli(),["set","--operator="+Environment.UserName],ct);r=await commands.Run(Cli(),["down"],TimeSpan.FromSeconds(15),ct);}
  if(r.Code!=0)throw new IOException("Could not disconnect. Open the Tailscale app to disconnect this computer.");
 }
 public static string InstallerFilename(string json,bool mac){using var doc=JsonDocument.Parse(json);var root=doc.RootElement;var name=mac?root.GetProperty("MacZips").GetProperty("universal-package").GetString():root.GetProperty("Exes").EnumerateArray().Select(x=>x.GetString()).FirstOrDefault(x=>x?.StartsWith("tailscale-setup-full-",StringComparison.Ordinal)==true);if(name==null||!Regex.IsMatch(name,@"\A[A-Za-z0-9._+-]+\z")||!name.EndsWith(mac?".pkg":".exe",StringComparison.Ordinal))throw new InvalidDataException("Unrecognized Tailscale installer metadata. Use the official download page.");return name;}
 public async Task Install(IProgress<string>? progress,CancellationToken ct){
  if(commands.FindCli()!=null){progress?.Report("Tailscale is already installed.");return;}
  var folder=Path.Combine(paths.Cache,"tailscale");Directory.CreateDirectory(folder);
  progress?.Report("Downloading the official Tailscale installer…");
  if(OperatingSystem.IsLinux()){
   var script=Path.Combine(folder,"install.sh");var text=await http.GetStringAsync("https://tailscale.com/install.sh",ct);if(!text.StartsWith("#!/bin/sh",StringComparison.Ordinal))throw new InvalidDataException("Unrecognized Tailscale installation script.");await File.WriteAllTextAsync(script,text,ct);
   progress?.Report("Approve the system administrator prompt to install Tailscale.");await commands.Elevated("/bin/sh",[script],ct);
  }else{
   var mac=OperatingSystem.IsMacOS();var metadata=await http.GetStringAsync("https://pkgs.tailscale.com/stable/?mode=json",ct);var filename=InstallerFilename(metadata,mac);var url="https://pkgs.tailscale.com/stable/"+filename;var hash=(await http.GetStringAsync(url+".sha256",ct)).Trim();if(!Regex.IsMatch(hash,@"\A[0-9a-fA-F]{64}\z"))throw new InvalidDataException("Invalid installer checksum.");
   var installer=Path.Combine(folder,filename);await new Downloader(http).Download(new Uri(url),installer,hash,null,ct);
   progress?.Report("Complete the official installer and approve the system prompts.");
   if(mac){var r=await commands.Run("/usr/bin/open",["-W",installer],TimeSpan.FromMinutes(10),ct);if(r.Code!=0)throw new IOException("Could not open the macOS installer.");}
   else await commands.Elevated(installer,["/install","/norestart"],ct);
  }
  progress?.Report("Installation finished. Complete any Tailscale VPN prompts, then connect.");
 }
}
