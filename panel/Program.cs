using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Panel;

public record Look(string[] Sprite, Dictionary<string, string> Colors);
public record Message(string Type, double X, double Y, string? Text, string? Tag, bool On, bool Peek, bool Startup, string? Choice, Dictionary<string, Look>? Critters, string[]? Names, Dictionary<string, string>? Skins);

// The pet sends one JSON message per line on stdin; clicks go back the same way on stdout.
public static class Program
{
    static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
    static readonly Dictionary<string, ImageSource> Faces = new();
    static string[] names = [];

    public static ImageSource? Face(string name) => Faces.GetValueOrDefault(name);

    public static void Tell(string type, string text = "") =>
        Console.Out.WriteLine(JsonSerializer.Serialize(new { type, text }));

    static ImageSource Draw(Look look)
    {
        int width = look.Sprite[0].Length, height = look.Sprite.Length;
        var pixels = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var key = look.Sprite[y][x];
                if (key == '.') continue;
                var color = (Color)ColorConverter.ConvertFromString(look.Colors[key.ToString()]);
                new[] { color.B, color.G, color.R, (byte)255 }.CopyTo(pixels, (y * width + x) * 4);
            }
        return BitmapSource.Create(width, height, 96, 96, PixelFormats.Bgra32, null, pixels, width * 4);
    }

    static ImageSource Load(string path)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri(path);
        image.EndInit();
        return image;
    }

    public static void Place(Window window, double x, double y)
    {
        if (!window.IsVisible) { window.Left = -9999; window.Show(); }
        window.UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(window);
        window.Left = Math.Max(SystemParameters.VirtualScreenLeft, x / dpi.DpiScaleX - window.ActualWidth);
        window.Top = Math.Max(SystemParameters.VirtualScreenTop, y / dpi.DpiScaleY - window.ActualHeight);
        window.Activate();
    }

    [STAThread]
    public static void Main(string[] args)
    {
        if (args is ["--cut", var source, var target]) { Cutout.Save(source, target); return; }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/Panel;component/Theme.xaml", UriKind.Relative) });
        var chat = new ChatWindow();
        var menu = new MenuWindow();

        void Handle(Message m)
        {
            switch (m.Type)
            {
                case "init":
                    foreach (var (name, look) in m.Critters!) Faces[name] = Draw(look);
                    names = m.Names!;
                    foreach (var (name, path) in m.Skins!) Faces[name] = Load(path);
                    menu.Folder = m.Text!;
                    break;
                case "menu": menu.Fill(names, m.Choice!, m.On, m.Peek, m.Startup); Place(menu, m.X, m.Y); menu.Ask.Focus(); break;
                case "chat": chat.Wear(m.Choice!); Place(chat, m.X, m.Y); chat.Entry.Focus(); break;
                case "write": chat.Write(m.Text!, m.Tag ?? ""); break;
                case "confirm": chat.Confirm.Visibility = m.On ? Visibility.Visible : Visibility.Collapsed; chat.Bottom(); break;
                case "busy": chat.Busy.Visibility = m.On ? Visibility.Visible : Visibility.Collapsed; break;
            }
        }

        new Thread(() =>
        {
            while (Console.In.ReadLine() is { } line)
            {
                var message = JsonSerializer.Deserialize<Message>(line, Options)!;
                app.Dispatcher.Invoke(() => Handle(message));
            }
            app.Dispatcher.Invoke(app.Shutdown);
        }) { IsBackground = true }.Start();
        app.Run();
    }
}

public partial class MenuWindow : Window
{
    public string Folder = "";
    bool filling;

