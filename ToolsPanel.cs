using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
namespace CoreyNet;

public partial class MainWindow {
    bool toolBusy;
    // All Tools operations are explicit user actions. A single output panel
    // must not be overwritten by a previous asynchronous operation.
    async Task RunToolAsync(string caption,Func<Task<string>> work) {
        if(toolBusy){status.Text="A Tools operation is already running.";return;}
        toolBusy=true;toolOutput.Text=caption+" — running...";
        try {toolOutput.Text=caption+Environment.NewLine+Environment.NewLine+await work();}
        catch(OperationCanceledException){toolOutput.Text=caption+Environment.NewLine+"Timed out (a command may have been transmitted).";}
        catch(Exception e){toolOutput.Text=caption+Environment.NewLine+e.Message;}
        finally{toolBusy=false;}
    }

    void RefreshToolTargets() {
        // Snapshot current scan observations, not the visible grid filter,
        // retained previous rows, or a previously loaded inventory.
        string typed=toolTarget.Text;
        var choices=ToolDiagnostics.TargetChoices(currentObservations.Select(d=>
            new ToolTargetChoice(d.IP,d.Hostname,d.Status,d.Model,d.Vendor)));
        // Rebinding must never select or rewrite a target on its own.
        toolTarget.ItemsSource=choices;
        toolTarget.SelectedIndex=-1;
        toolTarget.Text=typed;
        if(choices.Length==0)
            toolTarget.ToolTip="No current scan results. Type a target IPv4 address, or scan first.";
        else toolTarget.ToolTip="Choose a current-scan IP or type your own. Labels use hostname, model, or MAC vendor; unconfirmed status is shown.";
    }
    // Scope popup sizing/placement to the Tools target selector. The shared
    // ComboBox style and all other dropdowns keep their existing behavior.
    static void ConfigureToolTargetPopup(ComboBox target) {
        target.ApplyTemplate();
        if(target.Template?.FindName("PART_Popup",target) is not Popup popup)return;
        if(popup.Child is FrameworkElement content)content.MaxWidth=440;
        popup.CustomPopupPlacementCallback=(popupSize,targetSize,offset)=>new[]{
            new CustomPopupPlacement(new Point(offset.X,targetSize.Height+offset.Y),PopupPrimaryAxis.Horizontal),
            new CustomPopupPlacement(new Point(offset.X,-popupSize.Height+offset.Y),PopupPrimaryAxis.Horizontal)
        };
        // Prefer below-left, then above-left if vertical space is limited.
        // WPF may still move it horizontally near a monitor's screen edge.
        popup.Placement=PlacementMode.Custom;
    }

