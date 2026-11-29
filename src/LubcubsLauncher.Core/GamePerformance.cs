namespace LubcubsLauncher.Core;

/// <summary>Conservative first-run graphics defaults; never touches saves, mods or resource packs.</summary>
public static class GamePerformance
{
 public static int EffectiveRam(int requested,long memoryBytes)
 {
  var limit=(int)Math.Min(65536,Math.Max(1024,memoryBytes/1048576-2048));
  return Math.Clamp(requested,1024,limit);
 }
 public static async Task Apply(string game,string minecraft,bool enabled,CancellationToken ct=default,bool force=false)
 {
  var marker=Path.Combine(game,"lubcubs-performance.json");
  if(!enabled||(!force&&File.Exists(marker)))return;
  Directory.CreateDirectory(game);var path=Path.Combine(game,"options.txt");
  var lines=File.Exists(path)?(await File.ReadAllLinesAsync(path,ct)).ToList():[];
  if(File.Exists(path)&&!File.Exists(path+".before-lubcubs"))File.Copy(path,path+".before-lubcubs");
  var values=new Dictionary<string,string>{["renderDistance"]="6",["maxFps"]="120",["fancyGraphics"]="false",["renderClouds"]="false",["entityShadows"]="false",["particles"]="1",["mipmapLevels"]="2",["ao"]="1"};
  if(Version.Parse(minecraft)>=new Version(1,16))values["graphicsMode"]="0";
  foreach(var (key,value) in values){lines.RemoveAll(line=>line.StartsWith(key+":",StringComparison.Ordinal));lines.Add(key+":"+value);}
  var temp=path+".lubcubs.tmp";
  try{await File.WriteAllLinesAsync(temp,lines,ct);File.Move(temp,path,true);}finally{if(File.Exists(temp))File.Delete(temp);}
  await JsonStore.Write(marker,new{revision=1,minecraft,appliedAt=DateTime.UtcNow},ct);
 }
}
