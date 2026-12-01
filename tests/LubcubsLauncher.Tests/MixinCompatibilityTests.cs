using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using LubcubsLauncher.Core;
namespace LubcubsLauncher.Tests;

public sealed class MixinCompatibilityTests:IDisposable {
 readonly string root=Path.Combine(Path.GetTempPath(),"lubcubs-mixin-"+Guid.NewGuid().ToString("N"));
 string Game=>Path.Combine(root,"game with spaces");
 string Mods=>Path.Combine(Game,"mods");
 public MixinCompatibilityTests()=>Directory.CreateDirectory(Mods);
 public void Dispose()=>Directory.Delete(root,true);
 static byte[] Jar(string entry){using var data=new MemoryStream();using(var zip=new ZipArchive(data,ZipArchiveMode.Create,true)){using var s=new StreamWriter(zip.CreateEntry(entry).Open());s.Write("fixture");}return data.ToArray();}
 static FriendsMod Spec(string id,string prefix,byte[] bytes)=>new(id,id,id+".jar","https://example.test/"+id,Convert.ToHexString(SHA256.HashData(bytes)),prefix,"https://example.test/source");
 sealed class Handler(Func<HttpRequestMessage,HttpResponseMessage> handle):HttpMessageHandler {protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct)=>Task.FromResult(handle(r));}
 [Fact]public async Task ModernMixinPrecedesOldShadedCopiesAndSurvivesOfflineRelaunch(){
  var old=Jar("org/spongepowered/asm/launch/MixinTweaker.class");
  await File.WriteAllBytesAsync(Path.Combine(Mods,"CubicChunks.jar"),old);
  Directory.CreateDirectory(Path.Combine(Mods,"1.12.2"));
  await File.WriteAllBytesAsync(Path.Combine(Mods,"1.12.2","MalisisCore.jar"),old);
  var save=Path.Combine(Game,"saves","world","level.dat");Directory.CreateDirectory(Path.GetDirectoryName(save)!);await File.WriteAllTextAsync(save,"my world");
  var provider=Jar("zone/rong/mixinbooter/MixinBooterPlugin.class");var voice=Jar("de/maxhenkel/voicechat/Voicechat.class");
  var mixin=Spec("mixin","zone/rong/mixinbooter/",provider);var chat=Spec("voice","de/maxhenkel/voicechat/",voice);
  var requests=new List<string>();using var http=new HttpClient(new Handler(r=>{requests.Add(r.RequestUri!.AbsolutePath);return new(HttpStatusCode.OK){Content=new ByteArrayContent(r.RequestUri.AbsolutePath=="/mixin"?provider:voice)};}));
  var service=new FriendsMods(new(root),new(http),[mixin,chat]);var settings=new LauncherSettings();
  await service.Apply(Game,"1.12.2","14.23.5.2814",settings,false,null,default);
  Assert.Equal(new[]{"/mixin","/voice"},requests);
  var target=Path.Combine(Mods,FriendsMods.ManagedFilename(mixin));
  Assert.Equal(target,Directory.GetFiles(Mods,"*.jar").OrderBy(Path.GetFileName,StringComparer.OrdinalIgnoreCase).First());
  File.Delete(target);await service.Apply(Game,"1.12.2","14.23.5.2814",settings,true,null,default);
  Assert.Equal(2,requests.Count);Assert.Equal(provider,await File.ReadAllBytesAsync(target));
  settings.VoiceChat=false;await service.Apply(Game,"1.12.2","14.23.5.2814",settings,true,null,default);
  Assert.False(File.Exists(target));Assert.False(File.Exists(Path.Combine(Mods,FriendsMods.ManagedFilename(chat))));
  Assert.Equal(old,await File.ReadAllBytesAsync(Path.Combine(Mods,"CubicChunks.jar")));Assert.Equal(old,await File.ReadAllBytesAsync(Path.Combine(Mods,"1.12.2","MalisisCore.jar")));Assert.Equal("my world",await File.ReadAllTextAsync(save));
 }
 [Theory][InlineData(true,false)][InlineData(false,true)]public async Task BothMixinConsumersAcquireCompatibilityRuntime(bool voice,bool hosting){
  var bytes=Jar("zone/rong/mixinbooter/MixinBooterPlugin.class");var spec=Spec("mixin","zone/rong/mixinbooter/",bytes);int requests=0;
  using var http=new HttpClient(new Handler(_=>{requests++;return new(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)};}));
  await new FriendsMods(new(root),new(http),[spec]).Apply(Game,"1.12.2","forge",new(){VoiceChat=voice,InternetHosting=hosting},false,null,default);
  Assert.Equal(1,requests);Assert.True(File.Exists(Path.Combine(Mods,FriendsMods.ManagedFilename(spec))));
 }
 [Fact]public async Task NoMixinConsumerNeedsNoRuntimeDownload(){
  using var http=new HttpClient(new Handler(_=>throw new Exception("No requests expected")));
  await new FriendsMods(new(root),new(http),[FriendsMods.Catalog.Single(m=>m.Id=="mixin")]).Apply(Game,"1.12.2","forge",new(){VoiceChat=false,InternetHosting=false},true,null,default);
  Assert.Empty(Directory.GetFiles(Mods));
 }
 [Fact]public async Task MissingOfflineRuntimeExplainsRecoveryAndModifiedRuntimeIsKept(){
  var spec=FriendsMods.Catalog.Single(m=>m.Id=="mixin");using var http=new HttpClient(new Handler(_=>throw new Exception("No requests expected")));
  var service=new FriendsMods(new(root),new(http),[spec]);
  var error=await Assert.ThrowsAsync<IOException>(()=>service.Apply(Game,"1.12.2","forge",new(),true,null,default));Assert.Contains("MixinBooter",error.Message);Assert.Contains("online once",error.Message);
  var target=Path.Combine(Mods,FriendsMods.ManagedFilename(spec));await File.WriteAllTextAsync(target,"changed by user");
  error=await Assert.ThrowsAsync<IOException>(()=>service.Apply(Game,"1.12.2","forge",new(),false,null,default));Assert.Contains("modified",error.Message);Assert.Equal("changed by user",await File.ReadAllTextAsync(target));
 }
 [Fact]public async Task UserOwnedVoiceModStillRetainsItsRuntimeWhenToggleIsOff(){
  var bytes=Jar("zone/rong/mixinbooter/MixinBooterPlugin.class");var spec=Spec("mixin","zone/rong/mixinbooter/",bytes);var voice=Spec("voice","de/maxhenkel/voicechat/",Jar("de/maxhenkel/voicechat/Voicechat.class"));
  var user=Path.Combine(Mods,"my-voice.jar");await File.WriteAllBytesAsync(user,Jar("de/maxhenkel/voicechat/Voicechat.class"));
  using var http=new HttpClient(new Handler(_=>new(HttpStatusCode.OK){Content=new ByteArrayContent(bytes)}));
  await new FriendsMods(new(root),new(http),[spec,voice]).Apply(Game,"1.12.2","forge",new(){VoiceChat=false},false,null,default);
  Assert.True(File.Exists(Path.Combine(Mods,FriendsMods.ManagedFilename(spec))));Assert.True(File.Exists(user));Assert.False(File.Exists(Path.Combine(Mods,FriendsMods.ManagedFilename(voice))));
 }
 [Fact]public async Task UserProvidedRuntimeIsNotDuplicatedOrRemoved(){
  var spec=FriendsMods.Catalog.Single(m=>m.Id=="mixin");var path=Path.Combine(Mods,"my-mixinbooter.jar");var original=Jar("zone/rong/mixinbooter/MixinBooterPlugin.class");await File.WriteAllBytesAsync(path,original);
  using var http=new HttpClient(new Handler(_=>throw new Exception("No requests expected")));var service=new FriendsMods(new(root),new(http),[spec]);
  await service.Apply(Game,"1.12.2","forge",new(),true,null,default);await service.Apply(Game,"1.12.2","forge",new(){VoiceChat=false},true,null,default);
  Assert.Single(Directory.GetFiles(Mods));Assert.Equal(original,await File.ReadAllBytesAsync(path));
 }
}
