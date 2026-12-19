using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
namespace CoreyNet;
public partial class MainWindow {
 readonly CheckBox showCached=new(){Content="Cached",IsChecked=true},showUnreachable=new(){Content="Unreachable",IsChecked=true},showPrevious=new(){Content="Previously seen",IsChecked=false},showAgedCache=new(){Content="Aged cache",IsChecked=true};
 readonly ComboBox retention=new(){ItemsSource=new[]{"Next scan","5 minutes","15 minutes","30 minutes","1 hour","24 hours","Session"},SelectedIndex=2,MinWidth=115};
 readonly TextBlock visibilityCount=new(){Text="0 visible / 0 total"};
 // A cache-only re-observation never advances its age. Age records stay
 // within this network scope until fresh confirmation or a scope reset.
 readonly Dictionary<string,(DateTimeOffset first,DateTimeOffset? confirmed)> ages=new();
 // The latest scan is an observation snapshot, not retained history.
 readonly HashSet<Device> currentObservations=new();
 readonly HashSet<Device> agedObservations=new();
 string? scopeKey; Adapter? scopeAdapter; bool scopeChanged; bool closingRetention; bool scanInProgress;
 readonly System.Windows.Threading.DispatcherTimer retentionTimer=new(){Interval=TimeSpan.FromSeconds(2)};
 string AgeKey(Device d)=>d.IP+"|"+(Net.ValidMac(d.MAC)?d.MAC:"");
 bool IsSaved(Device d)=>d.Status=="Saved / unverified";
 int RetentionMinutes()=>retention.SelectedIndex switch{0=>0,1=>5,3=>30,4=>60,5=>1440,6=>-1,_=>15};
 void Stamp(Device d,bool confirmed=false){var now=DateTimeOffset.UtcNow;string key=AgeKey(d);if(!ages.TryGetValue(key,out var age))age=(now,null);
  if(confirmed)age=(age.first,now);ages[key]=age;d.FirstObserved=age.first;d.LastConfirmed=age.confirmed;
 }
 bool AgeLimitReached(Device d){
  if(d.Status=="Online"||d.Status=="ARP reachable"||IsSaved(d))return false;
  int minutes=RetentionMinutes();if(minutes<0)return false;
  // Next scan expires absent history, never a row reported by this scan.
  if(minutes==0)return !currentObservations.Contains(d);
  var since=d.LastConfirmed??d.FirstObserved;
  return since.HasValue&&DateTimeOffset.UtcNow-since.Value>=TimeSpan.FromMinutes(minutes);
 }
 bool ExpiredHistory(Device d)=>!currentObservations.Contains(d)&&AgeLimitReached(d);
 bool AgedCurrent(Device d)=>currentObservations.Contains(d)&&AgeLimitReached(d);
 void UpdateAgeLabels(){agedObservations.Clear();foreach(var d in devices){bool aged=AgedCurrent(d);if(aged)agedObservations.Add(d);d.RetentionState=aged?"Aged cache — current scan":currentObservations.Contains(d)?"Current scan":IsSaved(d)?"Saved inventory":"History";}}
 bool DisplayDevice(Device d)=> !ExpiredHistory(d)&&(!AgedCurrent(d)||showAgedCache.IsChecked==true)&&(d.Status switch{"Cached"=>showCached.IsChecked==true,"Unreachable"=>showUnreachable.IsChecked==true,"Previously seen"=>showPrevious.IsChecked==true,_=>true})&&string.Join(" ",d.IP,d.Hostname,d.MAC,d.Vendor,d.Manufacturer,d.DeviceType,d.Model,d.Advertised,d.Alias,d.Room,d.Notes,d.Status,d.Evidence,d.ConflictStatus,d.ConflictEvidence,d.Ports,d.IdentityEvidence).Contains(filter.Text,StringComparison.OrdinalIgnoreCase);
 void RefreshVisibility(){if(CollectionViewSource.GetDefaultView(devices) is System.ComponentModel.IEditableCollectionView e&&(e.IsEditingItem||e.IsAddingNew))return;CollectionViewSource.GetDefaultView(devices).Refresh();UpdateVisibilityCount();}
 void UpdateVisibilityCount(){int visible=devices.Count(DisplayDevice);int aged=devices.Count(AgedCurrent);visibilityCount.Text=$"{visible} visible / {devices.Count} total ({devices.Count-visible} hidden)"+(aged>0?$" | {aged} aged cache":"");}
 void ClearTemporary(string message){scopeChanged=true;toolTarget.IsDropDownOpen=false;toolTarget.ItemsSource=null;saveAuto.IsChecked=false;scanCts?.Cancel();monitorCts?.Cancel();ages.Clear();currentObservations.Clear();agedObservations.Clear();grid.CancelEdit(DataGridEditingUnit.Cell);grid.CancelEdit(DataGridEditingUnit.Row);foreach(var d in devices.Where(d=>!IsSaved(d)).ToArray())devices.Remove(d);watches.Clear();scopeKey=null;scopeAdapter=null;RefreshVisibility();status.Text=message;}
 void BeginNetworkScope(Adapter a){string? key=Net.NetworkKey(a);if(key==null)throw new Exception("Selected adapter is no longer connected or its IPv4 configuration changed. Refresh adapters.");if(scopeKey!=null&&scopeKey!=key&&!ScopeStillValid())ClearTemporary("Network changed — temporary inventory cleared");scopeAdapter=a;scopeKey=key;scopeChanged=false;}
 bool ScopeStillValid(){if(scopeAdapter==null||scopeKey==null)return false;string? key=Net.NetworkKey(scopeAdapter);if(key==scopeKey)return true;
  // Learning a previously unknown gateway MAC is not a network transition.
  if(key!=null&&scopeKey.Contains(":?")&&key.Split('|').Length==4&&scopeKey.Split('|').Length==4){var old=scopeKey.Split('|');var fresh=key.Split('|');if(old.Take(3).SequenceEqual(fresh.Take(3))&&old[3].Split(',').Select(x=>x.Split(':')[0]).SequenceEqual(fresh[3].Split(',').Select(x=>x.Split(':')[0]))&&old[3].Split(',').All(x=>x.EndsWith(":?")||fresh[3].Split(',').Contains(x))){scopeKey=key;return true;}}
  return false;
 }
 void OnNetworkAddressChanged(object? sender,EventArgs e){if(closingRetention)return;Dispatcher.BeginInvoke(new Action(()=>{if(closingRetention||scopeAdapter==null)return;ClearTemporary("Network address change — temporary inventory cleared; refresh adapters and scan again");}));}
 void StartRetention(){foreach(var c in new[]{showCached,showUnreachable,showPrevious,showAgedCache}){c.Checked+=(s,e)=>RefreshVisibility();c.Unchecked+=(s,e)=>RefreshVisibility();}retention.SelectionChanged+=(s,e)=>{if(!scanInProgress)PruneTemporary();};devices.CollectionChanged+=(s,e)=>UpdateVisibilityCount();retentionTimer.Tick+=(s,e)=>{if(scopeAdapter!=null&&!ScopeStillValid()){ClearTemporary("Network changed — temporary inventory cleared; refresh adapters");return;}if(!scanInProgress)PruneTemporary();};retentionTimer.Start();NetworkChange.NetworkAddressChanged+=OnNetworkAddressChanged;NetworkChange.NetworkAvailabilityChanged+=OnAvailabilityChanged;Closing+=(s,e)=>{closingRetention=true;retentionTimer.Stop();NetworkChange.NetworkAddressChanged-=OnNetworkAddressChanged;NetworkChange.NetworkAvailabilityChanged-=OnAvailabilityChanged;};}
 void OnAvailabilityChanged(object? sender,NetworkAvailabilityEventArgs e)=>OnNetworkAddressChanged(sender,e);
 void PruneTemporary(){if(CollectionViewSource.GetDefaultView(devices) is System.ComponentModel.IEditableCollectionView e&&(e.IsEditingItem||e.IsAddingNew))return;var expired=devices.Where(ExpiredHistory).ToArray();foreach(var d in expired)devices.Remove(d);var agedNow=devices.Where(AgedCurrent).ToHashSet();bool changed=!agedObservations.SetEquals(agedNow);UpdateAgeLabels();if(expired.Length>0||changed)RefreshVisibility();}
 static IValueConverter StatusColor(bool dark)=>new StatusBrush(dark);
 sealed class StatusBrush(bool dark):IValueConverter {
  public object Convert(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>B((value as string) switch{"Online"=>dark?"#86EFAC":"#146534","ARP reachable"=>dark?"#67E8F9":"#075985","Cached"=>dark?"#FCD34D":"#805600","Unreachable" or "Possible conflict"=>dark?"#FCA5A5":"#A32020","MAC changed" or "Incomplete"=>dark?"#FCD34D":"#805600","Previously seen"=>dark?"#AABBCD":"#586D80",_=>dark?"#F5F1E8":"#182C3D"});
  public object ConvertBack(object value,Type targetType,object parameter,System.Globalization.CultureInfo culture)=>Binding.DoNothing;
 }
}
