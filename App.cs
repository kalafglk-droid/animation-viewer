using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Animation Viewer")]
[assembly: AssemblyProduct("Animation Viewer")]
[assembly: AssemblyVersion("1.2.0.0")]

// WPF is part of Windows' .NET Framework and is loaded at run time.
class App
{
    const string Token = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";
    static Assembly Framework, Core;
    static dynamic window, gallery, txtSearch, lblInfo, sldSize, btnPrev, btnNext, chkTop, scroll;
    static string folder;
    static List<string> all = new List<string>(), shown = new List<string>();
    static int page;
    const int PageSize = 12;
    static dynamic dragStart;
    static string[] extensions = { ".mp4", ".mov", ".webm", ".wmv", ".avi", ".gif", ".png", ".jpg", ".jpeg" };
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
  xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' Title='عارض الانميشن' Width='900' Height='650'
  MinWidth='680' MinHeight='400' Background='#16161A' FlowDirection='RightToLeft' WindowStartupLocation='CenterScreen' AllowDrop='True'>
  <DockPanel Margin='10'>
    <DockPanel DockPanel.Dock='Top' Margin='0,0,0,8'>
      <Image Name='imgLogo' Width='36' Height='36' Margin='0,0,8,0' FlowDirection='LeftToRight'/>
      <Button Name='btnFolder' Content='اختر المجلد' Padding='14,6' Margin='0,0,8,0'/>
      <Button Name='btnRefresh' DockPanel.Dock='Right' Content='تحديث القائمة' Padding='14,6' Margin='8,0,0,0'/>
      <Button Name='btnUpdate' DockPanel.Dock='Right' Content='تحديث البرنامج' Padding='10,6' Margin='8,0,0,0'/>
      <CheckBox Name='chkTop' DockPanel.Dock='Right' Content='فوق كل النوافذ' Foreground='White' VerticalAlignment='Center' Margin='8,0,0,0'/>
      <TextBox Name='txtSearch' Padding='6' ToolTip='ابحث باسم الملف أو المجلد'/>
    </DockPanel>
    <DockPanel DockPanel.Dock='Bottom' Margin='0,8,0,0'>
      <Button Name='btnPrev' Content='السابق' Padding='14,5'/>
      <Button Name='btnNext' DockPanel.Dock='Right' Content='التالي' Padding='14,5'/>
      <Slider Name='sldSize' DockPanel.Dock='Right' Width='130' Minimum='110' Maximum='320' Value='190' VerticalAlignment='Center' Margin='10,0'/>
      <TextBlock Name='lblInfo' Foreground='#CCCCCC' HorizontalAlignment='Center' VerticalAlignment='Center'/>
    </DockPanel>
    <ScrollViewer Name='scroll' VerticalScrollBarVisibility='Auto' HorizontalScrollBarVisibility='Disabled'>
      <WrapPanel Name='gallery'/>
    </ScrollViewer>
  </DockPanel>
</Window>";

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
        window = Framework.GetType("System.Windows.Markup.XamlReader", true)
            .GetMethod("Parse", new[] { typeof(string) }).Invoke(null, new object[] { Xaml });
        gallery = Find("gallery"); txtSearch = Find("txtSearch"); lblInfo = Find("lblInfo"); sldSize = Find("sldSize");
        btnPrev = Find("btnPrev"); btnNext = Find("btnNext"); chkTop = Find("chkTop"); scroll = Find("scroll");
        window.Icon = (dynamic)Picture("logo.ico");
        dynamic logo = Find("imgLogo");
        logo.Source = (dynamic)Picture("logo.png");

        On((object)Find("btnFolder"), "Click", (s, e) =>
        {
            using (var dlg = new FolderBrowserDialog())
                if (dlg.ShowDialog() == DialogResult.OK) SetFolder(dlg.SelectedPath);
        });
        On((object)Find("btnRefresh"), "Click", (s, e) => ReadFolder());
        On((object)Find("btnUpdate"), "Click", (s, e) => Update());
        try { File.Delete(Application.ExecutablePath + ".old"); } catch { }
        On((object)btnPrev, "Click", (s, e) => { page--; ShowPage(); });
        On((object)btnNext, "Click", (s, e) => { page++; ShowPage(); });
        On((object)chkTop, "Click", (s, e) => { window.Topmost = (bool)chkTop.IsChecked; });
        On((object)txtSearch, "TextChanged", (s, e) => { if (folder != null) Filter(); });
        On((object)sldSize, "ValueChanged", (s, e) => { foreach (dynamic c in gallery.Children) Resize(c); });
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
        On((object)window, "Closed", (s, e) => Clear());

