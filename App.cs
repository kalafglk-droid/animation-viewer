using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Animation Viewer")]
[assembly: AssemblyProduct("Animation Viewer")]
[assembly: AssemblyVersion("1.5.0.0")]

// WPF is part of Windows' .NET Framework and is loaded at run time.
class App
{
    const string Token = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
    static Assembly Framework, Core;
    static dynamic window, galleryAnim, galleryImg, txtSearch, lblInfo, sldSize, chkTop, scroll;
    static string folder;
    static List<string> all = new List<string>(), shown = new List<string>();
    static readonly List<Item> items = new List<Item>();
    static bool dirty, animClosed, imgClosed;
    static object timer;
    const int MaxPlaying = 36;

    class Item
    {
        public string File, Error;
        public object Card, Box, Status, View;
        public bool IsImage, Converting, NeedsPreview;
    }
    static dynamic dragStart;
    static string[] extensions = { ".mp4", ".mov", ".webm", ".wmv", ".avi", ".mkv", ".m4v", ".flv", ".mpg", ".mpeg", ".gif", ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".ico" };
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
    <DockPanel DockPanel.Dock='Top' Margin='0,0,0,10'>
      <Image Name='imgLogo' Width='40' Height='40' Margin='0,0,10,0' FlowDirection='LeftToRight'/>
      <StackPanel DockPanel.Dock='Right' Orientation='Horizontal' VerticalAlignment='Center'>
        <Button Name='btnLibrary' Content='الملحقات' Margin='0,0,6,0'/>
        <Button Name='btnNews' Content='الجديد'/>
      </StackPanel>
      <StackPanel VerticalAlignment='Center'>
        <TextBlock Text='عارض الانميشن' FontSize='17' FontWeight='Bold' TextTrimming='CharacterEllipsis'/>
        <TextBlock Name='lblVersion' Foreground='#8A8AA0' FontSize='11'/>
      </StackPanel>
    </DockPanel>
    <WrapPanel DockPanel.Dock='Top'>
      <Button Name='btnFolder' Content='اختر المجلد' Margin='0,0,8,8'/>
      <Button Name='btnRefresh' Content='تحديث القائمة' Margin='0,0,8,8'/>
      <Button Name='btnCapCut' Content='وضع كب كت' Margin='0,0,8,8'/>
      <Button Name='btnFfmpeg' Content='تفعيل كل الصيغ' Margin='0,0,8,8'/>
      <Button Name='btnUpdate' Content='تحديث البرنامج' Margin='0,0,8,8'/>
      <CheckBox Name='chkTop' Content='فوق كل النوافذ' Foreground='#ECECF4' VerticalAlignment='Center' Margin='0,0,0,8'/>
    </WrapPanel>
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
        <StackPanel FlowDirection='RightToLeft' Margin='0,0,6,0'>
          <Button Name='hdrAnim' HorizontalAlignment='Stretch' Margin='0,0,0,6'/>
          <WrapPanel Name='galleryAnim' Margin='0,0,0,10'/>
          <Button Name='hdrImg' HorizontalAlignment='Stretch' Margin='0,0,0,6'/>
          <WrapPanel Name='galleryImg'/>
        </StackPanel>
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
        foreach (string n in new[] { "scroll", "searchRow", "bottomBar" }) Set((object)Find(n), "Visibility", showNews ? "Collapsed" : "Visible");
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
        galleryAnim = Find("galleryAnim"); galleryImg = Find("galleryImg"); txtSearch = Find("txtSearch"); lblInfo = Find("lblInfo"); sldSize = Find("sldSize");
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
        On((object)Find("hdrAnim"), "Click", (s, e) => { animClosed = !animClosed; Sections(); });
        On((object)Find("hdrImg"), "Click", (s, e) => { imgClosed = !imgClosed; Sections(); });
        On((object)scroll, "ScrollChanged", (s, e) => dirty = true);
        Hints();
        StartTimer();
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
                        dynamic button = Find("btnUpdate");
                        button.Content = "حدّث الآن إلى " + latest.ToString(2);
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
    static bool asked, installing, working, closing;
    static System.Diagnostics.Process running;
    static readonly Queue<KeyValuePair<string[], Action<string>>> jobs = new Queue<KeyValuePair<string[], Action<string>>>();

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

    static void Enqueue(string file, string preview, Action<string> done)
    {
        lock (jobs)
        {
            jobs.Enqueue(new KeyValuePair<string[], Action<string>>(new[] { file, preview }, done));
            if (working) return;
            working = true;
        }
        new System.Threading.Thread(Work) { IsBackground = true }.Start();
    }

    static void Work()
    {
        while (true)
        {
            KeyValuePair<string[], Action<string>> job;
            lock (jobs)
            {
                if (jobs.Count == 0 || closing) { working = false; return; }
                job = jobs.Dequeue();
            }
            string error;
            try { error = Convert(job.Key[0], job.Key[1]); }
            catch (Exception ex) { error = ex.Message; }
            if (!closing) { var done = job.Value; Ui(() => done(error)); }
        }
    }

