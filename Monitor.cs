using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
namespace CoreyNet;
public partial class MainWindow {
 readonly ObservableCollection<WatchRow> watches=new();
 readonly DataGrid watchGrid=new(){AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,AlternationCount=2};
 readonly TextBlock watchStatus=new(){Text="Monitoring stopped"};
 int watchSeconds=1;
 sealed class WatchRow {
  public string IP {get;init;}=""; public string Name {get;init;}="";
  public string State {get;set;}="Waiting"; public string Current {get;set;}="—";
  public int Sent {get;set;} public int Received {get;set;} public int Lost=>Sent-Received;
  public string Loss=>Sent==0?"—":$"{100.0*Lost/Sent:F1}%";
  long min=long.MaxValue,max,total; public string Min=>Received==0?"—":$"{min} ms";public string Max=>Received==0?"—":$"{max} ms";public string Average=>Received==0?"—":$"{(double)total/Received:F1} ms";
  public int Dropouts {get;private set;} public string LastDown {get;private set;}="—";public string LastUp {get;private set;}="—";
  bool? last; long? downSince; TimeSpan completed=TimeSpan.Zero;
  public string Downtime=> (completed+(downSince is long t?Stopwatch.GetElapsedTime(t):TimeSpan.Zero)).ToString(@"d\.hh\:mm\:ss");
  public string? Sample(long? ms){Sent++;bool up=ms.HasValue;Current=up?$"{ms} ms":"—";State=up?"Responding":"No ICMP response";if(ms is long v){Received++;min=Math.Min(min,v);max=Math.Max(max,v);total+=v;}if(last==up)return null;var now=DateTime.Now;string msg;
   if(up){LastUp=now.ToString("HH:mm:ss");if(downSince is long t){var elapsed=Stopwatch.GetElapsedTime(t);completed+=elapsed;downSince=null;msg=$"ICMP responding; prior no-response period {elapsed:g}";}else msg="ICMP responding";}
   else{if(last==true)Dropouts++;LastDown=now.ToString("HH:mm:ss");downSince=Stopwatch.GetTimestamp();msg="No ICMP response";}
   last=up;return msg;
  }
  public void Freeze(){if(downSince is long t){completed+=Stopwatch.GetElapsedTime(t);downSince=null;}State="Stopped";last=null;}
 }
 UIElement Monitor(){
  var top=new StackPanel();top.Children.Add(Row(Btn("Monitor selected devices",PickMonitor),Btn("Stop",()=>monitorCts?.Cancel()),Btn("Export log",()=>SaveText(log.Text,"Text|*.txt")),watchStatus));
  foreach(var (h,prop,width) in new[]{("IP address","IP",125),("Name / alias","Name",180),("ICMP status","State",145),("Current","Current",75),("Min","Min",65),("Max","Max",65),("Avg","Average",75),("Sent","Sent",60),("Received","Received",75),("Lost","Lost",60),("Loss %","Loss",70),("Dropouts","Dropouts",75),("Last no response","LastDown",115),("Last response","LastUp",110),("No-response time","Downtime",125)})watchGrid.Columns.Add(new DataGridTextColumn{Header=h,Binding=new Binding(prop),Width=new DataGridLength(width),SortMemberPath=prop});
  watchGrid.ItemsSource=watches;watchGrid.CanUserSortColumns=false;
  var body=new Grid();body.RowDefinitions.Add(new RowDefinition{Height=new GridLength(2,GridUnitType.Star)});body.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});body.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});body.Children.Add(watchGrid);var lbl=new TextBlock{Text="Event log — ICMP non-response does not prove a device is offline. Windows chooses the route.",Margin=new Thickness(8),TextWrapping=TextWrapping.Wrap};Grid.SetRow(lbl,1);body.Children.Add(lbl);Grid.SetRow(log,2);body.Children.Add(log);return Layout(top,body);
 }
 void PickMonitor(){
  var candidates=new Dictionary<string,(string name,string info)>();
  foreach(var d in devices){try{Net.Num(d.IP);}catch{continue;}candidates[d.IP]=(string.IsNullOrWhiteSpace(d.Alias)?d.Hostname:d.Alias,string.Join(" · ",new[]{d.Model,d.Vendor,d.Status}.Where(x=>!string.IsNullOrWhiteSpace(x))));}
  foreach(var w in watches)if(!candidates.ContainsKey(w.IP))candidates[w.IP]=(w.Name,"Previously selected");
  var popup=new Window{Owner=this,Title="CoreyNet — Select devices to monitor",Width=760,Height=560,MinWidth=540,MinHeight=380,WindowStartupLocation=WindowStartupLocation.CenterOwner,ShowInTaskbar=false};ApplyWindowPalette(popup,darkMode.IsChecked==true,largerText.IsChecked==true);
  var dock=new DockPanel{Margin=new Thickness(10)};popup.Content=dock;var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);dock.Children.Add(top);top.Children.Add(new TextBlock{Text="Check devices to monitor, or enter a manual IPv4 address. Scanner row highlights do not select devices.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(5)});
  var rows=new StackPanel();var checks=new Dictionary<string,CheckBox>();
  void Add(string ip,string name,string info,bool selected){if(checks.TryGetValue(ip,out var existing)){existing.IsChecked=true;return;}var cb=new CheckBox{Content=$"{ip}    {name}    {info}",IsChecked=selected,Margin=new Thickness(6),ToolTip=info};checks[ip]=cb;rows.Children.Add(cb);}
  var active=monitorCts!=null&&!monitorCts.IsCancellationRequested?watches.Select(w=>w.IP).ToHashSet():new HashSet<string>();foreach(var kv in candidates.OrderBy(x=>Net.Num(x.Key)))Add(kv.Key,kv.Value.name,kv.Value.info,active.Contains(kv.Key));
  top.Children.Add(Row(Btn("Select all",()=>{foreach(var c in checks.Values)c.IsChecked=true;}),Btn("Clear selection",()=>{foreach(var c in checks.Values)c.IsChecked=false;})));
  var manual=new TextBox{Width=155};top.Children.Add(Row(Label("Manual IPv4"),manual,Btn("Add",()=>{string ip=Net.IP(Net.Num(manual.Text.Trim()));if(!candidates.ContainsKey(ip))candidates[ip]=(string.Empty,"Manual entry");Add(ip,candidates[ip].name,candidates[ip].info,true);manual.Clear();})));
  var seconds=new ComboBox{ItemsSource=new[]{1,2,5,10,30},SelectedItem=watchSeconds,Width=80};top.Children.Add(Row(Label("Ping interval (s)"),seconds));
  var bottom=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};DockPanel.SetDock(bottom,Dock.Bottom);dock.Children.Add(bottom);var ok=Btn("OK — Start / update",()=>{if(!checks.Values.Any(c=>c.IsChecked==true)){MessageBox.Show(popup,"Select at least one address.","CoreyNet");return;}popup.DialogResult=true;});ok.IsDefault=true;ok.Margin=new Thickness(5);bottom.Children.Add(ok);var cancel=new Button{Content="Cancel",IsCancel=true,Padding=new Thickness(9,4,9,4),Margin=new Thickness(5)};bottom.Children.Add(cancel);
  dock.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto});
  if(popup.ShowDialog()!=true)return;
  var chosen=checks.Where(x=>x.Value.IsChecked==true).Select(x=>x.Key).ToHashSet();watchSeconds=(int)(seconds.SelectedItem??1);
  if(monitorCts==null)watches.Clear();else foreach(var w in watches.Where(w=>!chosen.Contains(w.IP)).ToArray()){log.AppendText($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {w.IP}  Removed from monitor\r\n");watches.Remove(w);}
  foreach(var ip in chosen.OrderBy(Net.Num))if(!watches.Any(w=>w.IP==ip)){var w=new WatchRow{IP=ip,Name=candidates[ip].name};int pos=watches.TakeWhile(x=>Net.Num(x.IP)<Net.Num(ip)).Count();watches.Insert(pos,w);}
  if(monitorCts==null)StartMonitor();
 }
 async void StartMonitor(){if(monitorCts!=null||watches.Count==0)return;var source=new CancellationTokenSource();monitorCts=source;var ct=source.Token;log.AppendText($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  Monitoring started\r\n");try{while(!ct.IsCancellationRequested){var snapshot=watches.ToArray();watchStatus.Text=$"Monitoring {snapshot.Length} devices every {watchSeconds}s";var timer=Stopwatch.StartNew();var results=await Task.WhenAll(snapshot.Select(async w=>(w,ms:await Net.PingIP(w.IP))));ct.ThrowIfCancellationRequested();foreach(var (w,ms) in results){if(!watches.Contains(w))continue;var message=w.Sample(ms);if(message!=null)log.AppendText($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {w.IP}  {w.Name}  {message}\r\n");}watchGrid.Items.Refresh();log.ScrollToEnd();var pause=TimeSpan.FromSeconds(watchSeconds)-timer.Elapsed;await Task.Delay(pause>TimeSpan.Zero?pause:TimeSpan.FromMilliseconds(50),ct);}}catch(OperationCanceledException){}catch(Exception e){log.AppendText("Monitoring error: "+e.Message+"\r\n");}finally{foreach(var w in watches)w.Freeze();watchGrid.Items.Refresh();watchStatus.Text="Monitoring stopped";log.AppendText($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  Monitoring stopped\r\n");source.Dispose();monitorCts=null;}}
}
