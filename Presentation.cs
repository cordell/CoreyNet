using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Data;
using System.Globalization;
using Microsoft.Win32;
namespace CoreyNet;
public partial class MainWindow {
 readonly ComboBox portMode=new(){ItemsSource=new[]{"Legacy","Common","AV","Custom"},SelectedIndex=0,MinWidth=105};
 readonly TextBox customPorts=new(){Width=250};
 int[]? GetPortSelection(){switch(portMode.SelectedItem as string){case "Common":return new[]{22,23,80,135,139,443,445,554,8080,8443};case "AV":return PortFingerprints.AvPorts();case "Custom":var parts=customPorts.Text.Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);if(parts.Length==0||parts.Length>64||parts.Any(x=>!int.TryParse(x,out int n)||n<1||n>65535))throw new Exception("Enter 1–64 comma-separated TCP ports from 1 to 65535 in Settings.");return parts.Select(int.Parse).Distinct().ToArray();default:return null;}}
 record ColumnLayout(string Header,int Index,double Width);
 static double DefaultColumnWidth(string header)=>header switch{"IP address"=>125,"Hostname"=>165,"Method"=>85,"MAC"=>150,"Vendor"=>185,"Device manufacturer"=>175,"Device type"=>145,"Model / identity"=>250,"Ping"=>75,"Ports"=>115,"Status"=>115,"IP conflict"=>165,"Conflict evidence"=>360,"Evidence"=>220,"Neighbor state"=>135,"Last confirmed seen"=>175,"Advertised service"=>240,"Alias"=>130,"Room"=>85,"Notes"=>200,_=>120};
 ColumnLayout[] CaptureColumnLayout()=>grid.Columns.Select(c=>new ColumnLayout(c.Header?.ToString()??"",c.DisplayIndex,c.Width.IsAbsolute?c.Width.Value:c.ActualWidth)).ToArray();
 void RestoreColumnLayout(ColumnLayout[]? layout){if(layout==null)return;foreach(var x in layout){var c=grid.Columns.FirstOrDefault(col=>Equals(col.Header,x.Header));if(c!=null&&double.IsFinite(x.Width)&&x.Width>=42&&x.Width<=4000)c.Width=new DataGridLength(x.Width);}int index=0;foreach(var x in layout.OrderBy(x=>x.Index).GroupBy(x=>x.Header).Select(g=>g.First())){var c=grid.Columns.FirstOrDefault(col=>Equals(col.Header,x.Header));if(c!=null)c.DisplayIndex=index++;}}
 void ResetColumns(){for(int i=0;i<grid.Columns.Count;i++){var c=grid.Columns[i];c.DisplayIndex=i;c.Width=new DataGridLength(DefaultColumnWidth(c.Header?.ToString()??""));c.Visibility=Visibility.Visible;}}
 static Brush B(string color)=>(Brush)new BrushConverter().ConvertFromString(color)!;
 readonly CheckBox largerText=new(){Content="Larger text (16 px)"};
 static void ApplyWindowPalette(Window w,bool dark,bool large=false){
  var bg=B(dark?"#192633":"#F3F7FB");var surface=B(dark?"#223345":"#FFFFFF");var elevated=B(dark?"#314960":"#E4EDF5");var fg=B(dark?"#F5F1E8":"#182C3D");var edge=B(dark?"#67809A":"#92A9BF");var selection=B(dark?"#315F83":"#C5DDF1");var hover=B(dark?"#3A5671":"#D7E8F6");var accent=B(dark?"#8CC6F6":"#2369A0");
  w.Background=bg;w.Foreground=fg;w.FontFamily=new FontFamily("Segoe UI");w.FontSize=large?16:14;var r=w.Resources;
  r["CNBackground"]=bg;r["CNSurface"]=surface;r["CNElevated"]=elevated;r["CNText"]=fg;r["CNEdge"]=edge;r["CNSelected"]=selection;r["CNHover"]=hover;r["CNAccent"]=accent;r["CNThumb"]=B(dark?"#6787A5":"#97B2CA");r["CNCheckText"]=fg;r["CNMuted"]=B(dark?"#AABBCD":"#586D80");r["CNFontSize"]=w.FontSize;
  r[SystemColors.WindowBrushKey]=surface;r[SystemColors.WindowTextBrushKey]=fg;r[SystemColors.ControlBrushKey]=elevated;r[SystemColors.ControlTextBrushKey]=fg;r[SystemColors.ControlDarkBrushKey]=edge;r[SystemColors.HighlightBrushKey]=selection;r[SystemColors.HighlightTextBrushKey]=fg;r[SystemColors.InactiveSelectionHighlightBrushKey]=selection;r[SystemColors.InactiveSelectionHighlightTextBrushKey]=fg;r[SystemColors.MenuBrushKey]=surface;r[SystemColors.MenuTextBrushKey]=fg;r[SystemColors.GrayTextBrushKey]=B(dark?"#AABBCD":"#586D80");
  if(r.MergedDictionaries.Count==0)r.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/CoreyNet;component/Theme.xaml",UriKind.Relative)});
 }
 void ApplyTheme(){bool dark=darkMode.IsChecked==true;bool large=largerText.IsChecked==true;ApplyWindowPalette(this,dark,large);foreach(var g in new[]{grid,watchGrid}){
  g.Background=B(dark?"#192633":"#FFFFFF");g.RowBackground=B(dark?"#223345":"#FFFFFF");g.AlternatingRowBackground=B(dark?"#2B3E52":"#EDF5FC");g.Foreground=B(dark?"#F5F1E8":"#182C3D");g.FontSize=large?16:14;g.RowHeight=large?32:28;g.ColumnHeaderHeight=large?38:34;g.HorizontalGridLinesBrush=B(dark?"#435C72":"#C6D7E6");g.VerticalGridLinesBrush=g.HorizontalGridLinesBrush;g.GridLinesVisibility=DataGridGridLinesVisibility.All;
  var rowStyle=new Style(typeof(DataGridRow));rowStyle.Setters.Add(new Setter(Control.ForegroundProperty,g.Foreground));if(g==grid){var conflict=new DataTrigger{Binding=new Binding("ConflictStatus"),Value="Possible conflict"};conflict.Setters.Add(new Setter(Control.BackgroundProperty,B(dark?"#63333A":"#FDE3E3")));rowStyle.Triggers.Add(conflict);}g.RowStyle=rowStyle;
  var headerStyle=new Style(typeof(DataGridColumnHeader));headerStyle.Setters.Add(new Setter(Control.BackgroundProperty,B(dark?"#314960":"#DFEBF5")));headerStyle.Setters.Add(new Setter(Control.ForegroundProperty,g.Foreground));headerStyle.Setters.Add(new Setter(Control.FontSizeProperty,g.FontSize));headerStyle.Setters.Add(new Setter(Control.FontWeightProperty,FontWeights.SemiBold));headerStyle.Setters.Add(new Setter(Control.BorderBrushProperty,B(dark?"#67809A":"#92A9BF")));headerStyle.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(0,0,1,1)));headerStyle.Setters.Add(new Setter(DataGridColumnHeader.SeparatorBrushProperty,B(dark?"#67809A":"#92A9BF")));headerStyle.Setters.Add(new Setter(DataGridColumnHeader.SeparatorVisibilityProperty,Visibility.Visible));headerStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(7,4,7,4)));headerStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Left));g.ColumnHeaderStyle=headerStyle;
  foreach(var c in g.Columns.OfType<DataGridTextColumn>()){var style=new Style(typeof(TextBlock));style.Setters.Add(new Setter(TextBlock.MarginProperty,new Thickness(5,0,5,0)));style.Setters.Add(new Setter(TextBlock.VerticalAlignmentProperty,VerticalAlignment.Center));style.Setters.Add(new Setter(TextBlock.FontSizeProperty,g.FontSize));style.Setters.Add(new Setter(TextBlock.TextTrimmingProperty,TextTrimming.CharacterEllipsis));style.Setters.Add(new Setter(FrameworkElement.ToolTipProperty,new Binding(c.Binding is Binding binding?binding.Path.Path:""){Converter=NonBlankToolTip.Instance,FallbackValue=null,TargetNullValue=null}));if(g==grid&&(Equals(c.Header,"Status")||Equals(c.Header,"IP conflict")))style.Setters.Add(new Setter(TextBlock.ForegroundProperty,new Binding(Equals(c.Header,"Status")?"Status":"ConflictStatus"){Converter=StatusColor(dark)}));c.ElementStyle=style;}
 }}
 // A blank string is still tooltip content in WPF. Return null instead,
 // including when virtualized grid cells are reused for empty values.
 sealed class NonBlankToolTip:IValueConverter {
  public static readonly NonBlankToolTip Instance=new();
  public object Convert(object value,Type targetType,object parameter,CultureInfo culture)=>
   value==null||ReferenceEquals(value,DependencyProperty.UnsetValue)||string.IsNullOrWhiteSpace(value.ToString())?null!:value;
  public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>Binding.DoNothing;
 }
 sealed class DeviceTypeDisplay:IValueConverter {
  public object Convert(object value,Type targetType,object parameter,CultureInfo culture){if(value is not string text||text=="")return "";string glyph=text.Split(' ')[0] switch{"Router"=>"↔","Network"=>"↔","Computer"=>"▣","Media"=>"▶","TV"=>"▣","Audio"=>"♫","Microphone"=>"♫","Camera"=>"▣","Encoder"=>"⇥","Decoder"=>"⇤","AV"=>"◆","IoT"=>"◇","Smart"=>"◇",_=>"•"};return glyph+"  "+text;}
  public object ConvertBack(object value,Type targetType,object parameter,CultureInfo culture)=>Binding.DoNothing;
 }
 static void IdentifyLocal(Device d){d.DeviceType="Computer";d.IdentityEvidence="Local adapter / Windows system information";try{using var key=Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");var vendor=key?.GetValue("SystemManufacturer") as string;var model=key?.GetValue("SystemProductName") as string;if(!string.IsNullOrWhiteSpace(vendor))d.Manufacturer=vendor;var value=string.Join(" ",new[]{vendor,model}.Where(x=>!string.IsNullOrWhiteSpace(x)));if(value!="")d.Model=value;}catch{}}
}