    public MenuWindow()
    {
        InitializeComponent();
        Deactivated += (_, _) => Hide();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Hide(); };
        Ask.Click += (_, _) => { Hide(); Program.Tell("open"); };
        Quiet.Checked += (_, _) => { if (!filling) Program.Tell("quiet", "on"); };
        Quiet.Unchecked += (_, _) => { if (!filling) Program.Tell("quiet"); };
        Peek.Checked += (_, _) => { Label(); if (!filling) Program.Tell("peek", "on"); };
        Peek.Unchecked += (_, _) => { Label(); if (!filling) Program.Tell("peek"); };
        Startup.Checked += (_, _) => { Label(); if (!filling) Program.Tell("startup", "on"); };
        Startup.Unchecked += (_, _) => { Label(); if (!filling) Program.Tell("startup"); };
        Add.Click += (_, _) => { Hide(); AddCritter(); };
        Bye.Click += (_, _) => Program.Tell("quit");
    }

    void AddCritter()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Pick a picture for your critter", Filter = "Pictures|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp" };
        if (dialog.ShowDialog() != true) return;
        var stem = Path.GetFileNameWithoutExtension(dialog.FileName).Trim();
        if (stem.Length > 12) stem = stem[..12].Trim();
        var name = stem;
        for (var i = 2; Program.Face(name) != null || File.Exists(Path.Combine(Folder, name + ".png")); i++) name = $"{stem} {i}";
        try
        {
            Directory.CreateDirectory(Folder);
            Cutout.Save(dialog.FileName, Path.Combine(Folder, name + ".png"));
            Program.Tell("added", name);
        }
        catch (Exception error) when (error is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            MessageBox.Show("I couldn't use that picture.\n\n" + error.Message, "Desktop critter");
        }
    }

    void Label()
    {
        Peek.Content = Peek.IsChecked == true ? "Peeking at your screen: on" : "Peeking at your screen: off";
        Startup.Content = Startup.IsChecked == true ? "Start with Windows: on" : "Start with Windows: off";
    }

    public void Fill(string[] names, string choice, bool quiet, bool peek, bool startup)
    {
        filling = true;
        Quiet.IsChecked = quiet;
        Peek.IsChecked = peek;
        Startup.IsChecked = startup;
        Label();
        filling = false;
        Critters.Children.Clear();
        foreach (var name in names)
        {
            var stack = new StackPanel();
            if (Program.Face(name) is { } face)
            {
                var image = new Image { Source = face, Width = 60, Height = 45 };
                RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.NearestNeighbor);
                stack.Children.Add(image);
            }
            stack.Children.Add(new TextBlock { Text = name, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0), FontSize = 12 });
            var button = new RadioButton { Style = (Style)FindResource("Item"), Content = stack, IsChecked = name == choice, Padding = new Thickness(6), HorizontalContentAlignment = HorizontalAlignment.Center };
            System.Windows.Automation.AutomationProperties.SetName(button, name);
            button.Checked += (_, _) => Program.Tell("pick", name);
            Critters.Children.Add(button);
        }
    }
}

public partial class ChatWindow : Window
{
    public ChatWindow()
    {
        InitializeComponent();
        Closing += (_, e) => { e.Cancel = true; Hide(); };
        Header.MouseLeftButtonDown += (_, _) => DragMove();
        Hide_.Click += (_, _) => Hide();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Hide(); };
        Entry.TextChanged += (_, _) => Hint.Visibility = Entry.Text == "" ? Visibility.Visible : Visibility.Collapsed;
        Entry.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter || Entry.Text.Trim() == "" || Busy.IsVisible) return;
            Program.Tell("send", Entry.Text.Trim());
            Entry.Clear();
        };
        Allow.Click += (_, _) => Program.Tell("allow");
        Deny.Click += (_, _) => Program.Tell("deny");
    }

    public void Wear(string name)
    {
        Face.Source = Program.Face(name);
        Name_.Text = Face.Source == null ? "Ask Fo" : name;
    }

    public void Bottom() => Dispatcher.BeginInvoke(Scroll.ScrollToEnd, System.Windows.Threading.DispatcherPriority.Background);

    public void Write(string text, string tag)
    {
        var mine = tag == "you";
        var code = tag == "code";
        Log.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(14),
            Background = (Brush)FindResource(mine ? "Pink" : "Dusk"),
            Padding = new Thickness(10, 7, 10, 7),
            Margin = new Thickness(mine ? 40 : 0, 0, mine || code ? 0 : 40, 8),
            HorizontalAlignment = mine ? HorizontalAlignment.Right : HorizontalAlignment.Left,
            Child = new TextBox
            {
                Text = text, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, BorderThickness = new Thickness(0), Background = Brushes.Transparent, IsTabStop = false,
                Foreground = code ? Brushes.MediumVioletRed : (Brush)FindResource("Ink"),
                FontFamily = new FontFamily(code ? "Consolas" : "Segoe UI"),
            },
        });
        Bottom();
    }
}
