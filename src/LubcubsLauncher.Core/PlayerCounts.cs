namespace LubcubsLauncher.Core;

public enum PlayerCountSupport { Unknown, Documented, Unsupported }
public sealed record MapPlayers
{
 public int[] DocumentedCounts {get;init;}=[];
 public int? MaximumPlayers {get;init;}
 public string Note {get;init;}="";
 public string SourceUrl {get;init;}="";
 public PlayerCountSupport For(int players)=>DocumentedCounts.Contains(players)?PlayerCountSupport.Documented:MaximumPlayers is {} max&&players>max?PlayerCountSupport.Unsupported:PlayerCountSupport.Unknown;
 public string Label=>string.Join(", ",DocumentedCounts.Order())+" players documented"+(MaximumPlayers is {} max?$" · max {max}":" · other counts unknown");
}
public static class PlayerCounts
{
 // 0 = all listings; -1 = maps with no documented counts; positive = exact party size.
 public static bool Matches(MapPresentation? map,int partySize,bool includeUnknown=false)
 {
  if(partySize==0)return true;
  if(map?.IsResourcePack==true)return false;
  if(partySize==-1)return map?.Players==null;
  if(partySize<1)return false;
  var support=map?.Players?.For(partySize)??PlayerCountSupport.Unknown;
  return support==PlayerCountSupport.Documented||includeUnknown&&support==PlayerCountSupport.Unknown;
 }
 public static string Label(MapPresentation? map)=>map?.IsResourcePack==true?"Companion resource pack":map?.Players?.Label??"Player count unknown";
}
