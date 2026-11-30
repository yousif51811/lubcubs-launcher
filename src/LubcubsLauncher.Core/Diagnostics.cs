using System.Text.RegularExpressions;
namespace LubcubsLauncher.Core;
public sealed class DiagnosticLog(AppPaths paths){
 readonly object gate=new();readonly List<string> secrets=[];
 public void Protect(string? value){if(!string.IsNullOrEmpty(value)&&value.Length>3)lock(gate)secrets.Add(value);}
 public static string Redact(string text){
  text=Regex.Replace(text,@"(?i)((?:access[_-]?token|refresh[_-]?token|authorization|identityToken|client_secret|authurl)[\s\""':=]+)(?:Bearer\s+)?[^\s,\""}]+","$1[REDACTED]");
  text=Regex.Replace(text,@"https://(?:[A-Za-z0-9-]+\.)?tailscale\.com/(?:a|admin/invite)/[^\s\""<>]+","[REDACTED TAILSCALE LINK]",RegexOptions.IgnoreCase);
  text=Regex.Replace(text,@"tskey-[A-Za-z0-9_-]+","[REDACTED TAILSCALE KEY]");
  return Regex.Replace(text,@"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+","[REDACTED JWT]");
 }
 public void Write(string text){lock(gate){foreach(var s in secrets)text=text.Replace(s,"[REDACTED]");Directory.CreateDirectory(paths.Logs);File.AppendAllText(Path.Combine(paths.Logs,"launcher.log"),$"{DateTime.UtcNow:O} {Redact(text)}\n");}}
 public string Export(){var dest=Path.Combine(paths.Logs,$"diagnostics-{DateTime.Now:yyyyMMdd-HHmmss}.txt");var source=Path.Combine(paths.Logs,"launcher.log");File.WriteAllText(dest,$"Lubcubs Launcher • {Platform.Id}\n"+Redact(File.Exists(source)?File.ReadAllText(source):"No logs yet."));return dest;}
}
