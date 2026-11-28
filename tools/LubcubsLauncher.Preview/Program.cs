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
var window=new MainWindow();window.Show();
void Pump(){for(var i=0;i<15;i++){Dispatcher.UIThread.RunJobs();Thread.Sleep(50);}}
Pump();Pump();
foreach(var name in new[]{"Installed","Browse","Downloads","Accounts","Settings","Browse"}){
 var button=window.GetVisualDescendants().OfType<Button>().Single(b=>b.Content is string s&&s.TrimStart(' ','▸')==name);
 button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();Console.WriteLine("Navigation OK: "+name);
}
if(window.GetVisualDescendants().OfType<Button>().Any(b=>b.IsVisible&&Equals(b.Content,"Cancel")))throw new Exception("Idle Cancel must be hidden");
if(window.GetVisualDescendants().OfType<ComboBox>().Count()!=2)throw new Exception("Only category and creator filters expected");
var card=window.GetVisualDescendants().OfType<Button>().First(b=>b.Content is StackPanel);
card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();
window.UpdateLayout();AvaloniaHeadlessPlatform.ForceRenderTimerTick();
using var bitmap=window.CaptureRenderedFrame();bitmap?.Save(args.FirstOrDefault()??"preview.png",new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
Console.WriteLine(bitmap==null?"No render captured":"Rendered launcher preview");window.Close();
