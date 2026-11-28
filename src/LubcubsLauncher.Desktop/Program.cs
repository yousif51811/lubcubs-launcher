using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using LubcubsLauncher.Core;
namespace LubcubsLauncher.Desktop;
internal static class Program {
 [STAThread] public static int Main(string[] args){if(args.Contains("--version")){Console.WriteLine(AppVersion.Value);return 0;}if(args.Contains("--cli"))return LauncherCli.Run(args).GetAwaiter().GetResult();return BuildApp().StartWithClassicDesktopLifetime(args);}
 public static AppBuilder BuildApp()=>AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont().LogToTrace();
}
public sealed class App:Application {
 public override void Initialize(){RequestedThemeVariant=Avalonia.Styling.ThemeVariant.Dark;Styles.Add(new FluentTheme());}
 public override void OnFrameworkInitializationCompleted(){if(ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)desktop.MainWindow=new MainWindow();base.OnFrameworkInitializationCompleted();}
}
