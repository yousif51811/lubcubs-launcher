using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.Input.Platform;
using LubcubsLauncher.Core;
namespace LubcubsLauncher.Desktop;

public sealed partial class MainWindow
{
 readonly ITailscaleService tailscale;
 readonly Action<string> networkOpen;
 DispatcherTimer? tailscaleTimer;
 CancellationTokenSource? tailscalePoll;
 CancellationTokenSource? tailscaleAction;

 string lanPort="";
 string? tailscaleLogin;
 void StopTailscalePage(){tailscaleTimer?.Stop();tailscaleTimer=null;tailscalePoll?.Cancel();tailscalePoll?.Dispose();tailscalePoll=null;}
 void BuildTailscale()
 {
  var body=PageBody("Play together with Tailscale","Your private connection for Minecraft and proximity voice chat.");
  body.MaxWidth=1000;bool refreshing=false;
  var stateText=Heading("Checking Tailscale…",22);stateText.Name="TailscaleState";
  var hint=Text("Connect once, then use your saved Tailscale connection next time.",13,"#B9CD9C");hint.Name="TailscaleFeedback";
  var card=new StackPanel{Spacing=8};card.Children.Add(stateText);card.Children.Add(hint);
  body.Children.Add(new Border{Background=B("#30402C"),BorderBrush=B("#789653"),BorderThickness=new Thickness(2,2,2,4),Padding=new Thickness(20),Child=card});
  var buttons=new WrapPanel{Orientation=Orientation.Horizontal};body.Children.Add(buttons);
  var loginButtons=new WrapPanel{Orientation=Orientation.Horizontal};body.Children.Add(loginButtons);
  var port=new TextBox{Name="TailscaleLanPort",Text=lanPort,PlaceholderText="LAN port from Minecraft chat",Width=290,HorizontalAlignment=HorizontalAlignment.Left,MaxLength=5};
  body.Children.Add(Heading("Join a Minecraft world",18));body.Children.Add(Text("Host: open your map → Open to LAN → Online mode OFF. Share your Tailscale IP plus the port printed in chat. Friend: Multiplayer → Direct Connect. Use different player names and the same map/mods.",13,"#BBC8AA"));body.Children.Add(port);
  body.Children.Add(Text("Enter the host’s LAN port to copy a complete IP:port below. Tailscale usually does not broadcast Minecraft LAN discovery; Direct Connect is expected. Both players need an accepted device share or access to the same tailnet.",12,"#AEBBA2"));
  var devices=new StackPanel{Spacing=10};devices.Name="TailscaleDevices";body.Children.Add(devices);
  var sharing=new StackPanel{Spacing=10};sharing.Children.Add(Heading("Invite a friend",18));
  sharing.Children.Add(Text("Create a device-sharing link from your computer’s menu in Tailscale’s Machines page. Send it to your friend yourself. They sign in to Tailscale and accept it; no passwords or API keys go through this launcher.",13,"#BBC8AA"));
  sharing.Children.Add(Button("Create a share link in Tailscale",()=>networkOpen("https://login.tailscale.com/admin/machines")));
  var link=new TextBox{Name="TailscaleShareLink",PlaceholderText="Paste a Tailscale invite or device-sharing link",MaxLength=2048};sharing.Children.Add(link);
  sharing.Children.Add(Button("Open invite / share link",()=>{var value=link.Text?.Trim();if(!TailscaleService.TrustedLink(value)){hint.Text="Use an HTTPS invite/share link on tailscale.com.";return;}networkOpen(value!);hint.Text="Complete the invitation in your browser, then refresh devices.";}));body.Children.Add(sharing);
  body.Children.Add(Text("Voice chat: keep Simple Voice Chat enabled on the host and clients, press V to choose your microphone, and allow Java through the firewall. Use the Tailscale address to join. Exit-node settings, tailnet rules and firewalls can still affect connectivity. e4all is a separate option; when hosting through Tailscale, turn e4all off in Settings to use the local LAN helper.",12,"#AEBBA2"));
  body.Children.Add(Text("Tailscale runs system-wide and remains installed/connected when this launcher closes. Disconnect affects other apps too. Installation/service setup may ask for administrator approval; macOS also requires its VPN approval. Sign-in stays in Tailscale’s browser flow.",12,"#AEBBA2"));
  body.Children.Add(Button("Open official Tailscale app / setup help",()=>{if(OperatingSystem.IsMacOS())networkOpen("/Applications/Tailscale.app");else networkOpen("https://tailscale.com/download");}));
  tailscalePoll=new();var pageToken=tailscalePoll.Token;TailscaleStatus? snapshot=null;
  void AddAction(Panel panel,string title,Func<Task> action,bool primary=false){var b=Button(title,()=>_ = action(),primary);b.Margin=new Thickness(0,0,8,8);panel.Children.Add(b);}
  async Task Copy(string value){try{var clipboard=GetTopLevel(this)?.Clipboard;if(clipboard==null)throw new IOException("Clipboard is unavailable.");await clipboard.SetTextAsync(value);hint.Text="Copied. Paste it into Minecraft Direct Connect or send it to your friend.";}catch(Exception){hint.Text="Could not copy. Select the address shown on the device card.";}}
  void DrawDevices(){
   devices.Children.Clear();if(snapshot==null)return;devices.Children.Add(Heading("Your computer & visible devices",18));
   var all=(snapshot.Self is {} self?new[]{self}:Array.Empty<TailscaleDevice>()).Concat(snapshot.Devices);
   foreach(var device in all){
    var row=new Grid{ColumnDefinitions=new ColumnDefinitions("*,390")};var description=new StackPanel{Spacing=7};row.Children.Add(description);description.Children.Add(Heading(device.Name+(device.IsSelf?"  (you)":""),17));description.Children.Add(Text($"{device.OS}  •  {(device.Online?"Online":"Offline")}{(device.Connection.Length>0?"  •  "+device.Connection:"")}",12,device.Online?"#BDDA91":"#AEBBA2"));
    if(device.Address.Length>0){var address=new TextBox{Text=device.Address,IsReadOnly=true,FontFamily=new Avalonia.Media.FontFamily("monospace")};var addressPanel=new StackPanel{Spacing=8};Grid.SetColumn(addressPanel,1);row.Children.Add(addressPanel);addressPanel.Children.Add(address);var actions=new WrapPanel();AddAction(actions,"Copy IP",()=>Copy(device.Address));
     if(int.TryParse(port.Text,out var n)&&n is >=1 and <=65535)AddAction(actions,"Copy game address",()=>Copy(TailscaleService.JoinAddress(device.Address,port.Text!)));addressPanel.Children.Add(actions);}
    devices.Children.Add(new Border{Padding=new Thickness(16),Background=B("#293326"),BorderBrush=B("#4A593F"),BorderThickness=new Thickness(1),Child=row});
   }
   if(snapshot.Devices.Count==0)devices.Children.Add(Text("No other devices visible yet. Have your friend accept a share/invite, connect Tailscale, then refresh. This list shows Tailscale presence, not Minecraft players.",13,"#AEBBA2"));
  }
  void DrawActions(){
   buttons.Children.Clear();loginButtons.Children.Clear();if(snapshot==null)return;
   if(tailscaleAction!=null){AddAction(buttons,"Cancel waiting",()=>{tailscaleAction?.Cancel();return Task.CompletedTask;});}
   else{
    if(!snapshot.Installed)AddAction(buttons,"INSTALL & SET UP",()=>Action(async ct=>{await tailscale.Install(new Progress<string>(s=>{if(current=="Tailscale")hint.Text=s;}),ct);await tailscale.Connect(Login,ct);}),true);
    else if(snapshot.Connected)AddAction(buttons,"Disconnect device",()=>Action(ct=>tailscale.Disconnect(ct)));
    else{AddAction(buttons,"CONNECT / SIGN IN",()=>Action(ct=>tailscale.Connect(Login,ct)),true);AddAction(buttons,"Start Tailscale",()=>Action(ct=>tailscale.Start(ct)));}
    AddAction(buttons,"Refresh",()=>Refresh());AddAction(buttons,"Share / invite friend",()=>{networkOpen("https://login.tailscale.com/admin/machines");return Task.CompletedTask;});
   }
   if(tailscaleLogin!=null){AddAction(loginButtons,"Open sign-in page",()=>{networkOpen(tailscaleLogin);return Task.CompletedTask;});AddAction(loginButtons,"Copy sign-in link",()=>Copy(tailscaleLogin));}
   if(snapshot.State=="NeedsMachineAuth")AddAction(loginButtons,"Approve device in Tailscale",()=>{networkOpen("https://login.tailscale.com/admin/machines");return Task.CompletedTask;});
  }
  void Login(string url){Dispatcher.UIThread.Post(()=>{if(!TailscaleService.TrustedLink(url))return;tailscaleLogin=url;if(current=="Tailscale"){hint.Text="Finish Tailscale sign-in in your browser. You can reopen the sign-in page below.";DrawActions();}networkOpen(url);});}
  async Task Action(Func<CancellationToken,Task> action){
   if(tailscaleAction!=null)return;tailscaleAction=new();hint.Text="Working… Complete any system or browser prompts.";DrawActions();
   try{await action(tailscaleAction.Token);if(current=="Tailscale")hint.Text="Done. Refreshing connection status…";}
   catch(OperationCanceledException){if(current=="Tailscale")hint.Text="Stopped waiting. An OS installer or sign-in already opened may still finish; refresh afterward.";}
   catch(Exception e){if(current=="Tailscale")hint.Text=DiagnosticLog.Redact(e.Message);}
   finally{tailscaleAction.Dispose();tailscaleAction=null;if(current=="Tailscale"){await Refresh();DrawActions();}}
  }
  async Task Refresh(){
   if(pageToken.IsCancellationRequested||refreshing)return;refreshing=true;
   try{snapshot=await tailscale.Status(pageToken);if(pageToken.IsCancellationRequested)return;stateText.Text=snapshot.Message;if(snapshot.Connected)tailscaleLogin=null;else if(snapshot.AuthUrl!=null)tailscaleLogin=snapshot.AuthUrl;DrawActions();DrawDevices();}
   catch(OperationCanceledException){}catch(Exception){if(!pageToken.IsCancellationRequested)stateText.Text="Cannot read Tailscale status. Try Refresh or open its app.";}
   finally{refreshing=false;}
  }
  port.TextChanged+=(_,_)=>{lanPort=port.Text??"";DrawDevices();};
  tailscaleTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};tailscaleTimer.Tick+=async(_,_)=>await Refresh();tailscaleTimer.Start();_ = Refresh();
 }
}
