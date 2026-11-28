using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LubcubsLauncher.Desktop;
AppBuilder.Configure<App>().UseHeadless(new AvaloniaHeadlessPlatformOptions{UseHeadlessDrawing=false}).UseSkia().WithInterFont().SetupWithoutStarting();
var window=new MainWindow();window.Show();
void Pump(){for(var i=0;i<15;i++){Dispatcher.UIThread.RunJobs();Thread.Sleep(50);}}
Pump();Pump();
foreach(var name in new[]{"Installed","Browse","Downloads","Accounts","Settings","Browse"}){
 var button=window.GetVisualDescendants().OfType<Button>().Single(b=>b.Content is string s&&s.TrimStart(' ','▸')==name);
 button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();Console.WriteLine("Navigation OK: "+name);
}
var card=window.GetVisualDescendants().OfType<Button>().First(b=>b.Content is StackPanel);
card.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump();
window.UpdateLayout();AvaloniaHeadlessPlatform.ForceRenderTimerTick();
using var bitmap=window.CaptureRenderedFrame();bitmap?.Save(args.FirstOrDefault()??"preview.png",new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
Console.WriteLine(bitmap==null?"No render captured":"Rendered launcher preview");window.Close();
