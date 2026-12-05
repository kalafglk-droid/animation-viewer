using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Animation Viewer")]
[assembly: AssemblyProduct("Animation Viewer")]
[assembly: AssemblyVersion("1.8.0.0")]

// WPF is part of Windows' .NET Framework and is loaded at run time.
class App
{
    const string Token = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
    static Assembly Framework, Core;
    static dynamic window, txtSearch, lblInfo, sldSize, chkTop, scroll;
    static string folder;
    static List<string> all = new List<string>(), shown = new List<string>();
    static readonly List<Item> items = new List<Item>();
    static bool dirty;
    static string selected = "all";
    static Item sound;
    static readonly HashSet<string> closed = new HashSet<string>();
    static readonly HashSet<string> favorites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

    enum Kind { Video, Picture, Audio, Font, Lut }

    // key, title, folder name, words that put a file in the section
    static readonly string[][] categories = {
        new[] { "anim", "الأنيميشن", "انميشن", "" },
        new[] { "image", "الصور", "صور", "" },
        new[] { "sticker", "الستيكرات", "ستيكرات", "sticker,emoji,ستيكر,ملصق,ايموجي" },
        new[] { "transition", "الانتقالات", "انتقالات", "transition,انتقال" },
        new[] { "overlay", "المؤثرات", "مؤثرات", "overlay,effect,vfx,مؤثرات,تأثير,فلتر" },
        new[] { "green", "الكروما", "كروما", "green screen,greenscreen,chroma,كروما,شاشة خضراء" },
        new[] { "background", "الخلفيات", "خلفيات", "background,backdrop,خلفي" },
        new[] { "sfx", "المؤثرات الصوتية", "مؤثرات صوتية", "" },
        new[] { "music", "الموسيقى", "موسيقى", "music,song,موسيقى,موسيقا,اغاني,أغاني" },
        new[] { "font", "الخطوط", "خطوط", "" },
        new[] { "lut", "فلاتر الألوان LUT", "فلاتر الوان", "" },
    };
    static string[] audioExtensions = { ".mp3", ".wav", ".m4a", ".aac", ".wma", ".ogg", ".flac" };
    static string[] fontExtensions = { ".ttf", ".otf" };
    static string[] lutExtensions = { ".cube", ".3dl" };
    static object timer;
    const int MaxPlaying = 36;

    class Item
    {
        public string File, Error;
        public object Card, Box, Status, View;
        public bool OnScreen;
        public Clip Clip;
        public Kind Kind;
        public string Category;
    }
    static dynamic dragStart;
    static string[] extensions = { ".mp4", ".mov", ".webm", ".wmv", ".avi", ".mkv", ".m4v", ".flv", ".mpg", ".mpeg", ".gif", ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".ico",
        ".mp3", ".wav", ".m4a", ".aac", ".wma", ".ogg", ".flac", ".ttf", ".otf", ".cube", ".3dl" };
    static string[] imageExtensions = { ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".ico" };
    static string settingsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AnimationViewer");

    class Handler
    {
        public Action<dynamic, dynamic> Action;
        public void Run(object s, EventArgs e)
        {
            try { Action(s, e); }
            catch (Exception ex) { MessageBox.Show(ex.ToString(), "Animation Viewer"); }
        }
    }

    static void On(object target, string name, Action<dynamic, dynamic> action)
    {
        EventInfo ev = target.GetType().GetEvent(name);
        ev.AddEventHandler(target, Delegate.CreateDelegate(ev.EventHandlerType, new Handler { Action = action }, typeof(Handler).GetMethod("Run")));
    }

    static void Set(object target, string name, string value)
    {
        PropertyInfo p = target.GetType().GetProperty(name);
        p.SetValue(target, TypeDescriptor.GetConverter(p.PropertyType).ConvertFromInvariantString(value), null);
    }

    static object New(Assembly a, string type) { return Activator.CreateInstance(a.GetType(type, true)); }

    static object EnumValue(string type, string value) { return Enum.Parse(Core.GetType(type, true), value); }

    static object Picture(string resource)
    {
        Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
        Type t = Core.GetType("System.Windows.Media.Imaging.BitmapFrame", true);
        return t.GetMethod("Create", new[] { typeof(Stream) }).Invoke(null, new object[] { s });
    }