        try { folder = File.ReadAllText(Path.Combine(settingsDir, "folder.txt")).Trim(); } catch { }
        ReadFolder();
        window.ShowDialog();
    }

    const string UpdateUrl = "https://raw.githubusercontent.com/kalafglk-droid/animation-viewer/main/dist/";

    static void Update()
    {
        string exe = Application.ExecutablePath, fresh = exe + ".new", old = exe + ".old";
        try
        {
            System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; // TLS 1.2
            string nocache = "?t=" + DateTime.UtcNow.Ticks;
            Version current = Assembly.GetExecutingAssembly().GetName().Version, latest;
            using (var web = new System.Net.WebClient())
            {
                latest = new Version(web.DownloadString(UpdateUrl + "version.txt" + nocache).Trim());
                if (latest <= current) { MessageBox.Show("عندك آخر نسخة (" + current + ")", "عارض الانميشن"); return; }
                if (MessageBox.Show("فيه نسخة جديدة " + latest + "، تبي تحدّث الحين؟", "عارض الانميشن",
                    MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                web.DownloadFile(UpdateUrl + "AnimationViewer.exe" + nocache, fresh);
            }
            if (AssemblyName.GetAssemblyName(fresh).Version != latest)
                throw new InvalidDataException("الملف المنزّل ما يطابق رقم النسخة، جرّب بعد شوي.");
            File.Delete(old);
            File.Move(exe, old);
            try { File.Move(fresh, exe); }
            catch { File.Move(old, exe); throw; }
            System.Diagnostics.Process.Start(exe);
            window.Close();
        }
        catch (Exception ex) { MessageBox.Show("ما قدرت أحدّث:\n" + ex.Message, "عارض الانميشن"); }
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
        page = 0;
        ShowPage();
    }

    static void Clear()
    {
        foreach (dynamic c in gallery.Children)
            foreach (dynamic v in c.Child.Children[0].Children)
                if (((object)v).GetType().Name == "MediaElement") v.Close();
        gallery.Children.Clear();
    }

    static void ShowPage()
    {
        Clear();
        int pages = Math.Max(1, (shown.Count + PageSize - 1) / PageSize);
        page = Math.Min(Math.Max(0, page), pages - 1);
        foreach (string f in shown.Skip(page * PageSize).Take(PageSize)) gallery.Children.Add((dynamic)Card(f));
        lblInfo.Text = folder == null ? "ارمِ مجلد الملحقات هنا، أو اضغط \"اختر المجلد\""
            : shown.Count + " ملف - صفحة " + (page + 1) + " من " + pages;
        btnPrev.IsEnabled = page > 0;
        btnNext.IsEnabled = page < pages - 1;
        scroll.ScrollToTop();
    }

    static void Resize(dynamic card)
    {
        double size = sldSize.Value;
        card.Child.Width = size;
        card.Child.Children[0].Height = size * 0.7;
    }

    static object Card(string file)
    {
        dynamic card = New(Framework, "System.Windows.Controls.Border");
        dynamic stack = New(Framework, "System.Windows.Controls.StackPanel");
        dynamic box = New(Framework, "System.Windows.Controls.Grid");
        dynamic name = New(Framework, "System.Windows.Controls.TextBlock");
        Set((object)card, "Margin", "5"); Set((object)card, "Padding", "5"); Set((object)card, "CornerRadius", "8");
        Set((object)card, "Background", "#2A2A31"); Set((object)card, "Cursor", "Hand");
        Set((object)box, "Background", "#55555F"); Set((object)box, "FlowDirection", "LeftToRight");
        Set((object)name, "Foreground", "White"); Set((object)name, "FlowDirection", "LeftToRight");
        Set((object)name, "TextTrimming", "CharacterEllipsis"); Set((object)name, "Margin", "0,5,0,0");
        name.Text = Path.GetFileName(file);
        card.ToolTip = Path.GetFileName(file) + "\nاسحبها لكب كت، أو اضغط مرتين لفتح مكانها";

        string ext = Path.GetExtension(file).ToLowerInvariant();
        if (ext == ".png" || ext == ".jpg" || ext == ".jpeg")
        {
            dynamic image = New(Framework, "System.Windows.Controls.Image");
            try
            {
                dynamic bmp = New(Core, "System.Windows.Media.Imaging.BitmapImage");
                bmp.BeginInit();
                Set((object)bmp, "CacheOption", "OnLoad");
                bmp.DecodePixelWidth = 320;
                bmp.UriSource = new Uri(file);
                bmp.EndInit();
                image.Source = bmp;
            }
            catch (Exception) { name.Text = "(تعذر العرض) " + Path.GetFileName(file); }
            box.Children.Add(image);
        }
        else
        {
            dynamic media = New(Framework, "System.Windows.Controls.MediaElement");
            Set((object)media, "LoadedBehavior", "Manual");
            Set((object)media, "UnloadedBehavior", "Close");
            Set((object)media, "Stretch", "Uniform");
            media.IsMuted = true;
            On((object)media, "MediaEnded", (s, e) => { s.Position = TimeSpan.FromMilliseconds(1); s.Play(); });
            On((object)media, "MediaFailed", (s, e) => { name.Text = "(تعذر العرض) " + Path.GetFileName(file); });
            box.Children.Add(media);
            media.Source = new Uri(file);
            media.Play();
        }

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
