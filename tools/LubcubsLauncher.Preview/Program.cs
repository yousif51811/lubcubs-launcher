using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LubcubsLauncher.Desktop;
AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions{UseHeadlessDrawing=false}).UseSkia().WithInterFont().SetupWithoutStarting();
var presentations=await LubcubsLauncher.Core.PresentationCatalog.Load();
foreach(var media in presentations.Values.SelectMany(p=>p.Media).DistinctBy(m=>m.Asset)){
 using var stream=Avalonia.Platform.AssetLoader.Open(new Uri("avares://LubcubsLauncher/Assets/Maps/"+media.Asset));
 using var decoded=new Avalonia.Media.Imaging.Bitmap(stream);
 if(decoded.PixelSize.Width!=media.Width||decoded.PixelSize.Height!=media.Height)throw new Exception("Invalid image: "+media.Asset);
}
Console.WriteLine("Decoded all bundled map images: "+presentations.Count+" listings");
var testRoot=Path.Combine(Path.GetTempPath(),"lubcubs-ui-"+Guid.NewGuid().ToString("N"));
var window=new MainWindow(testRoot,false);window.Show();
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
foreach(var label in new[]{"Installed","Browse","Downloads","Player","Settings","Browse"}){Click(label);Console.WriteLine("Navigation OK: "+label);}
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
window=new MainWindow(testRoot,false);window.Show();Pump();Pump();
if(!window.GetVisualDescendants().OfType<TextBlock>().Any(t=>t.Text?.Contains("Playing as Friend_1")==true))throw new Exception("Restart lost chosen player");
window.Close();Directory.Delete(testRoot,true);
Console.WriteLine("Profile gate, invalid name, saving, settings and restart checks passed; rendered launcher previews");