    const string Xaml = @"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
  xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Title='عارض الانميشن' Width='960' Height='680'
  MinWidth='380' MinHeight='420' Background='#0F0F14' Foreground='#ECECF4' FontFamily='Segoe UI' FontSize='13'
  FlowDirection='RightToLeft' Language='ar-JO' UseLayoutRounding='True' WindowStartupLocation='CenterScreen' AllowDrop='True'>
  <Window.Resources>
    <Style TargetType='Button'>
      <Setter Property='Background' Value='#22222D'/>
      <Setter Property='Foreground' Value='#ECECF4'/>
      <Setter Property='Padding' Value='14,8'/>
      <Setter Property='Cursor' Value='Hand'/>
      <Setter Property='Template'><Setter.Value>
        <ControlTemplate TargetType='Button'>
          <Border x:Name='b' CornerRadius='10' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
            <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.82'/></Trigger>
            <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.65'/></Trigger>
            <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.35'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
    <Style TargetType='TextBox'>
      <Setter Property='Foreground' Value='#ECECF4'/>
      <Setter Property='CaretBrush' Value='#ECECF4'/>
      <Setter Property='Template'><Setter.Value>
        <ControlTemplate TargetType='TextBox'>
          <Border CornerRadius='10' Background='#1A1A23' BorderBrush='#2E2E3C' BorderThickness='1' Padding='10,7'>
            <ScrollViewer x:Name='PART_ContentHost'/>
          </Border>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
    <Style TargetType='ScrollBar'>
      <Setter Property='Width' Value='11'/>
      <Setter Property='MinWidth' Value='11'/>
      <Setter Property='Template'><Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Track x:Name='PART_Track' IsDirectionReversed='True'>
            <Track.Thumb>
              <Thumb>
                <Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='4' Background='#45455A'/></ControlTemplate></Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
        </ControlTemplate>
      </Setter.Value></Setter>
    </Style>
  </Window.Resources>
  <DockPanel Margin='14'>
    <WrapPanel Name='toolbar' DockPanel.Dock='Top' Margin='0,-6,0,8'>
      <WrapPanel.Resources>
        <Style TargetType='Button'>
          <Setter Property='Background' Value='#22222D'/>
          <Setter Property='Foreground' Value='#ECECF4'/>
          <Setter Property='FontSize' Value='11'/>
          <Setter Property='Padding' Value='9,3'/>
          <Setter Property='Margin' Value='0,0,5,4'/>
          <Setter Property='Cursor' Value='Hand'/>
          <Setter Property='Template'><Setter.Value>
            <ControlTemplate TargetType='Button'>
              <Border x:Name='b' CornerRadius='7' Background='{TemplateBinding Background}' Padding='{TemplateBinding Padding}'>
                <ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/>
              </Border>
              <ControlTemplate.Triggers>
                <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Opacity' Value='0.82'/></Trigger>
                <Trigger Property='IsEnabled' Value='False'><Setter TargetName='b' Property='Opacity' Value='0.35'/></Trigger>
              </ControlTemplate.Triggers>
            </ControlTemplate>
          </Setter.Value></Setter>
        </Style>
      </WrapPanel.Resources>
      <Button Name='btnFolder' Content='اختر المجلد'/>
      <Button Name='btnRefresh' Content='تحديث القائمة'/>
      <Button Name='btnMake' Content='جهّز مجلدات الأقسام'/>
      <Button Name='btnCapCut' Content='وضع كب كت'/>
      <Button Name='btnFfmpeg' Content='تفعيل كل الصيغ'/>
      <Button Name='btnUpdate' Content='تحديث البرنامج'/>
      <CheckBox Name='chkTop' Content='فوق كل النوافذ' Foreground='#ECECF4' FontSize='11' VerticalAlignment='Center' Margin='4,0,0,4'/>
    </WrapPanel>
    <DockPanel DockPanel.Dock='Top' Margin='0,0,0,10'>
      <Image Name='imgLogo' Width='34' Height='34' Margin='0,0,10,0' FlowDirection='LeftToRight'/>
      <StackPanel DockPanel.Dock='Right' Orientation='Horizontal' VerticalAlignment='Center'>
        <Button Name='btnLibrary' Content='الملحقات' Margin='0,0,6,0' Padding='12,5'/>
        <Button Name='btnNews' Content='الجديد' Padding='12,5'/>
      </StackPanel>
      <StackPanel VerticalAlignment='Center'>
        <TextBlock Text='عارض الانميشن' FontSize='16' FontWeight='Bold' TextTrimming='CharacterEllipsis'/>
        <TextBlock Name='lblVersion' Foreground='#8A8AA0' FontSize='11'/>
      </StackPanel>
    </DockPanel>
    <WrapPanel Name='chips' DockPanel.Dock='Top' Margin='0,0,0,2'/>
    <Grid Name='searchRow' DockPanel.Dock='Top' Margin='0,0,0,8'>
      <TextBox Name='txtSearch'/>
      <TextBlock Name='lblHint' Text='ابحث باسم الملف أو المجلد' Foreground='#6F6F86' Margin='14,0' VerticalAlignment='Center' IsHitTestVisible='False'/>
    </Grid>
    <DockPanel Name='bottomBar' DockPanel.Dock='Bottom' Margin='0,8,0,0'>
      <Slider Name='sldSize' DockPanel.Dock='Right' Width='120' Minimum='110' Maximum='320' Value='190' VerticalAlignment='Center' Margin='10,0'/>
      <TextBlock Name='lblInfo' Foreground='#A9A9BD' VerticalAlignment='Center' TextTrimming='CharacterEllipsis'/>
    </DockPanel>
    <Grid>
      <ScrollViewer Name='scroll' FlowDirection='LeftToRight' VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'>
        <StackPanel Name='sections' FlowDirection='RightToLeft' Margin='0,0,6,0'/>
      </ScrollViewer>
      <ScrollViewer Name='newsScroll' Visibility='Collapsed' VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'>
        <StackPanel Name='news'/>
      </ScrollViewer>
    </Grid>
  </DockPanel>
</Window>";

    const string Accent = "#6D5DF6", Plain = "#22222D";

    static object Parse(string xaml)
    {
        return Framework.GetType("System.Windows.Markup.XamlReader", true)
            .GetMethod("Parse", new[] { typeof(string) }).Invoke(null, new object[] { xaml });
    }

    // If the styled layout is ever rejected, open with the plain look so the update button stays usable.
    static object MainWindow()
    {
        try { return Parse(Xaml); }
        catch (Exception)
        {
            int a = Xaml.IndexOf("<Window.Resources>"), b = Xaml.IndexOf("</Window.Resources>") + "</Window.Resources>".Length;
            return Parse(Xaml.Remove(a, b - a).Replace("Foreground='#ECECF4' FontFamily", "FontFamily").Replace("Background='#0F0F14'", "Background='#CCCCD4'"));
        }
    }

    static bool IsRtl(string text)
    {
        foreach (char c in text)
        {
            if (c >= 0x0590 && c <= 0x08FF) return true;
            if (char.IsLetter(c)) return false;
        }
        return false;
    }

    static void Direction(object element, string text) { Set(element, "FlowDirection", IsRtl(text) ? "RightToLeft" : "LeftToRight"); }

    static object Text(string value, string color, string size)
    {
        dynamic t = New(Framework, "System.Windows.Controls.TextBlock");
        t.Text = value;
        Set((object)t, "Foreground", color); Set((object)t, "FontSize", size);
        Set((object)t, "TextWrapping", "Wrap"); Set((object)t, "Margin", "0,0,0,6");
        return (object)t;
    }

