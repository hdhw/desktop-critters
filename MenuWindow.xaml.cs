using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace DesktopCritters;

public partial class MenuWindow : Window
{
    readonly Settings settings;
    readonly HashSet<string> taken = new(StringComparer.OrdinalIgnoreCase);
    const string Tip = "Tap to bring critters out or send them home";
    UIElement[] tiles = [];
    bool filling, dressing, tuning;

    public event Action? AskFo, Fed, Surprised, Partied, Performed;
    public event Action<Game>? Played;
    // No show means a random one.
    public event Action<Show?>? Watched;
    public event Action? SwitchedOff;
    public Func<bool> OnAir { get; init; } = () => false;
    public Func<(string Name, IEnumerable<(string, ImageSource, bool)> Items)>? Closet;
    public Action<string, bool>? Wore;
    public event Action<string>? Added;
    // Answers whether that critter ended up on screen.
    public Func<string, bool, bool>? Picked;
    public event Action<bool>? Hushed;

    public MenuWindow(Settings settings)
    {
        this.settings = settings;
        InitializeComponent();
        Deactivated += (_, _) => Hide();
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) Hide(); };
        Ask.Click += (_, _) => { Hide(); AskFo?.Invoke(); };
        Snack.Click += (_, _) => { Hide(); Fed?.Invoke(); };
        Surprise.Click += (_, _) => { Hide(); Surprised?.Invoke(); };
        Dance.Click += (_, _) => { Hide(); Partied?.Invoke(); };
        Dress.Click += (_, _) => { if (dressing) ShowCritters(); else ShowCloset(); };
        Watch.Click += (_, _) => { if (tuning) ShowCritters(); else ShowGuide(); };
        Perform.Click += (_, _) => { Hide(); Performed?.Invoke(); };
        Tower.Click += (_, _) => { Hide(); Played?.Invoke(Game.Tower); };
        Parade.Click += (_, _) => { Hide(); Played?.Invoke(Game.Parade); };
        Chase.Click += (_, _) => { Hide(); Played?.Invoke(Game.Tag); };
        Add.Click += (_, _) => { Hide(); AddCritter(); };
        Bye.Click += (_, _) => Application.Current.Shutdown();
        Toggle(Quiet, on => Hushed?.Invoke(on));
        Toggle(Sounds, on => { settings.Sounds = on; settings.Save(); });
        Toggle(Nice, on => { settings.PlayNice = on; settings.Save(); });
        Toggle(Peeking, on => { settings.Peek = on; settings.Save(); });
        Toggle(Boot, on => Startup.Enabled = on);
    }

    void Toggle(CheckBox box, Action<bool> change)
    {
        RoutedEventHandler handler = (_, _) => { Label(); if (!filling) change(box.IsChecked == true); };
        box.Checked += handler;
        box.Unchecked += handler;
    }

    void Label()
    {
        Quiet.Content = Quiet.IsChecked == true ? "Shh: no talking" : "Shh: off";
        Sounds.Content = "Noises: " + (Sounds.IsChecked == true ? "on" : "off");
        Nice.Content = Nice.IsChecked == true ? "Play nice: no fights" : "Play nice: off";
        Peeking.Content = "Peeking at your screen: " + (Peeking.IsChecked == true ? "on" : "off");
        Boot.Content = "Start with Windows: " + (Boot.IsChecked == true ? "on" : "off");
    }

    public void Fill(IEnumerable<(string Name, ImageSource Icon)> critters, ICollection<string> chosen, bool quiet, string status)
    {
        Status.Text = status;
        // On short screens the critters scroll, so the buttons below stay reachable.
        Shelf.MaxHeight = Math.Clamp(SystemParameters.WorkArea.Height - 570, 160, 510);
        filling = true;
        (Quiet.IsChecked, Sounds.IsChecked, Nice.IsChecked, Peeking.IsChecked, Boot.IsChecked) = (quiet, settings.Sounds, settings.PlayNice, settings.Peek, Startup.Enabled);
        Label();
        filling = false;
        Critters.Children.Clear();
        taken.Clear();
        foreach (var (name, icon) in critters)
        {
            taken.Add(name);
            Critters.Children.Add(Tile(name, icon, chosen.Contains(name), on => Picked!(name, on)));
        }
        tiles = Critters.Children.Cast<UIElement>().ToArray();
        Label("");
    }

    static StackPanel Face(string name, ImageSource icon)
    {
        var stack = new StackPanel();
        stack.Children.Add(new Image { Source = icon, Width = 60, Height = 45 });
        stack.Children.Add(new TextBlock { Text = name, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0), FontSize = 12 });
        return stack;
    }

    // The TV guide takes the critters' place, like the closet does.
    void ShowGuide()
    {
        Critters.Children.Clear();
        var on = OnAir();
        foreach (var show in DesktopCritters.Show.All.Prepend(null).Prepend(DesktopCritters.Show.Infinite))
        {
            var off = on && show == DesktopCritters.Show.Infinite;
            var name = off ? "Turn off TV" : show?.Name ?? "Surprise me";
            var button = new Button { Style = (Style)FindResource("Item"), Content = Face(name, TvView.Icon(off ? null : show)), Padding = new Thickness(4, 6, 4, 6), HorizontalContentAlignment = HorizontalAlignment.Center, ToolTip = off ? null : show?.Title };
            AutomationProperties.SetName(button, name);
            button.Click += (_, _) => 
            {
                Hide();
                if (off) SwitchedOff?.Invoke();
                else Watched?.Invoke(show);
            };
            Critters.Children.Add(button);
        }
        Label("guide");
        ((UIElement)Critters.Children[0]).Focus();
    }

    void Label(string page, string name = "")
    {
        (dressing, tuning) = (page == "closet", page == "guide");
        Hint.Text = dressing ? $"Tap to dress up {name}" : tuning ? "What's on? Tap a show, then sit back" : Tip;
        Dress.Content = dressing ? "Back to critters" : "Dress up";
        Watch.Content = tuning ? "Back to critters" : "Watch a show";
    }

    CheckBox Tile(string name, ImageSource icon, bool chosen, Func<bool, bool> change)
    {
        var button = new CheckBox { Style = (Style)FindResource("Item"), Content = Face(name, icon), IsChecked = chosen, Padding = new Thickness(6), HorizontalContentAlignment = HorizontalAlignment.Center };
        AutomationProperties.SetName(button, name);
        Toggle(button, on =>
        {
            var result = change(on);
            filling = true;
            button.IsChecked = result;
            filling = false;
        });
        return button;
    }

    // Swaps the critters for things the clicked critter can wear, and back.
    void ShowCloset(string? focus = null)
    {
        var (name, items) = Closet!();
        Critters.Children.Clear();
        foreach (var (item, icon, worn) in items)
        {
            var tile = Tile(item, icon, worn, on => { Wore!(item, on); Dispatcher.BeginInvoke(() => ShowCloset(item)); return on; });
            Critters.Children.Add(tile);
            if (item == focus) tile.Focus();
        }
        Label("closet", name);
    }

    void ShowCritters()
    {
        Critters.Children.Clear();
        foreach (var tile in tiles) Critters.Children.Add(tile);
        Label("");
    }

    void AddCritter()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Title = "Pick a picture for your critter", Filter = "Pictures|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp" };
        if (dialog.ShowDialog() != true) return;
        var stem = Path.GetFileNameWithoutExtension(dialog.FileName).Trim();
        if (stem.Length > 12) stem = stem[..12].Trim();
        var name = stem;
        for (var i = 2; taken.Contains(name) || File.Exists(Path.Combine(Settings.Skins, name + ".png")); i++) name = $"{stem} {i}";
        try
        {
            Directory.CreateDirectory(Settings.Skins);
            Cutout.Save(dialog.FileName, Path.Combine(Settings.Skins, name + ".png"));
            Added?.Invoke(name);
        }
        catch (Exception error) when (error is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
        {
            MessageBox.Show("I couldn't use that picture.\n\n" + error.Message, "Desktop critter");
        }
    }
}
