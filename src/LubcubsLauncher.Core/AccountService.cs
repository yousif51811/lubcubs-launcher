using CmlLib.Core.Auth;
using System.Security.Cryptography;
using System.Text;
namespace LubcubsLauncher.Core;

/// <summary>Local Minecraft identities; no external sign-in or token storage.</summary>
public sealed class AccountService
{
 public AccountService(AppPaths paths, DiagnosticLog log) { }
 public Task<MSession> Session(LauncherSettings settings,bool offline,CancellationToken ct)
 {
  ct.ThrowIfCancellationRequested();settings.RequirePlayer();settings.Validate();
  var session=MSession.CreateOfflineSession(settings.Profile.Name);
  // Match Minecraft's OfflinePlayer UUID algorithm so names retain saves/server identity.
  var bytes=MD5.HashData(Encoding.UTF8.GetBytes("OfflinePlayer:"+settings.Profile.Name));
  bytes[6]=(byte)((bytes[6]&15)|48);bytes[8]=(byte)((bytes[8]&63)|128);
  session.UUID=Convert.ToHexString(bytes).ToLowerInvariant();return Task.FromResult(session);
 }
}
