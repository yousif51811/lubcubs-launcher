using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using LubcubsLauncher.Core;
namespace LubcubsLauncher.Desktop;
public sealed partial class MainWindow
{
 (MapEntry Map,bool Fresh,bool Offline)? pendingPlay;
 Action? refreshPlayerControls;
 void BuildAccounts()
 {
  var body=PageBody("Who's playing?","Pick the name your friends will see in Minecraft.");
  var panel=new StackPanel{Spacing=18,Width=600,MaxWidth=600};
  var hasSelected=settings.HasPlayer;
  var identity=new StackPanel{Spacing=6};identity.Children.Add(Heading(hasSelected?settings.Profile.Name:"Your next adventure",26));
  identity.Children.Add(Text(hasSelected?"Local player • ready to play":"Choose a player name to get started",13,"#B9CD9C"));
  panel.Children.Add(new Border{Background=B("#30402C"),BorderBrush=B("#789653"),BorderThickness=new Thickness(2,2,2,4),Padding=new Thickness(24),Child=identity});
  panel.Children.Add(Text("PLAYER NAME",11,"#B8CD93"));
  var name=new TextBox{Name="LocalPlayerName",Text=hasSelected?settings.Profile.Name:"",PlaceholderText="e.g. Zerorifter",MaxLength=16,FontSize=20,Padding=new Thickness(14),HorizontalAlignment=HorizontalAlignment.Stretch};
  panel.Children.Add(name);
  var feedback=Text("1–16 letters, numbers or underscores. Each friend needs a different name.",12,"#AEBBA2");feedback.Name="PlayerFeedback";panel.Children.Add(feedback);
  var preview=Text(hasSelected?"You’ll appear as "+settings.Profile.Name:"Your name will appear above your character.",14,"#D5E6B8");preview.Name="PlayerNamePreview";panel.Children.Add(preview);
  bool saving=false;
  var save=Button(pendingPlay!=null?"SAVE NAME & PLAY":"SAVE PLAYER",()=>{},true);save.Name="SavePlayer";
  void ValidateName(){var valid=PlayerProfiles.ValidName(name.Text?.Trim());save.IsEnabled=valid&&!saving&&!busy&&!playing;preview.Text=valid?"You’ll appear as "+name.Text!.Trim():"Your name will appear above your character.";feedback.Text=string.IsNullOrEmpty(name.Text)?"1–16 letters, numbers or underscores. Each friend needs a different name.":valid?"This name works. You can change it here later.":"Use 1–16 letters, numbers or underscores. Spaces aren’t supported.";feedback.Foreground=B(valid||string.IsNullOrEmpty(name.Text)?"#AEBBA2":"#E6BA89");}
  name.TextChanged+=(_,_)=>ValidateName();refreshPlayerControls=ValidateName;ValidateName();
  name.KeyDown+=(_,e)=>{if(e.Key==Key.Enter&&save.IsEnabled){save.RaiseEvent(new RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));e.Handled=true;}};
  save.Click+=async(_,_)=>{
   if(saving||busy||playing)return;saving=true;ValidateName();feedback.Text="Saving your player…";
   try{
    var next=await PlayerProfiles.SaveLocal(settings,name.Text,Path.Combine(paths.Root,"settings.json"));settings=next;
    status.Text="Ready to play as "+settings.Profile.Name;
    var pending=pendingPlay;pendingPlay=null;
    if(pending is {} request){selected=request.Map;Navigate("Browse");await Play(request.Map,request.Fresh,request.Offline);}
    else Navigate("Player");
   }catch(Exception e){feedback.Text=DiagnosticLog.Redact(e.Message);feedback.Foreground=B("#EDAB8D");log.Write(e.ToString());}
   finally{saving=false;save.IsEnabled=PlayerProfiles.ValidName(name.Text?.Trim())&&!busy&&!playing;}
  };
  panel.Children.Add(save);
  if(settings.HasPlayer)panel.Children.Add(Button("BROWSE MAPS",()=>{pendingPlay=null;Navigate("Browse");}));
  panel.Children.Add(new Border{Height=1,Background=B("#48563D"),Margin=new Thickness(0,8)});
  panel.Children.Add(Text("Play together",18,"#D5E6B8"));
  panel.Children.Add(Text("For Forge 1.12.2, the launcher installs LAN support, skin loading and voice chat by default. The host must launch through the updated launcher, then choose Open to LAN → Online mode OFF → Start. Friends join from Multiplayer using different names. Press V to configure voice chat. Servers that require Microsoft authentication won’t accept local profiles.",13,"#AEBBA2"));
  body.Children.Add(panel);
 }
}
