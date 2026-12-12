namespace CoreyNet;
public static partial class Net {
 public record ConflictResult(string Status,string Evidence);
 // Three independent Windows neighbor resolutions, not three reads of the same cache.
 // A single cache mapping is never treated as proof of a duplicate.
 public static async Task<ConflictResult> CheckConflict(string ip,string initialMac,Adapter adapter,CancellationToken ct){
  const int attempts=3;
  var initial=NeighborStates(adapter);
  if(ip==adapter.IP||Gateways(adapter).Contains(ip)||!initial.TryGetValue(ip,out var neighbor)||
     neighbor.State is "Permanent" or "Unknown"||!ValidMac(neighbor.MAC))
   return new("Not checked","No eligible dynamic neighbor; local address, gateways and static/unknown entries are excluded.");
  var fresh=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
  var errors=new List<uint>();
  var observations=new List<string>();
  for(int i=0;i<attempts;i++){
   ct.ThrowIfCancellationRequested();
   var r=await Task.Run(()=>FreshArp(ip,adapter),ct);
   ct.ThrowIfCancellationRequested();
   if(r.Error==0&&ValidMac(r.MAC)){
    fresh[r.MAC]=fresh.GetValueOrDefault(r.MAC)+1;
    observations.Add(r.MAC);
   }else{errors.Add(r.Error);observations.Add("failed ("+r.Error+")");}
   if(i+1<attempts)await Task.Delay(250,ct);
  }
  var details=string.Join("; ",fresh.Select(x=>x.Key+" ["+Vendor(x.Key)+"] x"+x.Value));
  var evidence="Fresh ARP "+fresh.Values.Sum()+"/"+attempts+"; samples: "+string.Join(", ",observations);
  if(details!="")evidence+="; responders: "+details;
  if(ValidMac(initialMac))evidence+="; earlier scan mapping: "+initialMac+" ["+Vendor(initialMac)+"]";
  if(fresh.Count>1)return new("Possible conflict",evidence);
  if(fresh.Count==1&&ValidMac(initialMac)&&!fresh.ContainsKey(initialMac))return new("MAC changed",evidence+"; earlier mapping may be stale.");
  if(errors.Count>0)return new("Incomplete",evidence);
  return new("No conflict observed",evidence);
 }
}
