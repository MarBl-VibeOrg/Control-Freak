using System.IO;
using System;

using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Screen=System.Windows.Forms.Screen;
[assembly:System.Reflection.AssemblyTitle("Control Freak")]
[assembly:System.Reflection.AssemblyProduct("Control Freak")]
[assembly:System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.1.0.0")]

[ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Devices {
 void List(int flow,uint state,out Collection list);
 void Default(int flow,int role,out Device dev);
}
[ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Collection { void Count(out uint count); void Item(uint i,out Device dev); }
[ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Device {
 void Activate(ref Guid id,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object obj);
 void Properties(int mode,out Props store);
 void Id([MarshalAs(UnmanagedType.LPWStr)]out string id);
}
[StructLayout(LayoutKind.Sequential)] struct Key { public Guid guid; public uint index; }
[StructLayout(LayoutKind.Explicit,Size=24)] struct Value { [FieldOffset(0)] public ushort type; [FieldOffset(8)] public IntPtr ptr; }
[ComImport,Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Props { void Count(); void At(); void Read(ref Key key,out Value val); }
[ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Volume {
 void Register();void Unregister();void Count();void Db();
 void Set(float n,IntPtr ctx);void GetDb();void Get(out float n);
 void A();void B();void C();void D();
 void Mute([MarshalAs(UnmanagedType.Bool)]bool m,IntPtr ctx);
 void Muted([MarshalAs(UnmanagedType.Bool)]out bool m);
}
// Windows' undocumented policy interface. Only change normal playback roles.
[ComImport,Guid("F8679F50-850A-41CF-9C72-430F290290C8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Policy {
 void A();void B();void C();void D();void E();void F();void G();void H();void I();void J();
 void Switch([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
}
class Output {
 public string Id,Name;
 public override string ToString(){return Name;}
}
class ControlFreak : Window {
 readonly DispatcherTimer sampleDelay=new DispatcherTimer();
 readonly System.Media.SoundPlayer sample=new System.Media.SoundPlayer(BuildChime());
 static MemoryStream BuildChime(){
  const int rate=44100, count=rate*28/100;
  var stream=new MemoryStream();
  var writer=new BinaryWriter(stream);
  writer.Write(0x46464952);writer.Write(36+count*2);writer.Write(0x45564157);
  writer.Write(0x20746d66);writer.Write(16);writer.Write((short)1);writer.Write((short)1);
  writer.Write(rate);writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
  writer.Write(0x61746164);writer.Write(count*2);
  for(int i=0;i<count;i++){
   double t=(double)i/rate;
   double envelope=Math.Min(1,t/.008)*Math.Exp(-12*t)*Math.Min(1,(count-i)/1100.0);
   double phase=2*Math.PI*660*t;
   writer.Write((short)(11500*envelope*(Math.Sin(phase)+.24*Math.Sin(phase*1.5))));
  }
  writer.Flush();stream.Position=0;return stream;
 }
 [ComImport,Guid("1CB9AD4C-DBFA-4c32-B178-C2F568A703B2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface AudioClient {
  void Initialize(int mode,uint flags,long duration,long period,ref Pcm format,IntPtr session);
  void BufferSize(out uint frames);void Latency();void Padding();void Supported();void Mix();void Period();
  void Start();void Stop();void Reset();void EventHandle();
  void GetService(ref Guid id,out RenderClient renderer);
 }
 [ComImport,Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface RenderClient {void GetBuffer(uint frames,out IntPtr buffer);void ReleaseBuffer(uint frames,uint flags);}
 [StructLayout(LayoutKind.Sequential,Pack=2)]
 struct Pcm {public ushort tag,channels;public uint rate,bytes;public ushort block,bits,extra;}
 readonly DispatcherTimer routeTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
 string requested;
 int tries,confirmed;
 AudioClient previewClient;
 RenderClient previewRender;
 void CancelRoute(){
  routeTimer.Stop();requested=null;
  if(previewRender!=null){Marshal.ReleaseComObject(previewRender);previewRender=null;}
  if(previewClient!=null){
   try{previewClient.Stop();}catch(COMException){}
   Marshal.ReleaseComObject(previewClient);previewClient=null;
  }
 }
 void QueueRoute(string target){
  CancelRoute();requested=target;tries=confirmed=0;
  routeTimer.Interval=TimeSpan.FromMilliseconds(150);routeTimer.Start();
 }
 void RouteTick(object sender,EventArgs args){
  if(requested==null||++tries>32){CancelRoute();return;}
  Device d=null;
  try{
   d=Default(0);string actual;d.Id(out actual);
   if(actual!=requested){confirmed=0;return;}
   if(++confirmed<2)return;
   // Open the verified endpoint directly so per-app routing cannot redirect this chime.
   Guid iid=typeof(AudioClient).GUID;object client;
   d.Activate(ref iid,23,IntPtr.Zero,out client);previewClient=(AudioClient)client;
   var format=new Pcm{tag=1,channels=1,rate=44100,bytes=88200,block=2,bits=16};
   previewClient.Initialize(0,0x80000000u,4000000,0,ref format,IntPtr.Zero);
   iid=typeof(RenderClient).GUID;previewClient.GetService(ref iid,out previewRender);
   byte[] wav=BuildChime().ToArray();
   uint frames=(uint)(wav.Length-44)/2;
   IntPtr buffer;previewRender.GetBuffer(frames,out buffer);
   Marshal.Copy(wav,44,buffer,wav.Length-44);
   previewRender.ReleaseBuffer(frames,0);previewClient.Start();
   requested=null;routeTimer.Interval=TimeSpan.FromMilliseconds(650);
  }catch(Exception ex){
   if(!(ex is COMException || ex is UnauthorizedAccessException || ex is InvalidCastException))throw;
   string pending=requested;CancelRoute();requested=pending;confirmed=0;
   if(tries<32)routeTimer.Start();
  }finally{if(d!=null)Marshal.ReleaseComObject(d);}
 }
 void SetupPreview(){
  routeTimer.Tick+=RouteTick;
  sampleDelay.Tick+=delegate{
   if(slider.IsMouseCaptureWithin)return;
   sampleDelay.Stop();
   try{sample.Play();}catch(InvalidOperationException){}catch(IOException){}
  };
  slider.ValueChanged+=delegate{
   if(syncing)return;CancelRoute();
   sampleDelay.Stop();
   Safe(()=>{
    WithVolume(0,v=>v.Set((float)(slider.Value/100),IntPtr.Zero));
    number.Text=Math.Round(slider.Value)+"%";
    sampleDelay.Interval=TimeSpan.FromMilliseconds(slider.IsMouseCaptureWithin?80:230);
    sampleDelay.Start();
   });
  };
  slider.LostMouseCapture+=delegate{
   if(sampleDelay.IsEnabled)sampleDelay.Interval=TimeSpan.FromMilliseconds(40);
  };
  Closing+=delegate{sampleDelay.Stop();CancelRoute();sample.Dispose();};
 }
readonly string statePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Control Freak","layout.txt");
bool ready;
void SaveLayout(){
 if(!ready||!placed)return;
 try{
  Directory.CreateDirectory(Path.GetDirectoryName(statePath));
  File.WriteAllLines(statePath,new[]{right.ToString(),bottom.ToString(),details.Visibility.ToString(),mixer.Visibility.ToString()});
 }catch(IOException){}catch(UnauthorizedAccessException){}
}
void RestoreLayout(){
 bool show=true,mix=true;
 try{
  var lines=File.ReadAllLines(statePath);
  int x,y;
  if(lines.Length==4&&int.TryParse(lines[0],out x)&&int.TryParse(lines[1],out y)){
   right=x;bottom=y;placed=true;
   show=lines[2]=="Visible";mix=lines[3]=="Visible";
  }
 }catch(IOException){}catch(UnauthorizedAccessException){}
 if(!show)Expand(false);
 if(mix)ToggleMixer();
 ready=true;
}
void StyleControls(){
 string xml=@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
 <ControlTemplate x:Key='Rail' TargetType='RepeatButton'>
  <Grid Background='Transparent'><Border Height='5' CornerRadius='2.5' Background='{TemplateBinding Background}'/></Grid>
 </ControlTemplate>
 <Style TargetType='Slider'>
  <Setter Property='Height' Value='26'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
   <Grid Background='Transparent'>
    <Border Height='5' CornerRadius='2.5' Background='#394F62'/>
    <Track x:Name='PART_Track'>
     <Track.DecreaseRepeatButton><RepeatButton Background='#7DE6CC' Template='{StaticResource Rail}' Command='Slider.DecreaseLarge' Focusable='False'/></Track.DecreaseRepeatButton>
     <Track.Thumb><Thumb Width='14' Cursor='Hand'><Thumb.Template><ControlTemplate TargetType='Thumb'>
      <Grid Background='Transparent'><Ellipse Width='14' Height='14' Fill='#101D29'/><Ellipse x:Name='Dot' Width='12' Height='12' Fill='#83EBD0'/></Grid>
      <ControlTemplate.Triggers>
       <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Dot' Property='Fill' Value='#CBFFF2'/></Trigger>
       <Trigger Property='IsDragging' Value='True'><Setter TargetName='Dot' Property='Fill' Value='White'/></Trigger>
      </ControlTemplate.Triggers>
     </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
     <Track.IncreaseRepeatButton><RepeatButton Background='Transparent' Template='{StaticResource Rail}' Command='Slider.IncreaseLarge' Focusable='False'/></Track.IncreaseRepeatButton>
    </Track>
   </Grid>
   <ControlTemplate.Triggers><Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.45'/></Trigger></ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='ComboBoxItem'>
  <Setter Property='Foreground' Value='#F0F6FA'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'>
   <Border x:Name='Row' Background='Transparent' Padding='9,8' CornerRadius='6' Margin='0,1'>
    <Grid><TextBlock Text='{Binding}' TextTrimming='CharacterEllipsis' Margin='0,0,20,0'/>
     <Path x:Name='Check' Visibility='Hidden' HorizontalAlignment='Right' VerticalAlignment='Center' Stroke='#7DE6CC' StrokeThickness='2' Data='M0,5 L4,9 L12,0'/>
    </Grid>
   </Border>
   <ControlTemplate.Triggers>
    <Trigger Property='IsSelected' Value='True'><Setter TargetName='Row' Property='Background' Value='#204341'/><Setter Property='Foreground' Value='#91F5DC'/><Setter TargetName='Check' Property='Visibility' Value='Visible'/></Trigger>
    <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Row' Property='Background' Value='#324B5C'/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType='ComboBox'>
  <Setter Property='Foreground' Value='#EFF7FF'/>
  <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>
   <Grid>
    <Border x:Name='Field' Background='#223344' BorderBrush='#394F62' BorderThickness='1' CornerRadius='8'/>
    <TextBlock Text='{Binding SelectedItem,RelativeSource={RelativeSource TemplatedParent},TargetNullValue=No output available}' VerticalAlignment='Center' TextTrimming='CharacterEllipsis' Margin='11,0,32,0'/>
    <Path Stroke='#7DE6CC' StrokeThickness='2' HorizontalAlignment='Right' Margin='0,0,12,0' VerticalAlignment='Center' Data='M0,0 L5,5 L10,0'/>
    <ToggleButton Cursor='Hand' Focusable='False' IsChecked='{Binding IsDropDownOpen,RelativeSource={RelativeSource TemplatedParent},Mode=TwoWay}'>
     <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Background='Transparent'/></ControlTemplate></ToggleButton.Template>
    </ToggleButton>
    <Popup x:Name='PART_Popup' Placement='Bottom' AllowsTransparency='True' IsOpen='{TemplateBinding IsDropDownOpen}' Focusable='False'>
     <Border Width='{Binding ActualWidth,RelativeSource={RelativeSource TemplatedParent}}' Margin='0,3' Padding='4' Background='#172738' CornerRadius='9' BorderBrush='#456070' BorderThickness='1'>
      <ScrollViewer MaxHeight='210' HorizontalScrollBarVisibility='Disabled' VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer>
     </Border>
    </Popup>
   </Grid>
   <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Field' Property='BorderBrush' Value='#62BBAE'/></Trigger>
    <Trigger Property='IsKeyboardFocusWithin' Value='True'><Setter TargetName='Field' Property='BorderBrush' Value='#7DE6CC'/></Trigger>
   </ControlTemplate.Triggers>
  </ControlTemplate></Setter.Value></Setter>
 </Style>
 </ResourceDictionary>";
 Resources.MergedDictionaries.Add((ResourceDictionary)System.Windows.Markup.XamlReader.Parse(xml));
 outputs.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=mixer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)];
 System.Windows.Automation.AutomationProperties.SetName(outputs,"Audio output");
 using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location)){
  Icon=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
 }
}
void StyleScroll(){
 string xaml=@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
 <Setter Property='Width' Value='11'/>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
 <Grid Background='Transparent' Margin='0,3'>
 <Border Background='#263747' Width='4' CornerRadius='2'/>
 <Track x:Name='PART_Track' IsDirectionReversed='True' Orientation='Vertical'>
 <Track.DecreaseRepeatButton><RepeatButton Opacity='0' Command='ScrollBar.PageUpCommand'/></Track.DecreaseRepeatButton>
 <Track.Thumb><Thumb MinHeight='18'><Thumb.Template><ControlTemplate TargetType='Thumb'>
 <Grid Background='Transparent'><Border x:Name='Pill' Background='#62BBAE' Width='5' CornerRadius='3'/></Grid>
 <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Pill' Property='Background' Value='#92FFE0'/><Setter TargetName='Pill' Property='Width' Value='7'/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
 <Track.IncreaseRepeatButton><RepeatButton Opacity='0' Command='ScrollBar.PageDownCommand'/></Track.IncreaseRepeatButton>
 </Track></Grid></ControlTemplate></Setter.Value></Setter></Style>";
 mixer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=(Style)System.Windows.Markup.XamlReader.Parse(xaml);
}
static FrameworkElement AppImage(int pid,string name){
 if(name!="System sounds"){
  try{
   using(var p=Process.GetProcessById(pid))
   using(var icon=System.Drawing.Icon.ExtractAssociatedIcon(p.MainModule.FileName)){
    var source=Imaging.CreateBitmapSourceFromHIcon(icon.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
    source.Freeze();
    var image=new Image{Source=source,Width=21,Height=21};
    RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.HighQuality);
    return image;
   }
  }catch(Exception){}
 }
 return new TextBlock{Text=name=="System sounds"?"\uE995":name.Substring(0,1).ToUpperInvariant(),FontFamily=new FontFamily(name=="System sounds"?"Segoe MDL2 Assets":"Segoe UI"),FontSize=16,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
}
void PaintMute(Strip s,bool muted){
 string tip=(muted?"Unmute ":"Mute ")+s.name;
 s.mute.ToolTip=tip;System.Windows.Automation.AutomationProperties.SetName(s.mute,tip);
 s.mute.Background=muted?red:tile;s.art.Opacity=muted?.58:1;
 s.slash.Visibility=muted?Visibility.Visible:Visibility.Collapsed;
}
 void SetIcon(Button b,string glyph,string hint){b.Content=glyph;b.ToolTip=hint;System.Windows.Automation.AutomationProperties.SetName(b,hint);}
 [DllImport("ole32.dll")] static extern int PropVariantClear(ref Value v);
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RectI rect);
 [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h,int mode);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
 struct RectI {public int l,t,r,b;}
 static object Create(string id){return Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid(id)));}
 Devices audio=(Devices)Create("BCDE0395-E52F-467C-8E3D-C4579291692E");
 static string NameOf(Device d){
  Props p;d.Properties(0,out p);
  Key k=new Key{guid=new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"),index=14};
  Value v;p.Read(ref k,out v);
  try{return v.type==31?Marshal.PtrToStringUni(v.ptr):"Audio device";}
  finally{PropVariantClear(ref v);Marshal.ReleaseComObject(p);}
 }
 Device Default(int flow){Device d;audio.Default(flow,0,out d);return d;}
 Volume Endpoint(int flow){
  Device d=Default(flow);object v;Guid g=typeof(Volume).GUID;
  try{d.Activate(ref g,23,IntPtr.Zero,out v);return (Volume)v;}
  finally{Marshal.ReleaseComObject(d);}
 }
 void WithVolume(int flow,Action<Volume> action){
  Volume v=Endpoint(flow);try{action(v);}finally{Marshal.ReleaseComObject(v);}
 }
 List<Output> Outputs(){
  Collection c;audio.List(0,1,out c);uint n;c.Count(out n);
  var results=new List<Output>();
  try{for(uint i=0;i<n;i++){
   Device d;c.Item(i,out d);
   try{string id;d.Id(out id);results.Add(new Output{Id=id,Name=NameOf(d)});}
   finally{Marshal.ReleaseComObject(d);}
  }}finally{Marshal.ReleaseComObject(c);}
  return results;
 }
 string current;
 void RefreshOutputs(){
  if(outputs.IsDropDownOpen||dragging)return;
  try{
   Device d=Default(0);try{d.Id(out current);}finally{Marshal.ReleaseComObject(d);}
   var all=Outputs();
   syncing=true;outputs.ItemsSource=all;outputs.SelectedItem=all.Find(x=>x.Id==current);
   outputs.ToolTip=outputs.SelectedItem;
  }catch{outputs.ItemsSource=null;current=null;}finally{syncing=false;}
 }
 void Poll(){
  syncing=true;
  try{WithVolume(0,v=>{
   float n;bool mute;v.Get(out n);v.Muted(out mute);
   if(!slider.IsMouseCaptureWithin)slider.Value=Math.Round(n*100);
   slider.IsEnabled=speaker.IsEnabled=true;
   number.Text=Math.Round(n*100)+"%";SetIcon(speaker,mute?"":"",(mute?"Unmute local output":"Mute local output")+" · Right-click to switch output");speaker.Background=mute?red:tile;
  });}catch{slider.IsEnabled=speaker.IsEnabled=false;number.Text="—";}
  finally{syncing=false;}
  try{WithVolume(1,v=>{
   bool m;v.Muted(out m);SetIcon(mic,m?"":"",m?"Microphone off · Click to unmute":"Microphone on · Click to mute");mic.Background=m?red:tile;mic.IsEnabled=true;
  });}catch{mic.IsEnabled=false;SetIcon(mic,"","No microphone available");}
 }
 void Toggle(int flow){if(flow==0){sampleDelay.Stop();CancelRoute();}WithVolume(flow,v=>{bool m;v.Muted(out m);v.Mute(!m,IntPtr.Zero);});Poll();}
 static Brush ColorOf(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
 Brush tile=ColorOf("#293748"),red=ColorOf("#963B4A"),mint=ColorOf("#7DE6CC"),ink=ColorOf("#101D29");
 StackPanel body=new StackPanel(),details=new StackPanel();
 Button speaker,mic,expand;
 Slider slider=new Slider{Minimum=0,Maximum=100,Width=121,VerticalAlignment=VerticalAlignment.Center,IsMoveToPointEnabled=true,ToolTip="Local volume"};
 ComboBox outputs=new ComboBox{Height=33,Margin=new Thickness(3),VerticalContentAlignment=VerticalAlignment.Center};
 bool syncing;
 DispatcherTimer tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(850)};
 void Safe(Action action){try{action();}catch(Exception e){MessageBox.Show(this,e.Message,"Control Freak");}}
 Button Btn(string label,double width,string hint,Action action){
  Button b=new Button{Content=label,Width=width,Height=30,Background=tile,Foreground=Brushes.White,BorderThickness=new Thickness(0),Margin=new Thickness(3),ToolTip=hint,Cursor=Cursors.Hand,FontWeight=FontWeights.SemiBold};
  b.FontFamily=new FontFamily("Segoe MDL2 Assets");b.FontSize=15;SetIcon(b,label,hint);ToolTipService.SetInitialShowDelay(b,220);
  var template=new ControlTemplate(typeof(Button));
  var border=new FrameworkElementFactory(typeof(Border));
  border.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
  border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
  var content=new FrameworkElementFactory(typeof(ContentPresenter));
  content.SetValue(HorizontalAlignmentProperty,HorizontalAlignment.Center);
  content.SetValue(VerticalAlignmentProperty,VerticalAlignment.Center);
  border.AppendChild(content);template.VisualTree=border;b.Template=template;
  b.MouseEnter+=delegate{b.Opacity=.74;};b.MouseLeave+=delegate{b.Opacity=1;};
  b.Click+=delegate{Safe(action);};return b;
 }
 StackPanel Row(StackPanel parent,params UIElement[] elements){
  var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
  foreach(var e in elements)row.Children.Add(e);parent.Children.Add(row);return row;
 }
 IntPtr Handle{get{return new WindowInteropHelper(this).Handle;}}
 bool dragging,placed;
 int right,bottom;
 Screen Target(){
  if(placed)return Screen.FromPoint(new System.Drawing.Point(right-1,bottom-1));
  return Screen.AllScreens.OrderByDescending(s=>s.Bounds.Right).First();
 }
 void Grabbable(FrameworkElement control){
  control.Cursor=Cursors.SizeAll;control.ToolTip="Drag to move panel";
  control.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
   e.Handled=true;dragging=true;
   try{DragMove();}
   finally{
    dragging=false;RectI r;GetWindowRect(Handle,out r);
    right=r.r;bottom=r.b;placed=true;Dock();SaveLayout();
   }
  };
 }
 void Dock(){
  if(dragging||Handle==IntPtr.Zero)return;
  var a=Target().WorkingArea;RectI r;GetWindowRect(Handle,out r);
  if(!placed){right=a.Right-12;bottom=a.Bottom-12;placed=true;}
  int x=Math.Max(a.Left,Math.Min(right,a.Right)-(r.r-r.l));
  int y=Math.Max(a.Top,Math.Min(bottom,a.Bottom)-(r.b-r.t));
  if(x!=r.l||y!=r.t)SetWindowPos(Handle,IntPtr.Zero,x,y,0,0,21);
 }
 TextBlock number=new TextBlock{Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,Width=39,TextAlignment=TextAlignment.Center};
 void Expand(bool open){
  details.Visibility=open?Visibility.Visible:Visibility.Collapsed;
  SetIcon(expand,open?"":"",open?"Collapse panel":"Expand panel");if(open){RefreshOutputs();RefreshMixer();}else ClearMixer();
  SaveLayout();Dispatcher.BeginInvoke(new Action(Dock),DispatcherPriority.ApplicationIdle);
 }

 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
 static IntPtr SettingsFrame(){
  IntPtr frame=IntPtr.Zero;
  while((frame=FindWindowEx(IntPtr.Zero,frame,"ApplicationFrameWindow",null))!=IntPtr.Zero){
   var child=FindWindowEx(frame,IntPtr.Zero,"Windows.UI.Core.CoreWindow",null);
   if(child==IntPtr.Zero)continue;
   int id;GetWindowThreadProcessId(child,out id);
   try{using(var p=Process.GetProcessById(id))if(p.ProcessName=="SystemSettings")return frame;}catch(ArgumentException){}
  }
  return IntPtr.Zero;
 }
 DispatcherTimer moving;
 void Open(string path){
  if(moving!=null)moving.Stop();
  Expand(false);
  Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
  int attempts=0,passes=0;
  moving=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
  moving.Tick+=delegate{
   if(++attempts>35){moving.Stop();return;}
   try{
    IntPtr h=SettingsFrame();
    if(h==IntPtr.Zero || h==Handle)return;
    var a=Target().WorkingArea;
    if(IsIconic(h)||IsZoomed(h))ShowWindow(h,9);
    RectI r;if(!GetWindowRect(h,out r))return;
    int w=Math.Min(a.Width-32,r.r-r.l),height=Math.Min(a.Height-100,r.b-r.t);
    if(w<60||height<50)return;
    {
     w=Math.Min(a.Width-32,Math.Max(w,a.Width*3/5));
     height=Math.Min(a.Height-100,Math.Max(height,a.Height*3/4));
    }
    if(!SetWindowPos(h,IntPtr.Zero,a.Left+(a.Width-w)/2,a.Top+(a.Height-height-70)/2,w,height,0))return;
    SetForegroundWindow(h);if(++passes>=3)moving.Stop();
   }catch{moving.Stop();}
  };moving.Start();
 }
[ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Manager {
 void A();void B();void Sessions(out Sessions list);
}
[ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Sessions {
 void Count(out int n);void Item(int i,[MarshalAs(UnmanagedType.IUnknown)]out object session);
}
[ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Info {
 void State(out int state);void A();void B();void C();void D();void E();void F();void G();void H();void Identifier();
 void Instance([MarshalAs(UnmanagedType.LPWStr)]out string id);void Pid(out int pid);
 [PreserveSig] int SystemSounds();
}
[ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Level {
 void Set(float n,IntPtr context); void Get(out float n);
 void Mute([MarshalAs(UnmanagedType.Bool)]bool muted,IntPtr context);
 void Muted([MarshalAs(UnmanagedType.Bool)]out bool muted);
}
class Strip {
 public StackPanel row;
 public Slider volume;
 public Button mute;public string name;public FrameworkElement art,slash;
 public TextBlock number;
 public Level level;
 public bool updating;
 public void Release(){if(level!=null)Marshal.ReleaseComObject(level);level=null;}
}
Dictionary<string,Strip> strips=new Dictionary<string,Strip>();
StackPanel channels=new StackPanel();
ScrollViewer mixer=new ScrollViewer{MaxHeight=204,Width=296,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Visibility=Visibility.Collapsed};
TextBlock status=new TextBlock{Foreground=Brushes.White,Margin=new Thickness(6)};
Button mixButton;
void ReadStrip(Strip s){
 float n;bool m;s.level.Get(out n);s.level.Muted(out m);
 s.updating=true;
 try{
  if(!s.volume.IsMouseCaptureWithin)s.volume.Value=Math.Round(n*100);
  s.number.Text=s.volume.Value+"%";
  PaintMute(s,m);
 }finally{s.updating=false;}
}
Strip MakeStrip(string name,int pid,Level level){
 var s=new Strip{level=level};
 var label=new TextBlock{Text=name,Width=90,TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=name,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center};
 s.volume=new Slider{Width=106,Minimum=0,Maximum=100,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true,VerticalAlignment=VerticalAlignment.Center};
 System.Windows.Automation.AutomationProperties.SetName(s.volume,name+" volume");
 s.number=new TextBlock{Width=42,Foreground=mint,TextAlignment=TextAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
 s.mute=Btn("",30,name,()=>{bool m;s.level.Muted(out m);s.level.Mute(!m,IntPtr.Zero);ReadStrip(s);});
 s.volume.ValueChanged+=delegate{
  if(s.updating || s.level==null)return;
  s.number.Text=s.volume.Value+"%";
  try{s.level.Set((float)(s.volume.Value/100),IntPtr.Zero);}
  catch(COMException){s.row.IsEnabled=false;}
 };
 s.name=name;s.art=AppImage(pid,name);
 var stack=new Grid{Width=24,Height=24};
 stack.Children.Add(s.art);
 var slash=new Grid();
 foreach(int width in new[]{5,2})slash.Children.Add(new System.Windows.Shapes.Line{X1=2,Y1=22,X2=22,Y2=2,Stroke=width==5?ink:Brushes.White,StrokeThickness=width,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
 s.slash=slash;stack.Children.Add(slash);s.mute.Content=stack;
 s.row=Row(channels,s.mute,label,s.volume,s.number);
 return s;
}
void ClearMixer(){
 foreach(var s in strips.Values){channels.Children.Remove(s.row);s.Release();}
 strips.Clear();
}
void RefreshMixer(){
 if(mixer.Visibility!=Visibility.Visible||details.Visibility!=Visibility.Visible)return;
 var found=new HashSet<string>();
 object manager=null;Sessions list=null;Device device=null;
 try{
  device=Default(0);Guid id=typeof(Manager).GUID;device.Activate(ref id,23,IntPtr.Zero,out manager);
  ((Manager)manager).Sessions(out list);int n;list.Count(out n);
  for(int i=0;i<n;i++){
   object obj=null;
   try{
    list.Item(i,out obj);var info=(Info)obj;int state;info.State(out state);if(state==2)continue;
    string key;info.Instance(out key);Strip s;
    if(!strips.TryGetValue(key,out s)){
     int pid;info.Pid(out pid);string name="System sounds";
     if(info.SystemSounds()!=0){
      try{using(var p=Process.GetProcessById(pid))name=p.ProcessName;}
      catch(ArgumentException){continue;}
     }
     s=MakeStrip(name,pid,(Level)obj);strips.Add(key,s);obj=null;
    }
    ReadStrip(s);found.Add(key);
   }catch(COMException){}catch(InvalidCastException){}
   finally{if(obj!=null)Marshal.ReleaseComObject(obj);}
  }
  status.Text="Play audio to see apps here.";
 }catch(COMException){status.Text="No playback device available.";}
 finally{
  if(list!=null)Marshal.ReleaseComObject(list);
  if(manager!=null)Marshal.ReleaseComObject(manager);
  if(device!=null)Marshal.ReleaseComObject(device);
 }
 foreach(string key in strips.Keys.Where(k=>!found.Contains(k)).ToArray()){
  var s=strips[key];channels.Children.Remove(s.row);s.Release();strips.Remove(key);
 }
 status.Visibility=strips.Count==0?Visibility.Visible:Visibility.Collapsed;
}
void ToggleMixer(){
 bool open=mixer.Visibility!=Visibility.Visible;
 mixer.Visibility=open?Visibility.Visible:Visibility.Collapsed;
 SetIcon(mixButton,"",open?"Hide app mixer":"App mixer");
 mixButton.Background=open?mint:tile;mixButton.Foreground=open?ink:Brushes.White;
 if(open)RefreshMixer();else ClearMixer();SaveLayout();
}
 void SelectOutput(Output choice){
  if(syncing||choice==null||choice.Id==current)return;
  CancelRoute();sampleDelay.Stop();
  Safe(()=>{
   var policy=(Policy)Create("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");
   try{policy.Switch(choice.Id,0);policy.Switch(choice.Id,1);current=choice.Id;QueueRoute(choice.Id);}
   finally{Marshal.ReleaseComObject(policy);}
   Poll();
  });
 }
 void SetupOutputMenu(){
  var menu=new ContextMenu{FontFamily=new FontFamily("Segoe UI"),FontSize=13,MinWidth=230,HasDropShadow=false};
  string xml=@"<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
   <ControlTemplate x:Key='Panel' TargetType='ContextMenu'>
    <Border Background='#172738' CornerRadius='10' Padding='5' BorderBrush='#456070' BorderThickness='1'>
     <ScrollViewer MaxHeight='320' HorizontalScrollBarVisibility='Disabled' VerticalScrollBarVisibility='Auto'><ItemsPresenter/></ScrollViewer>
    </Border>
   </ControlTemplate>
   <ControlTemplate x:Key='Option' TargetType='MenuItem'>
    <Border x:Name='Row' Background='Transparent' CornerRadius='6' Padding='10,8' Margin='0,1'>
     <DockPanel>
      <Path DockPanel.Dock='Right' x:Name='Check' Visibility='Hidden' VerticalAlignment='Center' Margin='14,0,0,0' Stroke='#7DE6CC' StrokeThickness='2' Data='M0,5 L4,9 L12,0'/>
      <TextBlock MaxWidth='320' TextTrimming='CharacterEllipsis' Text='{Binding Header,RelativeSource={RelativeSource TemplatedParent}}'/>
     </DockPanel>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property='IsChecked' Value='True'><Setter TargetName='Row' Property='Background' Value='#204341'/><Setter Property='Foreground' Value='#91F5DC'/><Setter TargetName='Check' Property='Visibility' Value='Visible'/></Trigger>
     <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='Row' Property='Background' Value='#324B5C'/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate>
  </ResourceDictionary>";
  var styles=(ResourceDictionary)System.Windows.Markup.XamlReader.Parse(xml);
  menu.Template=(ControlTemplate)styles["Panel"];
  menu.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)]=mixer.Resources[typeof(System.Windows.Controls.Primitives.ScrollBar)];
  speaker.ContextMenu=menu;
  ContextMenuService.SetShowOnDisabled(speaker,true);
  Action fillMenu=delegate{
   RefreshOutputs();
   menu.Items.Clear();
   foreach(Output device in outputs.Items){
    var entry=new MenuItem{Header=device.Name,IsChecked=device.Id==current,Foreground=Brushes.White,Template=(ControlTemplate)styles["Option"],Cursor=Cursors.Hand};
    entry.Click+=delegate{SelectOutput(device);RefreshOutputs();};
    menu.Items.Add(entry);
   }
   if(menu.Items.Count==0)menu.Items.Add(new MenuItem{Header="No audio outputs available",IsEnabled=false,Foreground=Brushes.LightGray,Template=(ControlTemplate)styles["Option"]});
  };
  speaker.ContextMenuOpening+=delegate{fillMenu();};
  speaker.PreviewMouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e){
   e.Handled=true;
   fillMenu();
   menu.PlacementTarget=speaker;
   menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Top;
   menu.IsOpen=true;
  };
 }
 static readonly string exePath=System.Reflection.Assembly.GetExecutingAssembly().Location;
 static readonly string loginLink=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Control Freak.lnk");
 readonly System.Windows.Controls.Primitives.ToggleButton startup=new System.Windows.Controls.Primitives.ToggleButton();
 static string Shortcut(string path,string target){
  if(target==null&&!File.Exists(path))return "";
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
  dynamic link=null;
  try{
   link=shell.CreateShortcut(path);
   if(target!=null){
    link.TargetPath=target;link.WorkingDirectory=Path.GetDirectoryName(target);
    link.Arguments="";link.Description="Control Freak";link.IconLocation=target+",0";
    link.Save();
   }
   return (string)link.TargetPath;
  }finally{
   if(link!=null)Marshal.ReleaseComObject(link);
   Marshal.ReleaseComObject(shell);
  }
 }
 static bool SameExe(string path){return string.Equals(path,exePath,StringComparison.OrdinalIgnoreCase);}
 static void ChangeStartup(string path,bool enabled){
  if(enabled)Shortcut(path,exePath);
  else if(SameExe(Shortcut(path,null)))File.Delete(path);
  if(enabled!=SameExe(Shortcut(path,null)))throw new IOException("Could not update the Windows Startup shortcut.");
 }
 void ReadStartup(){
  try{
   string target=Shortcut(loginLink,null);
   startup.IsChecked=SameExe(target);
   startup.IsEnabled=true;
   startup.ToolTip=target.Length>0&&!SameExe(target)?"Another copy starts at sign-in. Click to switch to this one.":"Launch this copy when you sign in to Windows";
  }catch(Exception){
   startup.IsEnabled=false;startup.ToolTip="Windows Startup shortcuts are unavailable.";
  }
 }
 void AddStartupSwitch(){
  string xml=@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ToggleButton'>
    <Border x:Name='Row' Background='Transparent' CornerRadius='7' Padding='8,5'>
     <DockPanel>
      <Border DockPanel.Dock='Right' x:Name='Track' Background='#40566A' CornerRadius='9' Width='34' Height='18'>
       <Ellipse x:Name='Knob' Fill='#EEF7F9' Width='12' Height='12' Margin='3,0' HorizontalAlignment='Left'/>
      </Border>
      <TextBlock VerticalAlignment='Center' Foreground='#E4F1F6' Text='Launch at Windows startup'/>
     </DockPanel>
    </Border>
    <ControlTemplate.Triggers>
     <Trigger Property='IsChecked' Value='True'>
      <Setter TargetName='Track' Property='Background' Value='#7DE6CC'/>
      <Setter TargetName='Knob' Property='HorizontalAlignment' Value='Right'/>
      <Setter TargetName='Knob' Property='Fill' Value='#101D29'/>
     </Trigger>
     <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Row' Property='Background' Value='#293748'/></Trigger>
     <Trigger Property='IsEnabled' Value='False'><Setter TargetName='Row' Property='Opacity' Value='0.55'/></Trigger>
    </ControlTemplate.Triggers>
   </ControlTemplate>";
  startup.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse(xml);
  startup.Cursor=Cursors.Hand;startup.Margin=new Thickness(3,2,3,0);
  ToolTipService.SetShowOnDisabled(startup,true);
  System.Windows.Automation.AutomationProperties.SetName(startup,"Launch at Windows startup");
  startup.Click+=delegate{
   Safe(()=>{
    bool enabled=startup.IsChecked==true;
    if(enabled&&File.Exists(loginLink)&&!SameExe(Shortcut(loginLink,null))&&
      MessageBox.Show(this,"A different copy of Control Freak starts at sign-in. Replace its shortcut with this copy?","Control Freak",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
    ChangeStartup(loginLink,enabled);
   });
   ReadStartup();
  };
  details.Children.Add(startup);
  ReadStartup();Activated+=delegate{ReadStartup();};
 }

 ControlFreak(){
  Title="Control Freak";WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;Topmost=true;
  AllowsTransparency=true;Background=Brushes.Transparent;SizeToContent=SizeToContent.WidthAndHeight;
  FontFamily=new FontFamily("Segoe UI");FontSize=13;
  Content=new Border{Background=ink,CornerRadius=new CornerRadius(16),Padding=new Thickness(7),Child=body,BorderBrush=ColorOf("#415064"),BorderThickness=new Thickness(1)};
  body.Children.Add(details);
  var title=new TextBlock{Text="Control Freak",Width=253,FontSize=15,FontWeight=FontWeights.SemiBold,Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,Background=Brushes.Transparent};
  Grabbable(title);
  Row(details,title,Btn("",30,"Exit Control Freak",Close));
  body.Width=296;details.Width=296;details.Children.Add(outputs);
  outputs.SelectionChanged+=delegate{SelectOutput(outputs.SelectedItem as Output);};
  mixButton=Btn("",52,"App mixer",ToggleMixer);
  Row(details,mixButton,Btn("",52,"Sound settings",()=>Open("ms-settings:sound")),
   Btn("",52,"Wi-Fi settings",()=>Open("ms-settings:network-wifi")),
   Btn("",52,"Bluetooth settings",()=>Open("ms-settings:bluetooth")),
   Btn("",52,"Windows Settings",()=>Open("ms-settings:")));
  channels.Children.Add(status);mixer.Content=channels;details.Children.Add(mixer);AddStartupSwitch();
  details.Children.Add(new Border{Height=1,Background=tile,Margin=new Thickness(3,5,3,5)});
  speaker=Btn("",30,"Mute local output",()=>Toggle(0));
  mic=Btn("",30,"Microphone",()=>Toggle(1));
  expand=Btn("",30,"Collapse panel",()=>Expand(details.Visibility!=Visibility.Visible));
  expand.Background=mint;expand.Foreground=ink;
  var grip=new TextBlock{Text="⠿",FontFamily=new FontFamily("Segoe UI Symbol"),FontSize=18,Width=23,Foreground=mint,VerticalAlignment=VerticalAlignment.Center,Background=Brushes.Transparent};
  Grabbable(grip);
  Row(body,grip,speaker,slider,number,mic,expand);
  SetupPreview();
  KeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Expand(false);};
  SizeChanged+=delegate{Dock();Dispatcher.BeginInvoke(new Action(Dock),DispatcherPriority.Loaded);};
  StyleScroll();StyleControls();SetupOutputMenu();RestoreLayout();
  Loaded+=delegate{Poll();RefreshOutputs();Dock();SaveLayout();tick.Start();};
  Closing+=delegate{SaveLayout();};
  int count=0;tick.Tick+=delegate{if(dragging)return;Poll();RefreshMixer();if(++count%4==0){Dock();if(details.IsVisible)RefreshOutputs();}};
 }
 [STAThread] static void Main(string[] args){
  if(args.Length==1 && args[0]=="--check"){
   var test=new ControlFreak();test.Poll();test.RefreshOutputs();if(test.mixer.Visibility!=Visibility.Visible)test.ToggleMixer();test.RefreshMixer();test.RefreshMixer();Console.WriteLine("Sessions "+test.strips.Count+" icons "+test.strips.Values.Count(x=>x.art is Image));test.ClearMixer();
   Console.WriteLine("Outputs: "+test.outputs.Items.Count+" selected: "+test.outputs.SelectedIndex+" speaker: "+test.number.Text+" mic: "+test.mic.ToolTip);
   var policy=(Policy)Create("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9");
   Marshal.ReleaseComObject(policy);return;
  }
  bool created;
  using(var mutex=new System.Threading.Mutex(true,@"Local\ControlFreak_53C4A3",out created)){
   if(!created){foreach(var p in Process.GetProcessesByName(Process.GetCurrentProcess().ProcessName))if(p.MainWindowHandle!=IntPtr.Zero){ShowWindow(p.MainWindowHandle,9);SetForegroundWindow(p.MainWindowHandle);}return;}
   new Application().Run(new ControlFreak());
  }
 }
}