    // Small H.264 copy for display only; transparency is drawn over grey. The original is never changed.
    static string Convert(string file, string preview)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(preview));
        string temp = preview + ".part.mp4";
        string error = null;
        bool webm = Path.GetExtension(file).ToLowerInvariant() == ".webm";
        // The libvpx decoder keeps WebM transparency; fall back to the default decoder for other codecs.
        foreach (string decoder in webm ? new[] { "-c:v libvpx-vp9 ", "" } : new[] { "" })
        {
            var start = new System.Diagnostics.ProcessStartInfo(FfmpegPath,
                "-y -nostdin -v error " + decoder + "-i \"" + file + "\" -t 15 -an -filter_complex " +
                "\"[0:v:0]scale=360:-2,format=rgba,split[a][b];[a]drawbox=c=0x55555F:t=fill:replace=1[bg];" +
                "[bg][b]overlay=format=auto,format=yuv420p\" -c:v libx264 -preset veryfast -crf 26 \"" + temp + "\"")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
            var log = new System.Text.StringBuilder();
            using (var process = new System.Diagnostics.Process { StartInfo = start })
            {
                process.ErrorDataReceived += (s, e) => { if (e.Data != null && log.Length < 600) log.AppendLine(e.Data); };
                process.Start();
                running = process;
                process.BeginErrorReadLine();
                if (!process.WaitForExit(120000)) { process.Kill(); log.AppendLine("timeout"); }
                process.WaitForExit();
                running = null;
                if (process.ExitCode == 0 && File.Exists(temp))
                {
                    File.Delete(preview);
                    File.Move(temp, preview);
                    return null;
                }
            }
            error = log.ToString().Trim();
            try { File.Delete(temp); } catch { }
        }
        return string.IsNullOrEmpty(error) ? "FFmpeg failed" : error;
    }

    static void StopConverting()
    {
        closing = true;
        try { var p = running; if (p != null) p.Kill(); } catch { }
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
        galleryAnim.Children.Clear();
        galleryImg.Children.Clear();
    }

    // Every file gets a card; only the cards on screen load their picture or video.
    static void ShowPage()
    {
        Clear();
        lock (jobs) jobs.Clear();
        foreach (string f in shown)
        {
            var item = new Item { File = f, IsImage = imageExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()) };
            item.Card = Card(item);
            items.Add(item);
            (item.IsImage ? galleryImg : galleryAnim).Children.Add((dynamic)item.Card);
        }
        lblInfo.Text = folder == null ? "ارمِ مجلد الملحقات هنا، أو اضغط \"اختر المجلد\"" : "عدد الملفات: " + shown.Count;
        Sections();
        scroll.ScrollToTop();
    }

    static void Sections()
    {
        int images = items.Count(i => i.IsImage);
        Find("hdrAnim").Content = (animClosed ? "◂" : "▾") + "  الأنيميشن (" + (items.Count - images) + ")";
        Find("hdrImg").Content = (imgClosed ? "◂" : "▾") + "  الصور (" + images + ")";
        Set((object)galleryAnim, "Visibility", animClosed ? "Collapsed" : "Visible");
        Set((object)galleryImg, "Visibility", imgClosed ? "Collapsed" : "Visible");
        dirty = true;
    }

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
            if (near && (item.IsImage || playing++ < MaxPlaying)) wanted.Add(item);
            else others.Add(item);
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
        if (!item.IsImage) view.Close();
        ((dynamic)item.Box).Children.Remove(view);
    }

    static void Load(Item item)
    {
        if (item.View != null) return;
        dynamic box = item.Box, status = item.Status;
        if (item.Error != null) { status.Text = "تعذر العرض"; return; }
        try
        {
            if (item.IsImage)
            {
                dynamic image = New(Framework, "System.Windows.Controls.Image");
                dynamic bmp = New(Core, "System.Windows.Media.Imaging.BitmapImage");
                bmp.BeginInit();
                Set((object)bmp, "CacheOption", "OnLoad");
                bmp.DecodePixelWidth = 320;
                bmp.UriSource = new Uri(item.File);
                bmp.EndInit();
                image.Source = bmp;
                box.Children.Insert(0, image);
                item.View = (object)image;
                return;
            }

            string preview = PreviewPath(item.File), ext = Path.GetExtension(item.File).ToLowerInvariant();
            bool converted = File.Exists(preview);
            if (!converted && File.Exists(FfmpegPath) && (item.NeedsPreview || ext == ".mov" || ext == ".webm"))
            {
                status.Text = "جاري التجهيز...";
                if (item.Converting) return;
                item.Converting = true;
                Enqueue(item.File, preview, error =>
                {
                    item.Converting = false;
                    item.Error = error;
                    if (error != null) Tip(item.Card, Path.GetFileName(item.File), error);
                    status.Text = error == null ? "" : "تعذر العرض";
                    dirty = true;
                });
                return;
            }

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
                if (!converted && File.Exists(FfmpegPath)) { item.NeedsPreview = true; dirty = true; return; }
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
            media.Source = new Uri(converted ? preview : item.File);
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
        Hint("hdrAnim", "اضغط لإخفاء أو إظهار قسم الأنيميشن");
        Hint("hdrImg", "اضغط لإخفاء أو إظهار قسم الصور");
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
        name.Text = Path.GetFileName(file);
        Direction((object)name, name.Text);
        dynamic status = Text("", "White", "12");
        Set((object)status, "FlowDirection", "RightToLeft"); Set((object)status, "TextAlignment", "Center");
        Set((object)status, "VerticalAlignment", "Center"); Set((object)status, "Margin", "6");
        Tip((object)card, Path.GetFileName(file), "اسحبها لكب كت، أو اضغط مرتين لفتح مكانها");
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
