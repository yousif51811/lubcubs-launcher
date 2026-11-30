using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LubcubsLauncher.Desktop;
using LubcubsLauncher.Core;
AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions{UseHeadlessDrawing=false}).UseSkia().WithInterFont().SetupWithoutStarting();
var presentations=await LubcubsLauncher.Core.PresentationCatalog.Load();
foreach(var media in presentations.Values.SelectMany(p=>p.Media).DistinctBy(m=>m.Asset)){
 using var stream=Avalonia.Platform.AssetLoader.Open(new Uri("avares://LubcubsLauncher/Assets/Maps/"+media.Asset));
 using var decoded=new Avalonia.Media.Imaging.Bitmap(stream);
 if(decoded.PixelSize.Width!=media.Width||decoded.PixelSize.Height!=media.Height)throw new Exception("Invalid image: "+media.Asset);
}
Console.WriteLine("Decoded all bundled map images: "+presentations.Count+" listings");
var testRoot=Path.Combine(Path.GetTempPath(),"lubcubs-ui-"+Guid.NewGuid().ToString("N"));
var tailscale=new PreviewTailscale();var openedLinks=new List<string>();
var window=new MainWindow(testRoot,false,tailscale,openedLinks.Add);window.Show();
void Pump(){for(var i=0;i<15;i++){Dispatcher.UIThread.RunJobs();Thread.Sleep(50);}}
Button FindButton(string label)=>window.GetVisualDescendants().OfType<Button>().Single(b=>b.Content is string s&&s.TrimStart(' ','▸')==label);
void Click(string label){FindButton(label).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();}
void Capture(string path){window.UpdateLayout();AvaloniaHeadlessPlatform.ForceRenderTimerTick();using var frame=window.CaptureRenderedFrame();if(frame==null)throw new Exception("No render captured");frame.Save(path,new Avalonia.Media.Imaging.PngBitmapEncoderOptions());}
Pump();Pump();
var output=Path.GetFullPath(args.FirstOrDefault()??"preview.png");
Capture(Path.Combine(Path.GetDirectoryName(output)!,"player-setup.png"));
// Playing before choosing a name must show the chooser, without downloading a map.
Click("Browse");
window.GetVisualDescendants().OfType<Button>().First(b=>b.Content is StackPanel).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();Click("INSTALL & PLAY");
if(!window.GetVisualDescendants().OfType<TextBox>().Any(t=>t.Name=="LocalPlayerName"))throw new Exception("Play bypassed profile setup");
if(Directory.GetFiles(Path.Combine(testRoot,"cache"),"*.zip").Length!=0)throw new Exception("Downloaded before profile setup");
// Cancel the pending launch through navigation, then test save, feedback and persistence.
Click("Browse");Click("Player");
var name=window.GetVisualDescendants().OfType<TextBox>().Single(t=>t.Name=="LocalPlayerName");
name.Text="bad name";Pump();if(FindButton("SAVE PLAYER").IsEnabled)throw new Exception("Invalid player name accepted");
name.Text="Friend_1";Pump();Click("SAVE PLAYER");Pump();
var saved=Task.Run(()=>LubcubsLauncher.Core.JsonStore.Read<LubcubsLauncher.Core.LauncherSettings>(Path.Combine(testRoot,"settings.json"))).GetAwaiter().GetResult();
if(saved?.HasPlayer!=true||saved.Profile.Name!="Friend_1")throw new Exception("Player was not saved");
if(!window.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text=="Friend_1"))throw new Exception("Saved player feedback missing");
Capture(Path.Combine(Path.GetDirectoryName(output)!,"player-selected.png"));
foreach(var label in new[]{"Installed","Browse","Downloads","Player","Tailscale","Settings","Browse"}){Click(label);Console.WriteLine("Navigation OK: "+label);}
Click("Settings");window.GetVisualDescendants().OfType<CheckBox>().Single(c=>c.Name=="InternetHosting").IsChecked=true;window.GetVisualDescendants().OfType<CheckBox>().Single(c=>Equals(c.Content,"Use performance defaults (recommended)")).IsChecked=false;Click("Save settings");Pump();
saved=Task.Run(()=>LubcubsLauncher.Core.JsonStore.Read<LubcubsLauncher.Core.LauncherSettings>(Path.Combine(testRoot,"settings.json"))).GetAwaiter().GetResult();
if(saved?.HasPlayer!=true||saved.OptimizeGame||!saved.InternetHosting)throw new Exception("Settings lost player selection or optimization choice");
Click("Browse");
if(window.GetVisualDescendants().OfType<Button>().Any(b=>b.IsVisible&&Equals(b.Content,"Cancel")))throw new Exception("Idle Cancel must be hidden");
if(window.GetVisualDescendants().OfType<ComboBox>().Count()!=3)throw new Exception("Category, creator and player count filters expected");
var party=window.GetVisualDescendants().OfType<ComboBox>().Single(c=>c.Name=="PlayerCountFilter");
int CardCount()=>window.GetVisualDescendants().OfType<Button>().Count(b=>b.Content is StackPanel);
party.SelectedIndex=2;Pump();if(CardCount()!=5)throw new Exception("Two-player filter did not show documented maps");
party.SelectedIndex=3;Pump();if(CardCount()!=0)throw new Exception("Invented three-player support");
window.GetVisualDescendants().OfType<CheckBox>().Single(c=>c.Name=="IncludeUnknownPlayers").IsChecked=true;Pump();if(CardCount()==0)throw new Exception("Cannot explore unknown group sizes");
Capture(Path.Combine(Path.GetDirectoryName(output)!,"player-filter.png"));
party.SelectedIndex=9;Pump();if(CardCount()==0)throw new Exception("Unknown player-count filter failed");
party.SelectedIndex=0;Pump();
window.GetVisualDescendants().OfType<Button>().First(b=>b.Content is StackPanel).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();Capture(output);
window.Close();
window=new MainWindow(testRoot,false,tailscale,openedLinks.Add);window.Show();Pump();Pump();
if(!window.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text?.Contains("Playing as Friend_1")==true))throw new Exception("Restart lost chosen player");
Click("Tailscale");
if(!window.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text=="Connected to Tailscale"))throw new Exception("Missing Tailscale status");
if(!window.GetVisualDescendants().OfType<TextBox>().Any(t=>t.Text=="100.101.1.4"))throw new Exception("Missing connected device address");
window.GetVisualDescendants().OfType<TextBox>().Single(t=>t.Name=="TailscaleLanPort").Text="25565";Pump();
if(!window.GetVisualDescendants().OfType<Button>().Any(b=>Equals(b.Content,"Copy game address")))throw new Exception("Missing LAN address helper");
Capture(Path.Combine(Path.GetDirectoryName(output)!,"tailscale.png"));
var invite=window.GetVisualDescendants().OfType<TextBox>().Single(t=>t.Name=="TailscaleShareLink");invite.Text="https://evil.test/invite";Click("Open invite / share link");if(openedLinks.Count!=0)throw new Exception("Opened an untrusted invitation");
invite.Text="https://login.tailscale.com/admin/invite/sample";Click("Open invite / share link");if(openedLinks.Count!=1)throw new Exception("Could not open Tailscale invitation");
Click("Disconnect device");if(tailscale.Current.State!="Stopped")throw new Exception("Disconnect button failed");
Click("CONNECT / SIGN IN");Pump();if(!tailscale.Current.Connected||!openedLinks.Any(u=>u.Contains("/a/sample")))throw new Exception("Sign-in integration failed");
tailscale.Current=new(false,"NotInstalled","Install Tailscale to connect with friends.");Click("Refresh");Capture(Path.Combine(Path.GetDirectoryName(output)!,"tailscale-setup.png"));Click("INSTALL & SET UP");Pump();if(!tailscale.Installed||!tailscale.Current.Connected)throw new Exception("Install and setup action failed");
Click("Browse");window.Close();Directory.Delete(testRoot,true);
Console.WriteLine("Profile gate, invalid name, saving, settings and restart checks passed; rendered launcher previews");

sealed class PreviewTailscale:ITailscaleService
{
 public bool Installed;public TailscaleStatus Current=new(true,"Running","Connected to Tailscale",new("Host-PC","Linux","100.101.1.2",true,true),[new("Friend-PC","Windows","100.101.1.4",true,false,"Relayed"),new("Laptop","macOS","100.101.1.5",false)]);
 public Task<TailscaleStatus> Status(CancellationToken ct){ct.ThrowIfCancellationRequested();return Task.FromResult(Current);}
 public Task Install(IProgress<string>? progress,CancellationToken ct){Installed=true;Current=new(true,"NeedsLogin","Sign in to connect this computer");return Task.CompletedTask;}
 public Task Start(CancellationToken ct)=>Task.CompletedTask;
 public Task Connect(Action<string> login,CancellationToken ct){login("https://login.tailscale.com/a/sample");Current=new(true,"Running","Connected to Tailscale",new("Host-PC","Linux","100.101.1.2",true,true),[new("Friend-PC","Windows","100.101.1.4",true)]);return Task.CompletedTask;}
 public Task Disconnect(CancellationToken ct){Current=Current with{State="Stopped",Message="Installed • disconnected"};return Task.CompletedTask;}
}
