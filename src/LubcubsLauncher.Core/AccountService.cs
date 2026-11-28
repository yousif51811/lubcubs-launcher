using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.Auth.Microsoft.Sessions;
using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Extensions.Msal;
using XboxAuthNet.Game.Accounts;
using XboxAuthNet.Game.Msal;
namespace LubcubsLauncher.Core;
public sealed class AccountService(AppPaths paths,DiagnosticLog log){
 IPublicClientApplication? app;string? clientId;MSession? active;
 static readonly string[] Scopes=["XboxLive.signin"];
 async Task<IPublicClientApplication> App(string id){
  if(!Guid.TryParse(id,out _))throw new InvalidOperationException("Enter your registered Microsoft application client ID in Accounts first. Local profiles work without it.");
  if(app!=null&&clientId==id)return app;
  var next=MsalClientHelper.BuildApplication(id);
  var properties=new StorageCreationPropertiesBuilder("msal.cache",paths.Root)
   .WithMacKeyChain("LubcubsLauncher","MicrosoftAccount")
   .WithLinuxKeyring("com.lubcubs.launcher","default","Lubcubs Launcher",new KeyValuePair<string,string>("application","lubcubs"),new KeyValuePair<string,string>("account","minecraft")).Build();
  var helper=await MsalCacheHelper.CreateAsync(properties);helper.VerifyPersistence();helper.RegisterCache(next.UserTokenCache);
  app=next;clientId=id;return app;
 }
 public async Task<MSession> SignIn(string id,bool interactive,IProgress<string>? instructions,CancellationToken ct){
  var client=await App(id);AuthenticationResult result;
  if(interactive){result=await client.AcquireTokenWithDeviceCode(Scopes,code=>{instructions?.Report(code.Message);return Task.CompletedTask;}).ExecuteAsync(ct);}
  else{var account=(await client.GetAccountsAsync()).FirstOrDefault()??throw new InvalidOperationException("Sign in again, or select Play offline.");result=await client.AcquireTokenSilent(Scopes,account).ExecuteAsync(ct);}
  log.Protect(result.AccessToken);
  var handler=new JELoginHandlerBuilder().WithAccountManager(new InMemoryXboxGameAccountManager(JEGameAccount.FromSessionStorage)).Build();
  var auth=handler.CreateAuthenticatorWithNewAccount(ct);
  auth.AddMsalOAuth(client,m=>m.Silent());auth.AddXboxAuthForJE(x=>x.Basic());auth.AddJEAuthenticator();
  active=await auth.ExecuteForLauncherAsync();log.Protect(active.AccessToken);return active;
 }
 public async Task<MSession> Session(LauncherSettings settings,bool offline,CancellationToken ct){
  settings.Validate();if(settings.Profile.Kind=="Local")return MSession.CreateOfflineSession(settings.Profile.Name);
  if(offline)return new MSession{Username=settings.Profile.Name,UUID=settings.Profile.Uuid??throw new InvalidOperationException("Sign in online once before playing offline."),AccessToken="0",UserType="msa"};
  return await SignIn(settings.MicrosoftClientId,false,null,ct);
 }
 public async Task SignOut(string id){if(app==null&&string.IsNullOrWhiteSpace(id))return;var client=await App(id);foreach(var a in await client.GetAccountsAsync())await client.RemoveAsync(a);active=null;}
}
