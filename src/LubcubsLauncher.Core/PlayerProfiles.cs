using System.Text.RegularExpressions;
namespace LubcubsLauncher.Core;
public static class PlayerProfiles
{
 public static bool ValidName(string? name)=>name!=null&&Regex.IsMatch(name,@"\A[A-Za-z0-9_]{1,16}\z");
 public static async Task<LauncherSettings> SaveLocal(LauncherSettings current,string? name,string settingsPath,CancellationToken ct=default)
 {
  name=name?.Trim();if(!ValidName(name))throw new InvalidDataException("Use 1–16 letters, numbers or underscores. Spaces aren’t supported.");
  var next=current.Copy();next.Profile=new(name!);next.PlayerChosen=true;
  await JsonStore.Write(settingsPath,next,ct);return next;
 }
}