    UIElement Tools() {
        var p=new StackPanel();
        var target=toolTarget;
        TextSearch.SetTextPath(target,nameof(ToolTargetChoice.IP));
        target.SetResourceReference(ItemsControl.ItemTemplateProperty,"CNToolTargetItem");
        target.Loaded+=(s,e)=>ConfigureToolTargetPopup(target);
        target.DropDownOpened+=(s,e)=>{
            ConfigureToolTargetPopup(target);
            RefreshToolTargets();
        };
        target.PreviewMouseLeftButtonDown+=(s,e)=>{
            // The editable part is separate from the arrow. Clicking it also
            // offers the current scan list without sacrificing keyboard entry.
            if(!target.IsDropDownOpen && target.Template?.FindName("PART_EditableTextBox",target) is TextBox edit && edit.IsMouseOver)
                target.IsDropDownOpen=true;
        };
        var port=new TextBox{Width=60,Text="80"};
        p.Children.Add(Row(Label("Target IPv4"),target,Label("Port"),port,
            Btn("Ping",()=>Run("ping.exe",target.Text)),Btn("Traceroute",()=>Run("tracert.exe",target.Text)),
            Btn("DNS",()=>Run("nslookup.exe",target.Text)),Btn("TCP test",async()=>{
                if(!ToolDiagnostics.TryEndpoint(target.Text,port.Text,out var ip,out int pt)){toolOutput.Text="Enter a valid IPv4 address and port (1–65535).";return;}
                if(adapter.SelectedItem is not Adapter a){toolOutput.Text="Select adapter";return;}
                await RunToolAsync($"TCP test {ip}:{pt}",async()=>
                    await Net.Port(ip.ToString(),pt,a.IP,CancellationToken.None)?"TCP connected":"TCP connection failed or timed out");
            })));
        p.Children.Add(Row(Btn("ARP table",()=>Run("arp.exe","-a")),Btn("Routes",()=>Run("route.exe","print")),
            Btn("Connections",()=>Run("netstat.exe","-ano")),Btn("NIC information",()=>Run("ipconfig.exe","/all")),
            Btn("DNS cache",()=>Run("ipconfig.exe","/displaydns")),Btn("Export output",()=>SaveText(toolOutput.Text,"Text|*.txt"))));

        var cmd=new TextBox{Width=350,BorderThickness=new Thickness(0),ToolTip="Only this editable command text is transmitted. Use the target and port fields above."};
        // Static label INSIDE the command field's border, not a watermark in
        // TextBox.Text. It never becomes part of ASCII or HEX payloads.
        var commandBox=new Border{BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(3),Padding=new Thickness(4,2,4,2)};
        commandBox.SetResourceReference(Border.BackgroundProperty,"CNSurface");
        commandBox.SetResourceReference(Border.BorderBrushProperty,"CNEdge");
        var commandStack=new StackPanel();
        var hint=new TextBlock{Text="Uses target IPv4 address",Margin=new Thickness(4,1,4,1)};
        hint.SetResourceReference(TextBlock.ForegroundProperty,"CNMuted");
        commandStack.Children.Add(hint);commandStack.Children.Add(cmd);commandBox.Child=commandStack;
        var udp=new CheckBox{Content="UDP"};
        var hex=new CheckBox{Content="HEX"};
        var ending=new ComboBox{Width=80,ItemsSource=new[]{"None","CR","LF","CRLF"},SelectedIndex=0};
        var destination=new TextBlock{TextWrapping=TextWrapping.Wrap,MaxWidth=275,VerticalAlignment=VerticalAlignment.Center};
        void UpdateDestination() {
            string protocol=udp.IsChecked==true?"UDP":"TCP";
            destination.Text=ToolDiagnostics.TryEndpoint(target.Text,port.Text,out var ip,out var pt)
                ? $"{protocol} → {ip}:{pt}" : $"{protocol} — enter target IPv4 and port";
            ending.IsEnabled=hex.IsChecked!=true;
        }
        // ComboBox.Text is the actual editable address, even when item labels
        // contain hostnames/statuses. Track it directly, not SelectedItem.
        var textDescriptor=DependencyPropertyDescriptor.FromProperty(ComboBox.TextProperty,typeof(ComboBox));
        EventHandler changed=(s,e)=>UpdateDestination();
        textDescriptor?.AddValueChanged(target,changed);
        Closed+=(s,e)=>textDescriptor?.RemoveValueChanged(target,changed);
        port.TextChanged+=(s,e)=>UpdateDestination();
        udp.Checked+=(s,e)=>UpdateDestination();udp.Unchecked+=(s,e)=>UpdateDestination();
        hex.Checked+=(s,e)=>UpdateDestination();hex.Unchecked+=(s,e)=>UpdateDestination();
        UpdateDestination();

        var send=Btn("Send",async()=>{
            if(toolBusy){status.Text="A Tools operation is already running.";return;}
            if(!ToolDiagnostics.TryEndpoint(target.Text,port.Text,out var ip,out int pt)){
                toolOutput.Text="Enter a valid IPv4 address and port (1–65535).";return;
            }
            bool useUdp=udp.IsChecked==true;
            // Capture destination, protocol and bytes BEFORE awaiting any I/O.
            byte[] data;
            try {
                data=hex.IsChecked==true?Convert.FromHexString(cmd.Text.Replace(" ",""))
                    :Encoding.ASCII.GetBytes(cmd.Text+(ending.SelectedIndex switch{1=>"\r",2=>"\n",3=>"\r\n",_=>""}));
            }catch(FormatException e){toolOutput.Text="Invalid HEX: "+e.Message;return;}
            string caption=$"{(useUdp?"UDP":"TCP")} command to {ip}:{pt} ({data.Length} bytes)";
            await RunToolAsync(caption,async()=>{
                using var ct=new CancellationTokenSource(3000);byte[] reply;
                if(useUdp){
                    using var c=new UdpClient();c.Connect(ip,pt);
                    await c.SendAsync(data,data.Length);reply=(await c.ReceiveAsync(ct.Token)).Buffer;
                }else{
                    using var c=new TcpClient();await c.ConnectAsync(ip,pt,ct.Token);
                    using var stream=c.GetStream();await stream.WriteAsync(data,ct.Token);
                    var b=new byte[8192];int n=await stream.ReadAsync(b,ct.Token);reply=b[..n];
                }
                return Encoding.ASCII.GetString(reply)+"\r\nHEX: "+Convert.ToHexString(reply);
            });
        });
        p.Children.Add(Row(Label("Command sender"),commandBox,udp,hex,ending,send,destination));
        return Layout(p,toolOutput);
    }

    void RunForDevice(Device d,string exe) {
        if(!ToolDiagnostics.TryTarget(d.IP,out var ip)){status.Text="Invalid IPv4 address";return;}
        toolTarget.IsDropDownOpen=false;toolTarget.SelectedIndex=-1;toolTarget.Text=ip.ToString();
        mainTabs.SelectedIndex=4;Run(exe,ip.ToString());
    }
    async void Run(string exe,string arg) {
        if(exe is "ping.exe" or "tracert.exe" or "nslookup.exe") {
            if(!ToolDiagnostics.TryTarget(arg,out var ip)){toolOutput.Text="Enter a valid target IPv4 address.";return;}
            arg=ip.ToString();
            if(exe=="ping.exe"){
                await RunToolAsync("ICMP diagnostic",()=>ToolDiagnostics.PingAsync(ip));
                return;
            }
        }
        await RunToolAsync($"{exe} {arg}",async()=>{
            var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,exe)){
                UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
            psi.ArgumentList.Add(arg);
            using var proc=Process.Start(psi)??throw new InvalidOperationException("Could not start diagnostic.");
            var stdout=proc.StandardOutput.ReadToEndAsync();var stderr=proc.StandardError.ReadToEndAsync();
            await proc.WaitForExitAsync();
            return await stdout+"\r\n"+await stderr;
        });
    }
}
