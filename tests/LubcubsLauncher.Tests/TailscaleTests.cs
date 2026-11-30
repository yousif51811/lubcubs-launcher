using System.Net;
using LubcubsLauncher.Core;
namespace LubcubsLauncher.Tests;
public sealed class TailscaleTests
{
 const string StatusJson="""
 {"BackendState":"Running","AuthURL":"https://login.tailscale.com/a/sample","Self":{"HostName":"Host-PC","OS":"linux","TailscaleIPs":["fd7a:115c:a1e0::1","100.101.1.2"],"Online":true},"Peer":{"a":{"HostName":"Offline-PC","OS":"windows","TailscaleIPs":["100.101.1.3"],"Online":false},"b":{"HostName":"Friend-PC","OS":"macOS","TailscaleIPs":["100.101.1.4"],"Online":true,"Active":true,"CurAddr":"192.0.2.1:1234"}}}
 """;
 [Fact]public void ParsesConnectedDevicesWithoutInventingReachability(){var s=TailscaleService.Parse(StatusJson);Assert.True(s.Connected);Assert.Equal("100.101.1.2",s.Self!.Address);Assert.Equal("Friend-PC",s.Devices[0].Name);Assert.Equal("Direct",s.Devices[0].Connection);Assert.False(s.Devices[1].Online);Assert.Empty(s.Devices[1].Connection);}
 [Theory][InlineData("NeedsLogin")][InlineData("Stopped")][InlineData("NeedsMachineAuth")][InlineData("Starting")]public void ParsesIncompleteStates(string state){var s=TailscaleService.Parse("{\"BackendState\":\""+state+"\",\"Peer\":null,\"Self\":null}");Assert.False(s.Connected);Assert.Empty(s.Devices);Assert.NotEmpty(s.Message);}
 [Theory][InlineData("https://login.tailscale.com/a/abc",true)][InlineData("https://login.tailscale.com/admin/invite/claim?token=abc",true)][InlineData("https://tailscale.com/download",true)][InlineData("http://login.tailscale.com/a/abc",false)][InlineData("https://login.tailscale.com.evil.test/a/abc",false)][InlineData("https://evil.test/a/abc",false)][InlineData("https://user@tailscale.com/a/abc",false)][InlineData("https://tailscale.com:444/a/abc",false)][InlineData("file:///tmp/setup",false)]public void OnlyOpensOfficialHttpsLinks(string url,bool allowed)=>Assert.Equal(allowed,TailscaleService.TrustedLink(url));
 [Fact]public void ExtractsOnlyTrustedSignInLinks(){Assert.Equal("https://login.tailscale.com/a/abc123",TailscaleService.LoginLink("  \"AuthURL\": \"https://login.tailscale.com/a/abc123\","));Assert.Null(TailscaleService.LoginLink("https://evil.test/a/abc123"));}
 [Theory][InlineData("100.101.1.2","25565","100.101.1.2:25565")][InlineData("fd7a:115c:a1e0::1","12345","[fd7a:115c:a1e0::1]:12345")]public void BuildsDirectConnectAddresses(string ip,string port,string expected)=>Assert.Equal(expected,TailscaleService.JoinAddress(ip,port));
 [Theory][InlineData("","25565")][InlineData("100.101.1.2","")][InlineData("100.101.1.2","65536")][InlineData("100.101.1.2","0")]public void RequiresValidHostAndPort(string ip,string port)=>Assert.Throws<InvalidDataException>(()=>TailscaleService.JoinAddress(ip,port));
 [Fact]public void SelectsOfficialInstallerNamesAndRejectsTraversal(){const string metadata="""{"Exes":["tailscale-setup-1.2.3.exe","tailscale-setup-full-1.2.3.exe"],"MacZips":{"universal-package":"Tailscale-1.2.3-macos.pkg"}}""";Assert.Equal("tailscale-setup-full-1.2.3.exe",TailscaleService.InstallerFilename(metadata,false));Assert.Equal("Tailscale-1.2.3-macos.pkg",TailscaleService.InstallerFilename(metadata,true));Assert.Throws<InvalidDataException>(()=>TailscaleService.InstallerFilename("""{"MacZips":{"universal-package":"../../evil.pkg"}}""",true));}
 [Fact]public async Task ReadsStatusWithoutMutatingTheNetwork(){using var http=new HttpClient();var commands=new Commands{Response=new(0,StatusJson,"")};var s=await new TailscaleService(new(),http,commands).Status(default);Assert.True(s.Connected);Assert.Single(commands.Calls);Assert.Equal(new[]{"status","--json"},commands.Calls[0]);Assert.Empty(commands.Privileged);commands.Path=null;Assert.False((await new TailscaleService(new(),http,commands).Status(default)).Installed);}
 [Fact]public async Task UnavailableServiceIsReportedWithoutDumpingPrivateErrors(){using var http=new HttpClient();var commands=new Commands{Response=new(1,"","private details")};var s=await new TailscaleService(new(),http,commands).Status(default);Assert.Equal("Unavailable",s.State);Assert.DoesNotContain("private",s.Message);}
 [Fact]public async Task ConnectStreamsSignInAndKeepsExistingPreferences(){using var http=new HttpClient();var commands=new Commands{Response=new(0,"{\"BackendState\":\"NeedsLogin\"}",""),AuthOutput="{\"AuthURL\":\"https://login.tailscale.com/a/abc\"}"};var urls=new List<string>();await new TailscaleService(new(),http,commands).Connect(urls.Add,default);Assert.Single(urls);Assert.Equal(new[]{"up","--json","--timeout=120s"},commands.Calls[1]);Assert.DoesNotContain(commands.Calls.SelectMany(c=>c),c=>c.Contains("reset")||c.Contains("force-reauth")||c.Contains("auth-key"));}
 [Fact]public async Task DisconnectUsesOnlyDown(){using var http=new HttpClient();var commands=new Commands();await new TailscaleService(new(),http,commands).Disconnect(default);Assert.Equal(new[]{"down"},Assert.Single(commands.Calls));}
 [Fact]public async Task ExistingInstallationNeverDownloadsOrReinstalls(){using var http=new HttpClient(new NeverHttp());var commands=new Commands();await new TailscaleService(new(),http,commands).Install(null,default);Assert.Empty(commands.Calls);Assert.Empty(commands.Privileged);}
 [Fact]public void DiagnosticsRedactTailscaleSignInAndKeys(){var s=DiagnosticLog.Redact("Visit https://login.tailscale.com/a/abcsecret and use tskey-auth-secret-value");Assert.DoesNotContain("abcsecret",s);Assert.DoesNotContain("tskey-auth-secret",s);}
 [Fact]public async Task MissingInstallationAndBrokenServiceHaveActionableStates(){using var http=new HttpClient(new NeverHttp());var commands=new Commands{Path=null};var service=new TailscaleService(new(),http,commands);Assert.Equal("NotInstalled",(await service.Status(default)).State);Assert.Empty(commands.Calls);commands.Path="/fake/tailscale";commands.Response=new(1,"not JSON","private diagnostic text");var status=await service.Status(default);Assert.Equal("Unavailable",status.State);Assert.DoesNotContain("private diagnostic",status.Message);}
 [Fact]public async Task InstallerUsesVendorHttpsAndNativeSetupWithoutExecutingTestPayload(){
  var root=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"lubcubs-ts-installer-"+Guid.NewGuid().ToString("N"));
  try{using var http=new HttpClient(new InstallerHttp());var commands=new Commands{Path=null};await new TailscaleService(new(root),http,commands).Install(null,default);
   if(OperatingSystem.IsMacOS())Assert.Equal(new[]{"-W",System.IO.Path.Combine(root,"cache","tailscale","Tailscale-1.2.3-macos.pkg")},Assert.Single(commands.Calls));
   else Assert.Single(commands.Privileged);
  }finally{if(Directory.Exists(root))Directory.Delete(root,true);}
 }
 sealed class InstallerHttp:HttpMessageHandler{
  static readonly byte[] Payload=System.Text.Encoding.UTF8.GetBytes("Test installer bytes; never executed");
  protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct){Assert.Equal("https",r.RequestUri!.Scheme);Assert.Contains(r.RequestUri.Host,new[]{"tailscale.com","pkgs.tailscale.com"});
   var text=r.RequestUri.AbsolutePath.EndsWith("install.sh")?"#!/bin/sh\n# Test fixture only\n":r.RequestUri.Query.Contains("mode=json")?"{\"Exes\":[\"tailscale-setup-full-1.2.3.exe\"],\"MacZips\":{\"universal-package\":\"Tailscale-1.2.3-macos.pkg\"}}":r.RequestUri.AbsolutePath.EndsWith(".sha256")?Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Payload)):null;
   return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=text!=null?new StringContent(text):new ByteArrayContent(Payload)});
  }
 }
 sealed class NeverHttp:HttpMessageHandler{protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r,CancellationToken ct)=>throw new Exception("No HTTP request expected");}
 sealed class Commands:ITailscaleCommands
 {
  public string? Path="/fake/tailscale";public CommandResult Response=new(0,"","");public string? AuthOutput;public List<string[]> Calls=[];public List<string[]> Privileged=[];
  public string? FindCli()=>Path;
  public Task<CommandResult> Run(string executable,IReadOnlyList<string> args,TimeSpan timeout,CancellationToken ct,Action<string>? output=null){ct.ThrowIfCancellationRequested();Calls.Add(args.ToArray());if(args[0]=="up"){if(AuthOutput!=null){output?.Invoke(AuthOutput);output?.Invoke(AuthOutput);}return Task.FromResult(new CommandResult(0,"",""));}return Task.FromResult(Response);}
  public Task Elevated(string executable,IReadOnlyList<string> args,CancellationToken ct){Privileged.Add(args.ToArray());return Task.CompletedTask;}
 }
}
