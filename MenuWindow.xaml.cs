using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace DesktopCritters;

public partial class MenuWindow : Window
{
    readonly Settings settings;
    readonly HashSet<string> taken = new(StringComparer.OrdinalIgnoreCase);
    bool filling;

    public event Action? AskFo, Fed, Surprised, Partied;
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
        Shelf.MaxHeight = Math.Clamp(SystemParameters.WorkArea.Height - 520, 160, 510);
        filling = true;
        (Quiet.IsChecked, Sounds.IsChecked, Nice.IsChecked, Peeking.IsChecked, Boot.IsChecked) = (quiet, settings.Sounds, settings.PlayNice, settings.Peek, Startup.Enabled);
        Label();
        filling = false;
        Critters.Children.Clear();
        taken.Clear();
        foreach (var (name, icon) in critters)
        {
            taken.Add(name);
            var stack = new StackPanel();
            stack.Children.Add(new Image { Source = icon, Width = 60, Height = 45 });
            stack.Children.Add(new TextBlock { Text = name, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0), FontSize = 12 });
            var button = new CheckBox { Style = (Style)FindResource("Item"), Content = stack, IsChecked = chosen.Contains(name), Padding = new Thickness(6), HorizontalContentAlignment = HorizontalAlignment.Center };
            AutomationProperties.SetName(button, name);
            Toggle(button, on =>
            {
                var result = Picked!(name, on);
                filling = true;
                button.IsChecked = result;
                filling = false;
            });
            Critters.Children.Add(button);
        }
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
