using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using System.Diagnostics;
using LubcubsLauncher.Core;
namespace LubcubsLauncher.Desktop;
public sealed partial class MainWindow:Window {
 readonly AppPaths paths;readonly bool refreshOnline; readonly HttpClient http=new(){Timeout=TimeSpan.FromMinutes(10)};
 readonly MediaFireClient media;readonly CatalogService catalog;readonly DiagnosticLog log;readonly AccountService accounts;readonly MinecraftService minecraft;readonly LocalArchiveService local;readonly InstallService installer;
 IReadOnlyDictionary<string,MapPresentation> presentations=new Dictionary<string,MapPresentation>();
 LauncherSettings settings=new();List<MapEntry> maps=[];List<LaunchRecipe> recipes=[];HashSet<string> installed=[];LocalArchiveIndex? localIndex;
 readonly StackPanel navigation=new(){Spacing=7};readonly Grid page=new();readonly TextBlock status=Text("Preparing your workbench…",12,"#BBC4AD");readonly ProgressBar progress=new(){Minimum=0,Maximum=100,Height=5,Foreground=Brush.Parse("#94BE61")};
 readonly Button cancel=Button("Cancel",()=>{});
 readonly TextBox search=new(){PlaceholderText="Search maps…",Width=240};readonly ComboBox category=new(){Width=145};readonly ComboBox creator=new(){Width=150};
 WrapPanel cards=new(){Orientation=Orientation.Horizontal};StackPanel detail=new(){Spacing=12,Margin=new Thickness(20)};TextBlock count=Text("",12,"#B4BEAA");
 Panel? filtersPanel;
 readonly ComboBox party=new(){Name="PlayerCountFilter",Width=174,ItemsSource=new[]{"All player counts","1 player","2 players","3 players","4 players","5 players","6 players","7 players","8 players","Unknown player count"},SelectedIndex=0};
 readonly CheckBox unknownPlayers=new(){Name="IncludeUnknownPlayers",Content="Include unknown counts",IsEnabled=false};
 readonly List<string> history=[];CancellationTokenSource? operation;MapEntry? selected;string current="Browse";bool busy;bool playing;bool loaded;string? activeMap;bool gameStarted;
 static IBrush B(string c)=>Brush.Parse(c);
 static TextBlock Text(string t,double size=14,string color="#EEEBD9")=>new(){Text=t,FontSize=size,Foreground=B(color),TextWrapping=TextWrapping.Wrap};
 static TextBlock Heading(string t,double size=24){var b=Text(t,size);b.FontFamily=new FontFamily("monospace");b.FontWeight=FontWeight.Bold;return b;}
 static Button Button(string label,Action action,bool primary=false){var b=new Button{Content=label,Padding=new Thickness(15,10),CornerRadius=new CornerRadius(0),Background=B(primary?"#64863E":"#42493B"),Foreground=B("#F4F0D9"),BorderBrush=B(primary?"#A1C875":"#737B63"),BorderThickness=new Thickness(2,2,2,4),HorizontalContentAlignment=HorizontalAlignment.Center};b.Click+=(_,_)=>action();return b;}
 public MainWindow(string? dataRoot=null,bool refreshOnline=true,ITailscaleService? tailscaleService=null,Action<string>? openNetworkLink=null){
  paths=new(dataRoot);this.refreshOnline=refreshOnline;tailscale=tailscaleService??new TailscaleService(paths,http);networkOpen=openNetworkLink??OpenPath;
  Title="Lubcubs Launcher";Width=1380;Height=900;MinWidth=1060;MinHeight=700;Background=B("#1C241E");FontFamily=new FontFamily("Inter");
  paths.Ensure();media=new(http);catalog=new(paths,media);log=new(paths);accounts=new(paths,log);minecraft=new(paths,accounts,log);local=new(paths);installer=new(paths,media,new Downloader(http),local,minecraft);
  var shell=new Grid{ColumnDefinitions=new ColumnDefinitions("210,*"),RowDefinitions=new RowDefinitions("*,62")};
  var side=new Grid();side.Children.Add(new Terrain("dirt"));var sideContent=new StackPanel{Margin=new Thickness(18,28),Spacing=16};
  var logo=new Border{Width=48,Height=48,Background=B("#76964C"),BorderBrush=B("#AFCD7B"),BorderThickness=new Thickness(3),Child=Heading("L",32)};sideContent.Children.Add(logo);sideContent.Children.Add(Heading("LUBCUBS",22));sideContent.Children.Add(Text("L A U N C H E R",11,"#B0BE96"));sideContent.Children.Add(new Border{Height=1,Background=B("#75644B"),Margin=new Thickness(0,10)});sideContent.Children.Add(navigation);sideContent.Children.Add(Text("YOUR NEXT\nBLOCKY ADVENTURE.",12,"#ABAB88"));sideContent.Children.Add(Text($"Community preview • {AppVersion.Value}",10,"#918C76"));side.Children.Add(sideContent);shell.Children.Add(side);
  Grid.SetColumn(page,1);shell.Children.Add(page);
  var footer=new Grid{ColumnDefinitions=new ColumnDefinitions("*,110"),Margin=new Thickness(22,8)};var footText=new StackPanel{Spacing=6};footText.Children.Add(status);footText.Children.Add(progress);footer.Children.Add(footText);cancel.Click+=(_,_)=>operation?.Cancel();cancel.IsVisible=false;progress.IsVisible=false;Grid.SetColumn(cancel,1);footer.Children.Add(cancel);Grid.SetRow(footer,1);Grid.SetColumnSpan(footer,2);shell.Children.Add(footer);Content=shell;
  category.ItemsSource=new[]{"All categories","Tycoon","Simulator","Adventure","Minigame","Resource pack","Other"};category.SelectedIndex=0;
  party.SelectionChanged+=(_,_)=>{unknownPlayers.IsEnabled=party.SelectedIndex is >=1 and <=8;Filter();};unknownPlayers.IsCheckedChanged+=(_,_)=>Filter();
  search.TextChanged+=(_,_)=>Filter();category.SelectionChanged+=(_,_)=>Filter();creator.SelectionChanged+=(_,_)=>Filter();
  Opened+=async(_,_)=>await Initialize();Closing+=(_,e)=>{if(busy){e.Cancel=true;status.Text="Cancel the current installation before closing. Minecraft can keep running separately.";}else{StopTailscalePage();tailscaleAction?.Cancel();http.Dispose();}};
 }
 async Task Initialize(){try{settings=await JsonStore.Read<LauncherSettings>(Path.Combine(paths.Root,"settings.json"))??new(){InstallDirectory=Path.Combine(paths.Root,"instances")};maps=await catalog.Load();recipes=await JsonStore.Resource<List<LaunchRecipe>>("recipes.json");presentations=await PresentationCatalog.Load();localIndex=await local.Load();await LoadInstalled();creator.ItemsSource=new[]{"All creators"}.Concat(maps.Select(m=>m.Creator).Distinct().Order()).ToArray();creator.SelectedIndex=0;loaded=true;Navigate(settings.HasPlayer?"Browse":"Player");status.Text=$"{maps.Count} maps on your workbench • {localIndex?.Entries.Count??0} available locally";if(refreshOnline)_ = RefreshCatalog(true);}catch(Exception e){Fail(e);}}
 async Task LoadInstalled(){installed.Clear();foreach(var m in maps)if(File.Exists(InstallService.ManifestPath(settings,m.Id)))installed.Add(m.Id);await Task.CompletedTask;}
 MapPresentation? Presentation(MapEntry m)=>presentations.GetValueOrDefault(m.Id);
 LaunchRecipe? Recipe(MapEntry m)=>recipes.FirstOrDefault(r=>r.MapId==m.Id);
 void Navigate(string destination){StopTailscalePage();refreshPlayerControls=null;if(destination!="Player")pendingPlay=null;current=destination;navigation.Children.Clear();foreach(var name in new[]{"Browse","Installed","Downloads","Player","Tailscale","Settings"}){var n=name;var b=Button((name==destination?"▸  ":"   ")+name,()=>Navigate(n),name==destination);b.HorizontalAlignment=HorizontalAlignment.Stretch;navigation.Children.Add(b);}filtersPanel?.Children.Clear();page.Children.Clear();page.RowDefinitions.Clear();page.ColumnDefinitions.Clear();
  if(destination is "Browse" or "Installed")BuildBrowse();else if(destination=="Player")BuildAccounts();else if(destination=="Tailscale")BuildTailscale();else if(destination=="Settings")BuildSettings();else BuildDownloads();
 }
 void BuildBrowse(){cards=new WrapPanel{Orientation=Orientation.Horizontal};detail=new StackPanel{Spacing=12,Margin=new Thickness(20)};count=Text("",12,"#B4BEAA");page.RowDefinitions=new RowDefinitions("155,110,*");page.ColumnDefinitions=new ColumnDefinitions("*,310");
  var hero=new Grid();hero.Children.Add(new Terrain("stone"));var banner=new StackPanel{Margin=new Thickness(28,22),Spacing=8};banner.Children.Add(Text("PICK A WORLD. PRESS PLAY.",11,"#A7C879"));banner.Children.Add(Heading(current=="Installed"?"Your saved adventures":"A whole world of Lubcubs",28));banner.Children.Add(Text(settings.HasPlayer?$"Playing as {settings.Profile.Name} • Tycoons, simulators & adventures.":"Choose a player name, pick a map, and play.",14,"#B4C0AA"));hero.Children.Add(banner);Grid.SetColumnSpan(hero,2);page.Children.Add(hero);
  var filters=filtersPanel=new WrapPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(20,10)};foreach(var control in new Control[]{search,category,creator,party,unknownPlayers}){control.Margin=new Thickness(4,4);filters.Children.Add(control);}Grid.SetRow(filters,1);Grid.SetColumnSpan(filters,2);page.Children.Add(filters);
  var body=new DockPanel{Margin=new Thickness(20,0,0,0)};DockPanel.SetDock(count,Dock.Top);count.Margin=new Thickness(6,0,0,12);body.Children.Add(count);body.Children.Add(new ScrollViewer{Content=cards,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled});Grid.SetRow(body,2);page.Children.Add(body);
  var details=new Border{Background=B("#263025"),BorderBrush=B("#46513B"),BorderThickness=new Thickness(1,0,0,0),Child=new ScrollViewer{Content=detail}};Grid.SetColumn(details,1);Grid.SetRow(details,2);page.Children.Add(details);Filter();Details();
 }
 void Filter()
 {
  if(!loaded||current is not ("Browse" or "Installed"))return;
  cards.Children.Clear();var query=search.Text?.Trim()??"";
  var visible=maps.Where(m=>
   (current!="Installed"||installed.Contains(m.Id))&&
   (query.Length==0||$"{m.Title} {m.Creator} {m.Folder} {Presentation(m)?.Summary} {string.Join(' ',Presentation(m)?.Tags??[])}".Contains(query,StringComparison.OrdinalIgnoreCase))&&
   (category.SelectedIndex<=0||(Presentation(m)?.IsResourcePack==true?"Resource pack":m.Category)==category.SelectedItem?.ToString())&&
   (creator.SelectedIndex<=0||m.Creator==creator.SelectedItem?.ToString())&&
   PlayerCounts.Matches(Presentation(m),party.SelectedIndex==9?-1:Math.Max(0,party.SelectedIndex),unknownPlayers.IsChecked==true))
   .OrderByDescending(m=>Recipe(m)!=null).ThenBy(m=>Presentation(m)?.Title??m.Title).ToList();
  if(selected!=null&&!visible.Any(m=>m.Id==selected.Id)){selected=null;Details();}
  count.Text=$"{visible.Count} ITEMS  •  {installed.Count} INSTALLED"+(party.SelectedIndex is >=1 and <=8?unknownPlayers.IsChecked==true?"  •  Unknown group sizes included; check map notes":"  •  Documented group sizes only":"");
  foreach(var m in visible)
  {
   var info=Presentation(m);var card=new StackPanel{Spacing=8};
   card.Children.Add(MapArtwork.Create(info,136));
   var title=Heading(info?.Title??m.Title,15);title.Height=42;title.TextTrimming=TextTrimming.CharacterEllipsis;card.Children.Add(title);
   var summary=Text(info?.Summary??"An archived Lubcubs creation. Open its details to check setup.",12,"#C5CEB9");summary.Height=48;summary.TextTrimming=TextTrimming.CharacterEllipsis;card.Children.Add(summary);
   card.Children.Add(Text($"{(info?.IsResourcePack==true?"RESOURCE PACK":m.Category.ToUpperInvariant())}  •  {m.MinecraftHint??"Version unknown"}",10,"#A9BA96"));
   card.Children.Add(Text(PlayerCounts.Label(info),11,"#B9CD9C"));
   card.Children.Add(Text($"{(installed.Contains(m.Id)?"Installed":localIndex?.Entries.ContainsKey(m.Id)==true?"Local archive":m.SizeLabel)}",11,"#C9C49E"));
   var button=new Button{Content=card,Width=248,Margin=new Thickness(5,0,7,12),Padding=new Thickness(10),CornerRadius=new CornerRadius(0),Background=B(selected?.Id==m.Id?"#39482F":"#2B3428"),BorderBrush=B(selected?.Id==m.Id?"#A9C67E":"#4A553E"),BorderThickness=new Thickness(1,1,1,3)};
   button.Click+=(_,_)=>{selected=m;Details();};cards.Children.Add(button);
  }
  if(visible.Count==0)cards.Children.Add(Text(party.SelectedIndex is >=1 and <=8?"No documented matches for this group size. Include unknown counts to explore maps with unconfirmed capacity.":"No matches. Try a map name, theme, or another filter.",16));
 }
 void Details()
 {
  detail.Children.Clear();
  if(selected==null)
  {
   detail.Children.Add(Heading("Find your next\nadventure",23));
   detail.Children.Add(Text("Browse real world previews and published map artwork. Select a card for its description, screenshots, and setup.",14,"#B6C2A7"));
   detail.Children.Add(Text("Try searching for pets, factories, space, or parkour.",12,"#A3B78E"));return;
  }
  var m=selected;var recipe=Recipe(m);var info=Presentation(m);
  detail.Children.Add(MapArtwork.Create(info,160));
  detail.Children.Add(Heading(info?.Title??m.Title,22));
  var ready=installed.Contains(m.Id);
  if(info?.IsResourcePack!=true)
  {
   var play=Button(activeMap==m.Id?(gameStarted?"MINECRAFT IS OPEN":"STARTING MINECRAFT…"):(ready?"PLAY":"INSTALL & PLAY"),()=>_ = Play(m,false,false),true);play.IsEnabled=!busy&&!playing&&(m.Available||localIndex?.Entries.ContainsKey(m.Id)==true||ready);detail.Children.Add(play);
   detail.Children.Add(Text(activeMap==m.Id?(gameStarted?"Choose Singleplayer, then select your map. Close Minecraft to play another map.":"Preparing your world and starting Minecraft…"):(ready?"Open Minecraft, then choose your map in Singleplayer.":"Downloads the game and prepares a separate world for this map."),12,"#B2BDA4"));
   if(FriendsMods.Supported(Recipe(m)?.Minecraft??m.MinecraftHint??"",Recipe(m)?.Forge))detail.Children.Add(Text("LAN: host opens the world → Open to LAN → Online mode OFF → Start. Friends join from Multiplayer with different player names. Voice chat: press V. All players need matching map mods. Enable e4all internet hosting in Settings to share an address without a VPN (voice chat is not tunneled).",12,"#B9CD9C"));
   if(ready){var options=new StackPanel{Spacing=8};options.Children.Add(Button("Play offline",()=>_ = Play(m,false,true)));options.Children.Add(Button("Repair game files",()=>_ = Repair(m)));options.Children.Add(Button("Fresh copy…",()=>_ = ConfirmFresh(m)));options.Children.Add(Button("Open instance",()=>OpenPath(InstallService.InstanceDirectory(settings,m.Id))));detail.Children.Add(new Expander{Header="World options",Content=options,HorizontalAlignment=HorizontalAlignment.Stretch});}
  }
  else detail.Children.Add(Text("This download contains companion textures, not a standalone world. Use it with the matching map.",12,"#D0C89B"));

  if(info?.Media.FirstOrDefault() is { } cover)
  {
   detail.Children.Add(Text(cover.Kind.ToUpperInvariant(),9,"#A3AF96"));
   if(info.Media.Length>1)
   {
    var gallery=new WrapPanel{Orientation=Orientation.Horizontal};
    for(var i=0;i<info.Media.Length;i++)
    {
     var index=i;var thumb=new Button{Content=MapArtwork.Create(info,54,index),Width=78,Padding=new Thickness(2),Margin=new Thickness(0,0,4,4),CornerRadius=new CornerRadius(0)};
     thumb.Click+=(_,_)=>ShowImage(info,index);gallery.Children.Add(thumb);
    }
    detail.Children.Add(gallery);
   }
  }

  if(info?.Tags.Length>0)detail.Children.Add(Text(string.Join("  ·  ",info.Tags),11,"#C6DD9E"));
  detail.Children.Add(Text(info?.Description??recipe?.Description??"Detailed gameplay information is not yet available for this archived map.",13));
  detail.Children.Add(Text($"{m.Creator}",11,"#B2BDA4"));
  var facts=$"Minecraft {recipe?.Minecraft??m.MinecraftHint??"needs detection"}\n{m.SizeLabel} archive";
  if(info?.ModCount>0)facts+=$"\n{info.ModCount} bundled mod files";
  if(recipe?.Forge!=null)facts+="\nForge "+recipe.Forge;
  if(info?.IsResourcePack!=true)facts+="\nPlayers: "+(info?.Players?.Note??recipe?.PlayerInfo??"Unknown — no reliable player-count information");
  detail.Children.Add(Text(facts,12,"#B2BDA4"));
  if(info?.Players is {} players)detail.Children.Add(Button("Player-count source",()=>OpenPath(players.SourceUrl)));
  detail.Children.Add(Button("Open download page",()=>OpenPath(m.SourceUrl)));
  if(info?.Media.FirstOrDefault() is { } source)
  {
   detail.Children.Add(Text(source.Attribution,10,"#91A186"));
   if(!string.IsNullOrEmpty(source.SourceUrl))detail.Children.Add(Button("Image / project source",()=>OpenPath(source.SourceUrl)));
  }
  if(info?.DescriptionBasis!="Archive title and contents" && info?.DescriptionSource is { } descriptionSource)detail.Children.Add(Button("Description source",()=>OpenPath(descriptionSource)));
  detail.Children.Add(Text(info?.DescriptionBasis=="Archive title and contents"?"Summary based on the archive title and bundled contents; detailed mechanics have not been verified.":"Description based on the linked project or gameplay source.",10,"#91A186"));
 }
 void ShowImage(MapPresentation map,int index)
 {
  var media=map.Media[index];var viewer=new Window{Title=map.Title,Width=900,Height=620,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=B("#172019")};
  var content=new StackPanel{Margin=new Thickness(20),Spacing=12};content.Children.Add(MapArtwork.Create(map,450,index));content.Children.Add(Text(media.Attribution,12,"#BBC8B0"));
  if(!string.IsNullOrEmpty(media.SourceUrl))content.Children.Add(Button("Open source",()=>OpenPath(media.SourceUrl)));viewer.Content=content;viewer.Show(this);
 }
 async Task ConfirmFresh(MapEntry m){if(busy||playing)return;var dialog=new Window{Title="Fresh copy",Width=460,Height=230,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new StackPanel{Margin=new Thickness(24),Spacing=16};panel.Children.Add(Heading("Start a fresh world?",20));panel.Children.Add(Text("Your entire current instance will be kept in a timestamped backup next to the new copy."));panel.Children.Add(Button("Keep backup & install fresh",()=>dialog.Close(true),true));panel.Children.Add(Button("Cancel",()=>dialog.Close(false)));dialog.Content=panel;if(await dialog.ShowDialog<bool>(this))await Play(m,true,false);}
 async Task Play(MapEntry m,bool fresh,bool offline){if(busy||playing)return;if(!settings.HasPlayer){pendingPlay=(m,fresh,offline);Navigate("Player");status.Text="Choose a player name to continue.";return;}activeMap=m.Id;gameStarted=false;await Run(async ct=>{var manifest=await InstallService.Installed(settings,m.Id);if(manifest==null||fresh){var reporter=Progress();manifest=await Task.Run(()=>installer.Install(m,Recipe(m),settings,fresh,reporter,ct),ct);installed.Add(m.Id);}busy=false;playing=true;Dispatcher.UIThread.Post(()=>{Filter();Details();});try{var code=await minecraft.Launch(manifest,settings,offline,Progress(),ct);if(code!=0)throw new IOException($"Minecraft exited with code {code}. Export diagnostics from Downloads for the game log.");}finally{playing=false;}},"Preparing map");}
 async Task Repair(MapEntry m){if(playing)return;await Run(async ct=>{var manifest=await InstallService.Installed(settings,m.Id)??throw new IOException("Instance not found.");await installer.Repair(manifest,settings,Progress(),ct);},"Repairing game files");}
 IProgress<WorkProgress> Progress()=>new Progress<WorkProgress>(p=>{if(operation==null)return;if(p.Stage=="Playing"){gameStarted=true;cancel.IsVisible=false;progress.IsVisible=false;Details();}status.Text=$"{p.Stage} • {p.Detail}";progress.Value=Math.Clamp(p.Fraction*100,0,100);if(history.LastOrDefault()!=p.Stage){history.Add(p.Stage);log.Write(p.Stage);}});
 async Task Run(Func<CancellationToken,Task> action,string label){if(busy||playing)return;busy=true;operation=new();cancel.IsVisible=true;progress.IsVisible=true;progress.Value=0;status.Text=label;Details();try{await action(operation.Token);status.Text="Ready for your next adventure.";}catch(OperationCanceledException){status.Text="Cancelled. Partial downloads are retained for retry.";}catch(Exception e){Fail(e);}finally{busy=false;playing=false;activeMap=null;gameStarted=false;cancel.IsVisible=false;progress.IsVisible=false;operation.Dispose();operation=null;refreshPlayerControls?.Invoke();if(current is "Browse" or "Installed"){Filter();Details();}else if(current=="Downloads")Navigate("Downloads");}}
 void Fail(Exception e){var message=DiagnosticLog.Redact(e.Message);status.Text=message;history.Add(message);log.Write(e.ToString());}
 async Task RefreshCatalog(bool background=false){if(busy||playing)return;try{var fresh=await catalog.Refresh(background?null:Progress(),CancellationToken.None);maps=fresh;status.Text=$"Catalog updated • {maps.Count} maps";Filter();}catch(Exception e){status.Text=background?$"Offline catalog ready • {maps.Count} maps. Refresh unavailable.":e.Message;log.Write("Catalog refresh: "+e.Message);}}
 StackPanel PageBody(string title,string subtitle){var p=new StackPanel{Margin=new Thickness(32),Spacing=18,MaxWidth=820,HorizontalAlignment=HorizontalAlignment.Left};p.Children.Add(Heading(title,30));p.Children.Add(Text(subtitle,14,"#B5C2A8"));page.Children.Add(new ScrollViewer{Content=p});return p;}
 void BuildDownloads(){var p=PageBody("Downloads & workbench","Installation progress, recent activity, and help when a map needs attention.");p.Children.Add(Button("Refresh online catalog",()=>_ = RefreshCatalog()));p.Children.Add(Button("Export diagnostics",()=>{var file=log.Export();status.Text="Diagnostics saved: "+file;OpenPath(paths.Logs);}));p.Children.Add(Button("Open cache folder",()=>OpenPath(paths.Cache)));foreach(var line in history.TakeLast(30))p.Children.Add(Text("• "+line,13));p.Children.Add(Text("Downloads are checked against published SHA-256 hashes. Cancelled transfers resume when the server supports byte ranges.",12,"#A3B093"));}
 void BuildSettings(){var p=PageBody("Settings","Make room for your adventures. Changes apply to the next launch.");
  TextBox Field(string label,string value){p.Children.Add(Text(label,11,"#B4C78D"));var t=new TextBox{Text=value,Width=650};p.Children.Add(t);return t;}
  var hosting=new CheckBox{Name="InternetHosting",Content="Host over the internet with e4all (experimental)",IsChecked=settings.InternetHosting};p.Children.Add(hosting);
  p.Children.Add(Text("Forge 1.12.2 only. Replaces the managed LAN helper. Open to LAN → Online mode OFF → Start, then share the address printed in chat. No VPN needed. This beta does not tunnel voice chat; share the address privately and close the world to stop hosting.",12,"#A3B093"));
  var lan=new CheckBox{Content="LAN with local names",IsChecked=settings.LanSupport};p.Children.Add(lan);
  var skins=new CheckBox{Content="Restore player skins",IsChecked=settings.RestoreSkins};p.Children.Add(skins);
  var voice=new CheckBox{Content="Proximity voice chat",IsChecked=settings.VoiceChat};p.Children.Add(voice);
  p.Children.Add(Text("Friends mods install automatically for Forge 1.12.2. Host: Open to LAN → Online mode OFF. Voice: press V to set up your microphone; host and friends need the mod. Keep LAN games on a trusted network.",12,"#A3B093"));
  var optimize=new CheckBox{Content="Use performance defaults (recommended)",IsChecked=settings.OptimizeGame};p.Children.Add(optimize);p.Children.Add(Text("Fast graphics, 6-chunk view distance, fewer particles and a 120 FPS cap. Applied once per map; later in-game changes are kept.",12,"#A3B093"));
  var folder=Field("INSTANCE DIRECTORY",settings.InstallDirectory);var ram=Field("MEMORY (MB)",settings.RamMb.ToString());var width=Field("WINDOW WIDTH",settings.Width.ToString());var height=Field("WINDOW HEIGHT",settings.Height.ToString());var java=Field("JAVA EXECUTABLE OVERRIDE (OPTIONAL)",settings.JavaOverride??"");
  p.Children.Add(Button("Save settings",()=>_ = Run(async ct=>{var next=settings.Copy();next.InstallDirectory=folder.Text?.Trim()??"";next.RamMb=int.Parse(ram.Text??"");next.Width=int.Parse(width.Text??"");next.Height=int.Parse(height.Text??"");next.JavaOverride=java.Text?.Trim();next.OptimizeGame=optimize.IsChecked==true;next.LanSupport=lan.IsChecked==true;next.InternetHosting=hosting.IsChecked==true;next.RestoreSkins=skins.IsChecked==true;next.VoiceChat=voice.IsChecked==true;next.Validate();settings=next;await Save(ct);await LoadInstalled();},"Saving settings"),true));p.Children.Add(Text("Changing the instance directory selects another library; existing instances stay in their original location.",12,"#A3B093"));
  p.Children.Add(Button("Reapply performance defaults to installed maps",()=>_ = Run(async ct=>{foreach(var id in installed){var manifest=await InstallService.Installed(settings,id);if(manifest!=null)await GamePerformance.Apply(manifest.GameDirectory,manifest.Minecraft,true,ct,true);}},"Applying performance defaults")));
  var archive=Field("LOCAL LUBCUBS .7z ARCHIVE",localIndex?.ArchivePath??"");p.Children.Add(Button("Index local archive",()=>_ = Run(async ct=>{var n=await local.Register(archive.Text??"",maps,ct);localIndex=await local.Load();history.Add($"Matched {n} local maps");},"Indexing local archive"),true));p.Children.Add(Text("Requires 7-Zip (7z or 7zz). The original archive stays unchanged. Only the selected ZIP is extracted and cached; solid archives can take time to seek.",12,"#A3B093"));
 }
 Task Save(CancellationToken ct=default)=>JsonStore.Write(Path.Combine(paths.Root,"settings.json"),settings,ct);
 static void OpenPath(string path){try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch(Exception){} }
}