    // Our own dialog: Windows message boxes lay Arabic text out left to right.
    static bool Ask(string message, string detail, bool yesNo)
    {
        dynamic d = Parse(@"<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
  Title='عارض الانميشن' Width='420' SizeToContent='Height' ResizeMode='NoResize' FlowDirection='RightToLeft' Language='ar-JO'
  Background='#17171F' FontFamily='Segoe UI' FontSize='14' WindowStartupLocation='CenterOwner' ShowInTaskbar='False' Topmost='True'>
  <StackPanel Margin='20'>
    <TextBlock x:Name='msg' Foreground='#ECECF4' TextWrapping='Wrap'/>
    <TextBox x:Name='detail' FlowDirection='LeftToRight' IsReadOnly='True' TextWrapping='Wrap' MaxHeight='140' Margin='0,12,0,0' VerticalScrollBarVisibility='Auto'/>
    <StackPanel Orientation='Horizontal' HorizontalAlignment='Center' Margin='0,18,0,0'>
      <Button x:Name='yes' Content='موافق' MinWidth='96' Padding='10,6' IsDefault='True'/>
      <Button x:Name='no' Content='إلغاء' MinWidth='96' Padding='10,6' Margin='10,0,0,0' IsCancel='True'/>
    </StackPanel>
  </StackPanel>
</Window>");
        dynamic msg = d.FindName("msg"), more = d.FindName("detail"), yes = d.FindName("yes"), no = d.FindName("no");
        msg.Text = message;
        more.Text = detail ?? "";
        if (string.IsNullOrEmpty(detail)) Set((object)more, "Visibility", "Collapsed");
        if (!yesNo) Set((object)no, "Visibility", "Collapsed");
        bool result = false;
        On((object)yes, "Click", (s, e) => { result = true; d.Close(); });
        On((object)no, "Click", (s, e) => d.Close());
        try { d.Owner = window; } catch (Exception) { }
        d.ShowDialog();
        return result;
    }

    static void ShowTab(bool showNews)
    {
        foreach (string n in new[] { "scroll", "searchRow", "bottomBar", "chips" }) Set((object)Find(n), "Visibility", showNews ? "Collapsed" : "Visible");
        Set((object)Find("newsScroll"), "Visibility", showNews ? "Visible" : "Collapsed");
        Set((object)Find("btnNews"), "Background", showNews ? Accent : Plain);
        Set((object)Find("btnLibrary"), "Background", showNews ? Plain : Accent);
        dirty = true;
    }

    static void FillNews()
    {
        dynamic panel = Find("news");
        using (var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("CHANGELOG.txt"), System.Text.Encoding.UTF8))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                bool head = line.StartsWith("# ");
                dynamic t = Text(head ? line.Substring(2) : "•  " + line, head ? "#9D91FF" : "#D5D5E2", head ? "17" : "13");
                if (head) Set((object)t, "Margin", "0,12,0,8");
                panel.Children.Add(t);
            }
        }
    }

    static double[] before;

    // A narrow window pinned to the side of the screen, to drag from while CapCut is open.
    static void ToggleCapCut()
    {
        if (before == null)
        {
            before = new double[] { window.Left, window.Top, window.Width, window.Height };
            dynamic area = Framework.GetType("System.Windows.SystemParameters", true).GetProperty("WorkArea").GetValue(null, null);
            Set((object)window, "WindowState", "Normal");
            window.Width = 420.0; window.Height = (double)area.Height;
            window.Left = (double)area.Right - 420.0; window.Top = (double)area.Top;
            sldSize.Value = 170.0;
            window.Topmost = true; chkTop.IsChecked = true;
        }
        else
        {
            window.Left = before[0]; window.Top = before[1]; window.Width = before[2]; window.Height = before[3];
            before = null;
            sldSize.Value = 190.0;
            window.Topmost = false; chkTop.IsChecked = false;
        }
        Set((object)Find("btnCapCut"), "Background", before == null ? Plain : Accent);
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    static void DarkTitleBar()
    {
        try
        {
            dynamic helper = Activator.CreateInstance(Framework.GetType("System.Windows.Interop.WindowInteropHelper", true), new object[] { (object)window });
            IntPtr handle = helper.Handle;
            int on = 1;
            DwmSetWindowAttribute(handle, 20, ref on, 4);
        }
        catch (Exception) { }
    }

    [STAThread]
    static void Main()
    {
        try { Start(); }
        catch (Exception ex) { MessageBox.Show(ex.ToString(), "Animation Viewer"); }
    }

    static void Start()
    {
        Framework = Assembly.Load("PresentationFramework" + Token);
        Core = Assembly.Load("PresentationCore" + Token);
        window = MainWindow();
        txtSearch = Find("txtSearch"); lblInfo = Find("lblInfo"); sldSize = Find("sldSize");
        chkTop = Find("chkTop"); scroll = Find("scroll");
        window.Icon = (dynamic)Picture("logo.ico");
        dynamic logo = Find("imgLogo");
        logo.Source = (dynamic)Picture("logo.png");

        On((object)Find("btnFolder"), "Click", (s, e) =>
        {
            using (var dlg = new FolderBrowserDialog())
                if (dlg.ShowDialog() == DialogResult.OK) SetFolder(dlg.SelectedPath);
        });
        On((object)Find("btnRefresh"), "Click", (s, e) => ReadFolder());
        Find("lblVersion").Text = "الإصدار " + Current.ToString(2);
        Set((object)Find("btnFolder"), "Background", Accent);
        FillNews();
        ShowTab(false);
        On((object)Find("btnLibrary"), "Click", (s, e) => ShowTab(false));
        On((object)Find("btnNews"), "Click", (s, e) => ShowTab(true));
        On((object)Find("btnCapCut"), "Click", (s, e) => ToggleCapCut());
        On((object)window, "SourceInitialized", (s, e) => DarkTitleBar());
        On((object)Find("btnUpdate"), "Click", (s, e) => Update());
        try { File.Delete(Application.ExecutablePath + ".old"); } catch { }
        btnFfmpeg = Find("btnFfmpeg");
        ShowFfmpegButton();
        On((object)btnFfmpeg, "Click", (s, e) => InstallFfmpeg());
        On((object)Find("btnMake"), "Click", (s, e) => MakeFolders());
        LoadFavorites();
        On((object)scroll, "ScrollChanged", (s, e) => dirty = true);
        Hints();
        StartTimer();
        StartPlayer();
        On((object)chkTop, "Click", (s, e) => { window.Topmost = (bool)chkTop.IsChecked; });
        On((object)txtSearch, "TextChanged", (s, e) =>
        {
            string q = txtSearch.Text;
            Set((object)Find("lblHint"), "Visibility", q.Length == 0 ? "Visible" : "Collapsed");
            Set((object)txtSearch, "FlowDirection", q.Length == 0 || IsRtl(q) ? "RightToLeft" : "LeftToRight");
            if (folder != null) Filter();
        });
        On((object)sldSize, "ValueChanged", (s, e) => { foreach (Item item in items) Resize(item.Card); dirty = true; });
        On((object)window, "PreviewDragOver", (s, e) =>
        {
            e.Effects = (dynamic)EnumValue("System.Windows.DragDropEffects", DroppedFolder(e) != null ? "Copy" : "None");
            e.Handled = true;
        });
        On((object)window, "PreviewDrop", (s, e) =>
        {
            string d = DroppedFolder(e);
            e.Handled = true;
            if (d != null) SetFolder(d);
        });
        On((object)window, "Closed", (s, e) => { Clear(); StopConverting(); });

        try { folder = File.ReadAllText(Path.Combine(settingsDir, "folder.txt")).Trim(); } catch { }
        ReadFolder();
        CheckForUpdate();
        // Look again every ten minutes while the program stays open.
        checker = new System.Threading.Timer(state => CheckForUpdate(), null, 600000, 600000);
        window.ShowDialog();
    }

    const string UpdateUrl = "https://raw.githubusercontent.com/kalafglk-droid/animation-viewer/main/dist/";

    static Version Current { get { return Assembly.GetExecutingAssembly().GetName().Version; } }
    static bool updating;

    static void Tip(object card, string first, string second)
    {
        dynamic panel = New(Framework, "System.Windows.Controls.StackPanel");
        Set((object)panel, "MaxWidth", "360");
        foreach (string line in new[] { first, second })
        {
            dynamic t = Text(line, "Black", "12");
            Direction((object)t, line);
            panel.Children.Add(t);
        }
        ((dynamic)card).ToolTip = panel;
    }

    static Version Latest(System.Net.WebClient web)
    {
        System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; // TLS 1.2
        return new Version(web.DownloadString(UpdateUrl + "version.txt?t=" + DateTime.UtcNow.Ticks).Trim());
    }

    static void Background(Action action) { new System.Threading.Thread(() => action()) { IsBackground = true }.Start(); }

    static System.Threading.Timer checker;

    // Only looks; installing happens when the button is pressed.
    static void CheckForUpdate()
    {
        Background(() =>
        {
            try
            {
                using (var web = new System.Net.WebClient())
                {
                    Version latest = Latest(web);
                    if (latest <= Current) return;
                    Ui(() =>
                    {
                        if (updating) return;
                        dynamic button = Find("btnUpdate");
                        button.Content = "● تحديث جديد " + latest.ToString(2);
                        Set((object)button, "Background", "#1E9E6A");
                    });
                }
            }
            catch (Exception) { }
        });
    }

    static void Update()
    {
        if (updating) return;
        if (installing) { Ask("انتظر لين يخلص تنزيل FFmpeg.", null, false); return; }
        updating = true;
        dynamic button = Find("btnUpdate");
        button.IsEnabled = false;
        button.Content = "جاري التحديث...";
        string exe = Application.ExecutablePath, fresh = exe + ".new", old = exe + ".old";
        Background(() =>
        {
            string error = null;
            bool none = false;
            try
            {
                using (var web = new System.Net.WebClient())
                {
                    Version latest = Latest(web);
                    none = latest <= Current;
                    if (!none)
                    {
                        web.DownloadFile(UpdateUrl + "AnimationViewer.exe?t=" + DateTime.UtcNow.Ticks, fresh);
                        if (AssemblyName.GetAssemblyName(fresh).Version != latest)
                            throw new InvalidDataException("Version mismatch, try again in a few minutes.");
                        File.Delete(old);
                        File.Move(exe, old);
                        try { File.Move(fresh, exe); }
                        catch { File.Move(old, exe); throw; }
                    }
                }
            }
            catch (Exception ex) { error = ex.Message; }
            Ui(() =>
            {
                if (error == null && !none)
                {
                    // The new version opens by itself in place of this window.
                    System.Diagnostics.Process.Start(exe);
                    window.Close();
                    return;
                }
                updating = false;
                button.IsEnabled = true;
                button.Content = "تحديث البرنامج";
                Set((object)button, "Background", Plain);
                if (error != null) Ask("ما قدرت أحدّث البرنامج.", error, false);
                else Ask("عندك آخر نسخة.", null, false);
            });
        });
    }

    // ---- previews for formats Windows cannot play ----
    const string FfmpegUrl = "https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip";
    const string FfmpegSha256 = "b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd";
    static string FfmpegPath = Path.Combine(settingsDir, "ffmpeg.exe");
    static dynamic btnFfmpeg;
    static bool asked, installing, closing;

    static void ShowFfmpegButton() { Set((object)btnFfmpeg, "Visibility", File.Exists(FfmpegPath) ? "Collapsed" : "Visible"); }

    static void Ui(Action action) { window.Dispatcher.BeginInvoke((Delegate)action, new object[0]); }

    static void InstallFfmpeg()
    {
        if (installing || File.Exists(FfmpegPath)) return;
        if (!Ask("عشان تنعرض كل صيغ الفيديو، البرنامج يحتاج أداة FFmpeg المجانية.\nينزّلها مرة وحدة، وحجمها حوالي 115 ميجا. أنزّلها الحين؟",
            "github.com/GyanD/codexffmpeg", true)) return;
        installing = true;
        btnFfmpeg.IsEnabled = false;
        System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
        Directory.CreateDirectory(settingsDir);
        string zip = Path.Combine(settingsDir, "ffmpeg.zip");
        var web = new System.Net.WebClient();
        int last = -1;
        web.DownloadProgressChanged += (s, e) =>
        {
            int p = e.ProgressPercentage;
            if (p != last) { last = p; Ui(() => lblInfo.Text = "جاري تنزيل FFmpeg... " + p + "%"); }
        };
        web.DownloadFileCompleted += (s, e) =>
        {
            string error = null;
            try
            {
                if (e.Error != null) throw e.Error;
                using (var stream = File.OpenRead(zip))
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    if (BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant() != FfmpegSha256)
                        throw new InvalidDataException("الملف المنزّل ما طابق البصمة المتوقعة.");
                Extract(zip, FfmpegPath);
            }
            catch (Exception ex) { error = ex.Message; }
            try { File.Delete(zip); } catch { }
            web.Dispose();
            Ui(() =>
            {
                installing = false;
                btnFfmpeg.IsEnabled = true;
                ShowFfmpegButton();
                ShowPage();
                PrepareAll();
                if (error != null) Ask("ما قدرت أنزّل FFmpeg.", error, false);
            });
        };
        web.DownloadFileAsync(new Uri(FfmpegUrl), zip);
    }

    static void Extract(string zip, string target)
    {
        using (var archive = System.IO.Compression.ZipFile.OpenRead(zip))
        {
            var entry = archive.Entries.First(x => x.FullName.EndsWith("/bin/ffmpeg.exe"));
            System.IO.Compression.ZipFileExtensions.ExtractToFile(entry, target + ".tmp", true);
        }
        File.Move(target + ".tmp", target);
    }

    static string PreviewPath(string file)
    {
        var info = new FileInfo(file);
        string key = file.ToLowerInvariant() + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;
        using (var sha = System.Security.Cryptography.SHA1.Create())
            return Path.Combine(settingsDir, "cache",
                BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(key))).Replace("-", "") + ".mp4");
    }

    // ---- animation previews: small frames kept in memory, so they loop with no black gap ----
    const int FramesPerSecond = 12, MaxFrames = 72;
    const long MemoryLimit = 500L * 1024 * 1024;

    class Clip { public object[] Frames; public long Bytes, Used; }

    static readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
    static readonly Dictionary<string, object> pictures = new Dictionary<string, object>();
    static readonly Dictionary<string, string> failed = new Dictionary<string, string>();
    static readonly HashSet<string> reading = new HashSet<string>();
    static readonly LinkedList<string> jobs = new LinkedList<string>();
    static readonly HashSet<string> active = new HashSet<string>();
    static readonly List<System.Diagnostics.Process> running = new List<System.Diagnostics.Process>();
    static readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    static int workers;
    static long memory;
    static object player;

    static bool IsPlayer(object view) { return view != null && view.GetType().Name == "MediaElement"; }

    static string FramesPath(string file) { return Path.ChangeExtension(PreviewPath(file), null) + "_frames"; }

    static void Info()
    {
        int waiting;
        lock (jobs) waiting = jobs.Count + active.Count;
        lblInfo.Text = folder == null ? "" : "عدد الملفات: " + items.Count + (waiting > 0 ? "   |   باقي تجهيز: " + waiting : "");
    }

    // urgent: the card is on screen now, so its file jumps the queue.
    static void Request(string file, bool urgent)
    {
        lock (jobs)
        {
            if (active.Contains(file) || failed.ContainsKey(file)) return;
            if (urgent) { jobs.Remove(file); jobs.AddFirst(file); }
            else if (!jobs.Contains(file)) jobs.AddLast(file);
            int wanted = Math.Max(1, Math.Min(3, Environment.ProcessorCount / 2));
            while (workers < wanted && workers < jobs.Count) { workers++; Background(Work); }
        }
    }

    // Prepare the whole library ahead of scrolling.
    static void PrepareAll()
    {
        lock (jobs) jobs.Clear();
        if (!File.Exists(FfmpegPath)) return;
        foreach (string file in all)
        {
            try { if (KindOf(file) == Kind.Video && !Directory.Exists(FramesPath(file))) Request(file, false); }
            catch (IOException) { }
        }
    }

    static void Work()
    {
        while (true)
        {
            string file;
            lock (jobs)
            {
                if (jobs.Count == 0 || closing) { workers--; return; }
                file = jobs.First.Value;
                jobs.RemoveFirst();
                active.Add(file);
            }
            string error = null;
            try
            {
                string target = FramesPath(file);
                if (!Directory.Exists(target)) error = MakeFrames(file, target);
            }
            catch (Exception ex) { error = ex.Message; }
            lock (jobs)
            {
                active.Remove(file);
                if (error != null && !closing) failed[file] = error;
            }
            if (!closing) Ui(() => { dirty = true; Info(); });
        }
    }

    // Writes numbered pictures; transparency is drawn over grey. The original is never changed.
    static string MakeFrames(string file, string target)
    {
        string temp = target + ".part";
        string error = null;
        bool webm = Path.GetExtension(file).ToLowerInvariant() == ".webm";
        // The libvpx decoder keeps WebM transparency; fall back to the default decoder for other codecs.
        foreach (string decoder in webm ? new[] { "-c:v libvpx-vp9 ", "" } : new[] { "" })
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            Directory.CreateDirectory(temp);
            // % is special in the output pattern, so it is doubled in the folder part.
            var start = new System.Diagnostics.ProcessStartInfo(FfmpegPath,
                "-y -nostdin -v error " + decoder + "-t 6 -i \"" + file + "\" -an -filter_complex " +
                "\"[0:v:0]fps=" + FramesPerSecond + ",scale=220:160:force_original_aspect_ratio=decrease:force_divisible_by=2,format=rgba,split[a][b];" +
                "[a]drawbox=c=0x55555F:t=fill:replace=1[bg];[bg][b]overlay=format=auto,format=yuvj420p\" -frames:v " + MaxFrames +
                " -q:v 4 \"" + Path.Combine(temp.Replace("%", "%%"), "f%03d.jpg") + "\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            var log = new System.Text.StringBuilder();
            using (var process = new System.Diagnostics.Process { StartInfo = start })
            {
                process.ErrorDataReceived += (s, e) => { if (e.Data != null && log.Length < 600) log.AppendLine(e.Data); };
                process.Start();
                lock (running) running.Add(process);
                process.BeginErrorReadLine();
                if (!process.WaitForExit(120000)) { process.Kill(); log.AppendLine("timeout"); }
                process.WaitForExit();
                lock (running) running.Remove(process);
                if (process.ExitCode == 0 && Directory.GetFiles(temp, "*.jpg").Length > 0)
                {
                    Directory.Move(temp, target);
                    return null;
                }
            }
            error = log.ToString().Trim();
        }
        try { Directory.Delete(temp, true); } catch { }
        return string.IsNullOrEmpty(error) ? "FFmpeg failed" : error;
    }

    static object Bitmap(string path, int width)
    {
        dynamic bmp = New(Core, "System.Windows.Media.Imaging.BitmapImage");
        bmp.BeginInit();
        Set((object)bmp, "CacheOption", "OnLoad");
        if (width > 0) bmp.DecodePixelWidth = width;
        bmp.UriSource = new Uri(path);
        bmp.EndInit();
        bmp.Freeze();
        return (object)bmp;
    }

    static void ShowClip(Item item)
    {
        dynamic status = item.Status;
        string path = FramesPath(item.File), error;
        Clip clip;
        if (clips.TryGetValue(path, out clip))
        {
            dynamic image = New(Framework, "System.Windows.Controls.Image");
            image.Source = (dynamic)clip.Frames[0];
            ((dynamic)item.Box).Children.Insert(0, image);
            item.View = (object)image;
            item.Clip = clip;
            status.Text = "";
            return;
        }
        lock (jobs) failed.TryGetValue(item.File, out error);
        if (error != null)
        {
            item.Error = error;
            status.Text = "تعذر العرض";
            Tip(item.Card, Path.GetFileName(item.File), error);
        }
        else if (Directory.Exists(path)) ReadClip(item.File, path);
        else { status.Text = "جاري التجهيز..."; Request(item.File, true); }
    }

    static void ReadClip(string file, string path)
    {
        if (!reading.Add(path)) return;
        System.Threading.ThreadPool.QueueUserWorkItem(state =>
        {
            Clip clip = null;
            string error = null;
            try
            {
                var frames = Directory.GetFiles(path, "*.jpg").OrderBy(f => f, StringComparer.Ordinal).Select(f => Bitmap(f, 0)).ToArray();
                if (frames.Length == 0) throw new InvalidDataException("No preview frames.");
                dynamic first = frames[0];
                clip = new Clip { Frames = frames, Bytes = (long)(int)first.PixelWidth * (int)first.PixelHeight * 4 * frames.Length };
            }
            catch (Exception ex) { error = ex.Message; }
            Ui(() =>
            {
                reading.Remove(path);
                if (clip == null) { lock (jobs) failed[file] = error; }
                else { clip.Used = clock.ElapsedMilliseconds; clips[path] = clip; memory += clip.Bytes; Trim(); }
                dirty = true;
            });
        });
    }

    // Frames stay in memory until the limit; then the ones seen longest ago go first.
    static void Trim()
    {
        if (memory <= MemoryLimit) return;
        foreach (var old in clips.OrderBy(c => c.Value.Used).ToList())
        {
            if (memory <= MemoryLimit * 8 / 10) break;
            if (items.Any(i => i.Clip == old.Value && i.OnScreen)) continue;
            foreach (Item item in items.Where(i => i.Clip == old.Value).ToList()) Unload(item);
            clips.Remove(old.Key);
            memory -= old.Value.Bytes;
        }
    }

    static void Animate()
    {
        long now = clock.ElapsedMilliseconds;
        foreach (Item item in items)
        {
            if (!item.OnScreen || item.Clip == null || item.View == null) continue;
            item.Clip.Used = now;
            dynamic image = item.View;
            object frame = item.Clip.Frames[(int)(now * FramesPerSecond / 1000 % item.Clip.Frames.Length)];
            if (!object.ReferenceEquals((object)image.Source, frame)) image.Source = (dynamic)frame;
        }
    }

    static void StartPlayer()
    {
        dynamic t = New(Assembly.Load("WindowsBase" + Token), "System.Windows.Threading.DispatcherTimer");
        t.Interval = TimeSpan.FromMilliseconds(1000 / FramesPerSecond);
        On((object)t, "Tick", (s, e) =>
        {
            try { Animate(); }
            catch (Exception ex) { t.Stop(); Ask("صار خطأ في تشغيل المعاينات.", ex.ToString(), false); }
        });
        t.Start();
        player = t;
    }

    static void StopConverting()
    {
        closing = true;
        lock (running)
            foreach (var p in running) try { p.Kill(); } catch { }
    }

    static dynamic Find(string name) { return window.FindName(name); }

    static string DroppedFolder(dynamic e)
    {
        string[] items = e.Data.GetData("FileDrop") as string[];
        return items == null ? null : items.FirstOrDefault(Directory.Exists);
    }

    static void SetFolder(string path)
    {
        folder = path;
        try { Directory.CreateDirectory(settingsDir); File.WriteAllText(Path.Combine(settingsDir, "folder.txt"), path); } catch { }
        ReadFolder();
    }

    static void Scan(string dir)
    {
        try
        {
            all.AddRange(Directory.GetFiles(dir).Where(f => extensions.Contains(Path.GetExtension(f).ToLowerInvariant())));
            foreach (string sub in Directory.GetDirectories(dir))
                if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) == 0) Scan(sub);
        }
        catch (UnauthorizedAccessException) { }
        catch (IOException) { }
    }

    static void ReadFolder()
    {
        all.Clear();
        if (!string.IsNullOrEmpty(folder) && Directory.Exists(folder))
        {
            Scan(folder);
            all.Sort(StringComparer.OrdinalIgnoreCase);
        }
        else folder = null;
        Filter();
        PrepareAll();
    }

    static void Filter()
    {
        string q = ((string)txtSearch.Text).Trim();
        shown = all.Where(f => q.Length == 0 || f.Substring(folder.Length).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        ShowPage();
    }

    static void Clear()
    {
        foreach (Item item in items) Unload(item);
        items.Clear();
        ((dynamic)Find("sections")).Children.Clear();
    }

    static Kind KindOf(string file)
    {
        string ext = Path.GetExtension(file).ToLowerInvariant();
        if (imageExtensions.Contains(ext)) return Kind.Picture;
        if (audioExtensions.Contains(ext)) return Kind.Audio;
        if (fontExtensions.Contains(ext)) return Kind.Font;
        if (lutExtensions.Contains(ext)) return Kind.Lut;
        return Kind.Video;
    }

    // The nearest folder (or file) name that mentions a section wins; otherwise the file type decides.
    static string CategoryOf(string file, string root)
    {
        Kind kind = KindOf(file);
        if (kind == Kind.Font) return "font";
        if (kind == Kind.Lut) return "lut";
        string relative = (Path.GetFileName(root.TrimEnd('\\', '/')) + "/" + file.Substring(root.Length)).ToLowerInvariant();
        string[] parts = relative.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = parts.Length - 1; i >= 0; i--)
        {
            if (kind == Kind.Audio)
            {
                if (Mentions(parts[i], "music")) return "music";
                if (parts[i].Contains("صوتي") || parts[i].Contains("sfx")) return "sfx";
                continue;
            }
            foreach (string key in new[] { "sticker", "transition", "green", "background", "overlay" })
                if (Mentions(parts[i], key)) return key;
        }
        return kind == Kind.Audio ? "sfx" : kind == Kind.Picture ? "image" : "anim";
    }

    static bool Mentions(string text, string key)
    {
        return categories.First(c => c[0] == key)[3].Split(',').Any(text.Contains);
    }

    static void ShowPage()
    {
        Clear();
        var found = folder == null ? new List<Item>() : shown.Select(f => new Item { File = f, Kind = KindOf(f), Category = CategoryOf(f, folder) }).ToList();
        Chips(found);
        dynamic sections = Find("sections");
        foreach (string[] category in categories)
        {
            string key = category[0];
            if (selected != "all" && selected != "favorite" && selected != key) continue;
            var members = found.Where(i => i.Category == key && (selected != "favorite" || favorites.Contains(i.File))).ToList();
            if (members.Count == 0) continue;
            dynamic header = New(Framework, "System.Windows.Controls.Button");
            dynamic panel = New(Framework, "System.Windows.Controls.WrapPanel");
            Set((object)header, "Margin", "0,4,0,6"); Set((object)panel, "Margin", "0,0,0,8");
            Action label = () =>
            {
                header.Content = (closed.Contains(key) ? "◂" : "▾") + "  " + category[1] + " (" + members.Count + ")";
                Set((object)panel, "Visibility", closed.Contains(key) ? "Collapsed" : "Visible");
                dirty = true;
            };
            label();
            On((object)header, "Click", (s, e) => { if (!closed.Remove(key)) closed.Add(key); label(); });
            sections.Children.Add(header);
            sections.Children.Add(panel);
            foreach (Item item in members)
            {
                item.Card = Card(item);
                items.Add(item);
                panel.Children.Add((dynamic)item.Card);
            }
        }
        if (items.Count == 0)
        {
            string[] current = categories.FirstOrDefault(c => c[0] == selected);
            dynamic empty = Text(folder == null ? "ارمِ مجلد الملحقات هنا، أو اضغط \"اختر المجلد\""
                : selected == "favorite" ? "ما فيه مفضلة. اضغط بالزر اليمين على أي ملف عشان تضيفه."
                : current != null ? "القسم فاضي. حط ملفاته في مجلد اسمه \"" + current[2] + "\" داخل مجلد الملحقات."
                : "ما فيه ملفات.", "#A9A9BD", "14");
            Set((object)empty, "TextAlignment", "Center"); Set((object)empty, "Margin", "10,40");
            sections.Children.Add(empty);
        }
        Info();
        dirty = true;
        scroll.ScrollToTop();
    }

    static void Chips(List<Item> found)
    {
        dynamic chips = Find("chips");
        chips.Children.Clear();
        var all = new List<string[]> { new[] { "all", "الكل" }, new[] { "favorite", "★ المفضلة" } };
        all.AddRange(categories);
        foreach (string[] category in all)
        {
            string key = category[0];
            int count = key == "all" ? found.Count : key == "favorite" ? found.Count(i => favorites.Contains(i.File)) : found.Count(i => i.Category == key);
            dynamic chip = New(Framework, "System.Windows.Controls.Button");
            chip.Content = category[1] + "  " + count;
            Set((object)chip, "Margin", "0,0,6,6"); Set((object)chip, "Padding", "11,6");
            Set((object)chip, "Background", key == selected ? Accent : Plain);
            // Rebuild after the click is over, since it replaces the button that was clicked.
            On((object)chip, "Click", (s, e) => { selected = key; Ui(ShowPage); });
            chips.Children.Add(chip);
        }
    }

    static void MakeFolders()
    {
        if (folder == null) { Ask("اختر مجلد الملحقات أول.", null, false); return; }
        if (!Ask("أسوي داخل مجلد الملحقات مجلد فاضي لكل قسم؟ ملفاتك الحالية ما تتحرك.", folder, true)) return;
        try
        {
            foreach (string[] c in categories) Directory.CreateDirectory(Path.Combine(folder, c[2]));
            System.Diagnostics.Process.Start("explorer.exe", "\"" + folder + "\"");
        }
        catch (Exception ex) { Ask("ما قدرت أسوي المجلدات.", ex.Message, false); }
    }

    static void LoadFavorites()
    {
        try { foreach (string line in File.ReadAllLines(Path.Combine(settingsDir, "favorites.txt"))) favorites.Add(line); } catch { }
    }

    static void ToggleFavorite(Item item)
    {
        if (!favorites.Remove(item.File)) favorites.Add(item.File);
        try { Directory.CreateDirectory(settingsDir); File.WriteAllLines(Path.Combine(settingsDir, "favorites.txt"), favorites.ToArray()); } catch { }
        double offset = scroll.VerticalOffset;
        ShowPage();
        scroll.ScrollToVerticalOffset(offset);
    }

    static void PlaySound(Item item)
    {
        bool same = sound == item && item.View != null;
        Item previous = sound;
        if (previous != null) { Unload(previous); ((dynamic)previous.Status).Text = Icon(previous.Kind); sound = null; }
        if (same) return;
        dynamic media = New(Framework, "System.Windows.Controls.MediaElement");
        Set((object)media, "LoadedBehavior", "Manual");
        Set((object)media, "Width", "1"); Set((object)media, "Height", "1");
        dynamic status = item.Status;
        On((object)media, "MediaEnded", (s, e) => { if (sound == item) PlaySound(item); });
        On((object)media, "MediaFailed", (s, e) => { status.Text = "ما يتشغل هنا، بس تقدر تسحبه"; });
        ((dynamic)item.Box).Children.Insert(0, media);
        item.View = (object)media;
        sound = item;
        status.Text = "■";
        media.Source = new Uri(item.File);
        media.Play();
    }

    static string Icon(Kind kind) { return kind == Kind.Audio ? "♪  ▶" : kind == Kind.Lut ? "LUT" : ""; }

    static void StartTimer()
    {
        Assembly windowsBase = Assembly.Load("WindowsBase" + Token);
        dynamic t = New(windowsBase, "System.Windows.Threading.DispatcherTimer");
        t.Interval = TimeSpan.FromMilliseconds(200);
        On((object)t, "Tick", (s, e) =>
        {
            if (!dirty) return;
            dirty = false;
            try { LoadVisible(New(windowsBase, "System.Windows.Point")); }
            catch (Exception ex)
            {
                // Report once instead of on every tick, and still show the first files.
                t.Stop();
                foreach (Item item in items.Take(24)) Load(item);
                Ask("صار خطأ في تحميل المعاينات.", ex.ToString(), false);
            }
        });
        t.Start();
        timer = t;
    }

    static void LoadVisible(object origin)
    {
        double height = scroll.ActualHeight;
        var wanted = new List<Item>();
        var others = new List<Item>();
        int playing = 0;
        bool frames = File.Exists(FfmpegPath);
        foreach (Item item in items)
        {
            dynamic card = item.Card;
            bool near = false;
            if ((bool)card.IsVisible)
            {
                dynamic transform = card.TransformToAncestor(scroll);
                dynamic point = transform.Transform((dynamic)origin);
                double y = point.Y;
                near = y + (double)card.ActualHeight > -150 && y < height + 150;
            }
            if (item.Kind == Kind.Audio) { if (!(bool)card.IsVisible && item == sound) PlaySound(item); continue; }
            item.OnScreen = near;
            bool player = IsPlayer(item.View);
            if (near && (item.Kind != Kind.Video || frames || playing++ < MaxPlaying)) wanted.Add(item);
            else if (player) others.Add(item);
        }
        foreach (Item item in others) Unload(item);
        foreach (Item item in wanted) Load(item);
    }

    static void Resize(dynamic card)
    {
        double size = sldSize.Value;
        card.Child.Width = size;
        card.Child.Children[0].Height = size * 0.7;
    }

    static void Unload(Item item)
    {
        if (item.View == null) return;
        dynamic view = item.View;
        item.View = null;
        if (IsPlayer((object)view)) view.Close();
        item.Clip = null;
        if (sound == item) sound = null;
        ((dynamic)item.Box).Children.Remove(view);
    }

    static void Load(Item item)
    {
        if (item.View != null || item.Kind == Kind.Audio || item.Kind == Kind.Lut) return;
        dynamic box = item.Box, status = item.Status;
        if (item.Error != null) { status.Text = "تعذر العرض"; return; }
        try
        {
            if (item.Kind == Kind.Font)
            {
                dynamic sample = Text("أبجد هوز\nAbc 123", "White", "20");
                Set((object)sample, "TextAlignment", "Center"); Set((object)sample, "VerticalAlignment", "Center");
                var families = (System.Collections.IEnumerable)Core.GetType("System.Windows.Media.Fonts", true)
                    .GetMethod("GetFontFamilies", new[] { typeof(string) }).Invoke(null, new object[] { item.File });
                foreach (dynamic family in families) { sample.FontFamily = family; break; }
                box.Children.Insert(0, sample);
                item.View = (object)sample;
                return;
            }

            if (item.Kind == Kind.Picture)
            {
                dynamic image = New(Framework, "System.Windows.Controls.Image");
                object bitmap;
                string key = PreviewPath(item.File);
                if (!pictures.TryGetValue(key, out bitmap)) pictures[key] = bitmap = Bitmap(item.File, 320);
                image.Source = (dynamic)bitmap;
                box.Children.Insert(0, image);
                item.View = (object)image;
                return;
            }

            if (File.Exists(FfmpegPath)) { ShowClip(item); return; }

            dynamic media = New(Framework, "System.Windows.Controls.MediaElement");
            Set((object)media, "LoadedBehavior", "Manual");
            Set((object)media, "UnloadedBehavior", "Close");
            Set((object)media, "Stretch", "Uniform");
            media.IsMuted = true;
            On((object)media, "MediaEnded", (s, e) => { s.Position = TimeSpan.FromMilliseconds(1); s.Play(); });
            On((object)media, "MediaFailed", (s, e) =>
            {
                if (!object.ReferenceEquals(item.View, (object)s)) return;
                Unload(item);
                item.Error = "failed";
                status.Text = "تعذر العرض";
                if (!File.Exists(FfmpegPath) && !asked)
                {
                    asked = true;
                    Ui(InstallFfmpeg);
                }
            });
            status.Text = "";
            box.Children.Insert(0, media);
            item.View = (object)media;
            media.Source = new Uri(item.File);
            media.Play();
        }
        catch (Exception ex)
        {
            item.Error = ex.Message;
            status.Text = "تعذر العرض";
        }
    }

    // A short explanation under a control after the mouse rests on it.
    static void Hint(string control, string text)
    {
        object target = (object)Find(control);
        dynamic t = Text(text, "Black", "12");
        Set((object)t, "FlowDirection", "RightToLeft"); Set((object)t, "MaxWidth", "280"); Set((object)t, "Margin", "2");
        ((dynamic)target).ToolTip = t;
        Type service = Framework.GetType("System.Windows.Controls.ToolTipService", true);
        service.GetMethod("SetInitialShowDelay").Invoke(null, new object[] { target, 1000 });
        service.GetMethod("SetBetweenShowDelay").Invoke(null, new object[] { target, 0 });
        service.GetMethod("SetShowDuration").Invoke(null, new object[] { target, 15000 });
        service.GetMethod("SetPlacement").Invoke(null, new object[] { target,
            Enum.Parse(Framework.GetType("System.Windows.Controls.Primitives.PlacementMode", false) ?? Core.GetType("System.Windows.Controls.Primitives.PlacementMode", true), "Bottom") });
    }

    static void Hints()
    {
        Hint("btnFolder", "تختار المجلد اللي فيه ملحقاتك، وينحفظ للمرة الجاية");
        Hint("btnRefresh", "يقرأ المجلد من جديد إذا أضفت أو حذفت ملفات");
        Hint("btnCapCut", "يصغّر البرنامج على جنب الشاشة وفوق كل النوافذ، عشان تسحب لكب كت");
        Hint("btnFfmpeg", "ينزّل أداة FFmpeg مرة وحدة عشان تنعرض كل صيغ الفيديو");
        Hint("btnUpdate", "يشوف إذا فيه نسخة جديدة ويثبتها على طول");
        Hint("chkTop", "يخلي البرنامج ظاهر فوق باقي البرامج");
        Hint("btnLibrary", "صفحة الأنيميشن والصور");
        Hint("btnNews", "وش تغيّر في كل إصدار");
        Hint("txtSearch", "اكتب جزء من اسم الملف أو المجلد");
        Hint("sldSize", "يكبّر ويصغّر المعاينات");
        Hint("btnMake", "يسوي مجلد لكل قسم داخل مجلد الملحقات، عشان ترتب ملفاتك");
    }

    static object Card(Item item)
    {
        string file = item.File;
        dynamic card = New(Framework, "System.Windows.Controls.Border");
        dynamic stack = New(Framework, "System.Windows.Controls.StackPanel");
        dynamic box = New(Framework, "System.Windows.Controls.Grid");
        dynamic name = New(Framework, "System.Windows.Controls.TextBlock");
        Set((object)card, "Margin", "5"); Set((object)card, "Padding", "5"); Set((object)card, "CornerRadius", "12");
        Set((object)card, "Background", "#1B1B25"); Set((object)card, "Cursor", "Hand");
        Set((object)box, "Background", "#55555F"); Set((object)box, "FlowDirection", "LeftToRight");
        Set((object)name, "Foreground", "#D5D5E2");
        Set((object)name, "TextTrimming", "CharacterEllipsis"); Set((object)name, "Margin", "2,6,2,0");
        name.Text = (favorites.Contains(file) ? "★ " : "") + Path.GetFileName(file);
        Direction((object)name, Path.GetFileName(file));
        dynamic status = Text(Icon(item.Kind), "White", item.Kind == Kind.Audio || item.Kind == Kind.Lut ? "22" : "12");
        Set((object)status, "FlowDirection", "RightToLeft"); Set((object)status, "TextAlignment", "Center");
        Set((object)status, "VerticalAlignment", "Center"); Set((object)status, "Margin", "6");
        Tip((object)card, Path.GetFileName(file), (item.Kind == Kind.Audio ? "اضغط للتشغيل، واسحبها لكب كت" : item.Kind == Kind.Font ? "اضغط مرتين لفتح مكان الخط وتثبيته" : "اسحبها لكب كت، أو اضغط مرتين لفتح مكانها") + "\nالزر اليمين: إضافة أو إزالة من المفضلة");
        box.Children.Add(status);
        item.Box = (object)box;
        item.Status = (object)status;

        stack.Children.Add(box);
        stack.Children.Add(name);
        card.Child = stack;
        Resize(card);

        On((object)card, "PreviewMouseLeftButtonDown", (s, e) =>
        {
            if ((int)e.ClickCount == 2)
            {
                dragStart = null;
                System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + file + "\"");
            }
            else dragStart = e.GetPosition(window);
        });
        On((object)card, "PreviewMouseLeftButtonUp", (s, e) =>
        {
            bool click = (object)dragStart != null;
            dragStart = null;
            if (click && item.Kind == Kind.Audio) PlaySound(item);
        });
        On((object)card, "MouseRightButtonUp", (s, e) => { e.Handled = true; Ui(() => ToggleFavorite(item)); });
        On((object)card, "PreviewMouseMove", (s, e) =>
        {
            if (e.LeftButton.ToString() != "Pressed" || (object)dragStart == null) return;
            dynamic p = e.GetPosition(window);
            if (Math.Abs((double)(p.X - dragStart.X)) < 6 && Math.Abs((double)(p.Y - dragStart.Y)) < 6) return;
            dragStart = null;
            dynamic data = New(Core, "System.Windows.DataObject");
            data.SetData("FileDrop", (object)new[] { file });
            Core.GetType("System.Windows.DragDrop", true).GetMethod("DoDragDrop")
                .Invoke(null, new object[] { (object)s, (object)data, EnumValue("System.Windows.DragDropEffects", "Copy") });
        });
        return (object)card;
    }
}
