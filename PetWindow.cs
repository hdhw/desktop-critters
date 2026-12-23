using System.Diagnostics;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace DesktopCritters;

public sealed class PetWindow : Window
{
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly DispatcherTimer timer = new(DispatcherPriority.Render);
    readonly PetView view = new();
    readonly Settings settings;
    readonly Dictionary<string, BitmapSource> pictures = [];
    readonly MenuWindow menu;
    readonly ChatWindow chat;
    readonly nint handle;
    readonly Pet pet;

    public PetWindow(Settings settings)
    {
        this.settings = settings;
        (Title, Content) = ("Desktop critter", view);
        (WindowStyle, AllowsTransparency, Background) = (WindowStyle.None, true, null);
        (ShowInTaskbar, ShowActivated, ResizeMode, SizeToContent) = (false, false, ResizeMode.NoResize, SizeToContent.WidthAndHeight);
        handle = new WindowInteropHelper(this).EnsureHandle();
        Native.MakePet(handle);

        pet = new Pet(Native.WorkArea, new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight));
        pet.Start(SystemParameters.WorkArea.Right - Pet.W, SystemParameters.WorkArea.Bottom - Pet.H);
        pet.WantsToPeek += PeekNow;
        FindPictures();
        Wear(settings.Critter ?? pictures.Keys.LastOrDefault());
        pet.Say($"hi {Environment.UserName.ToLowerInvariant()} :3");

        chat = new ChatWindow(pet, settings);
        menu = new MenuWindow(settings);
        menu.AskFo += OpenChat;
        menu.Picked += Choose;
        menu.Hushed += quiet => pet.Quiet = quiet;
        menu.Added += name => { FindPictures(); Choose(name); };

        MouseLeftButtonDown += (_, e) =>
        {
            pet.Press(Native.Cursor);
            CaptureMouse();
            if (e.ClickCount == 2) { pet.Release(); ReleaseMouseCapture(); OpenChat(); }
        };
        MouseMove += (_, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed) pet.Drag(Native.Cursor);
            else pet.Stroke(e.GetPosition(this));
        };
        MouseLeftButtonUp += (_, _) => ReleaseMouseCapture();
        LostMouseCapture += (_, _) => { pet.Release(); Tick(); };
        MouseLeave += (_, _) => pet.StopStroking();
        MouseRightButtonUp += (_, _) => OpenMenu();

        timer.Tick += (_, _) => Tick();
        timer.Start();
        Tick();
    }

    void Tick()
    {
        var pose = pet.Step(clock.Elapsed.TotalSeconds, Native.IdleSeconds, Native.Cursor);
        view.Show(pose, pictures.GetValueOrDefault(pet.Name));
        Native.MoveOnTop(handle, pet.X, pet.Y);
        timer.Interval = TimeSpan.FromMilliseconds(pet.Delay);
    }

    // Any PNG in the skins folder becomes a critter named after its file.
    void FindPictures()
    {
        pictures.Clear();
        if (!Directory.Exists(Settings.Skins)) return;
        foreach (var path in Directory.GetFiles(Settings.Skins, "*.png").Order())
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (Critter.All.Any(c => c.Name == name)) continue;
            try
            {
                using var file = File.OpenRead(path);
                pictures[name] = BitmapFrame.Create(file, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            }
            catch (Exception error) when (error is IOException or NotSupportedException or FileFormatException or UnauthorizedAccessException) { }
        }
    }

    void Wear(string? name) => pet.Name = name != null && (pictures.ContainsKey(name) || Critter.All.Any(c => c.Name == name)) ? name : Critter.All[0].Name;

    void Choose(string name)
    {
        Wear(name);
        settings.Critter = pet.Name;
        settings.Save();
        chat.Wear(pet.Name, Picture(pet.Name));
        pet.Say($"{pet.Name.ToLowerInvariant()} reporting in :3");
    }

    ImageSource Picture(string name) => pictures.TryGetValue(name, out var picture) ? picture : PetView.Icon(Critter.All.First(c => c.Name == name));

    public void OpenMenu()
    {
        menu.Fill(Critter.All.Select(c => c.Name).Concat(pictures.Keys).Select(name => (name, Picture(name))), pet.Name, pet.Quiet);
        var spot = Native.Cursor;
        var near = new Rect(pet.X, pet.Y, Pet.W, Pet.H).Contains(spot) ? spot : new Point(pet.X + Pet.W / 2, pet.Y + Pet.H / 2);
        Theme.Place(menu, near.X, near.Y);
        menu.Ask.Focus();
    }

    void OpenChat()
    {
        chat.Wear(pet.Name, Picture(pet.Name));
        Theme.Place(chat, pet.X + Pet.W, pet.Y + 14 * Pet.Px);
        chat.Entry.Focus();
    }

    async void PeekNow()
    {
        if (!settings.Peek || pet.Quiet || pet.Busy || !Fo.HasKey) return;
        try
        {
            pet.Say("*peeks*");
            var tease = await Peek.Tease(Native.ScreenJpeg());
            if (tease != "" && settings.Peek) pet.Say(tease);
        }
        catch (Exception) { }
    }
}
