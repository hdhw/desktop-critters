using System.Windows.Input;
using System.Windows.Interop;

namespace DesktopCritters;

// One critter's window: it shows the pose and passes the mouse along. Den.cs runs the rest.
public sealed class PetWindow : Window
{
    readonly PetView view = new();
    readonly nint handle;
    (double X, double Y) spot;
    public Pet Pet { get; }

    public PetWindow(Pet pet, Den den)
    {
        Pet = pet;
        (Title, Content) = ("Desktop critter", view);
        (WindowStyle, AllowsTransparency, Background, Topmost) = (WindowStyle.None, true, null, true);
        (ShowInTaskbar, ShowActivated, ResizeMode, SizeToContent) = (false, false, ResizeMode.NoResize, SizeToContent.WidthAndHeight);
        (Left, Top) = (pet.X, pet.Y);
        handle = new WindowInteropHelper(this).EnsureHandle();
        Native.MakePet(handle);

        MouseLeftButtonDown += (_, e) =>
        {
            pet.Press(Native.Cursor);
            CaptureMouse();
            if (e.ClickCount == 2) { ReleaseMouseCapture(); den.OpenChat(pet); }
        };
        MouseMove += (_, e) =>
        {
            if (e.LeftButton == MouseButtonState.Pressed) pet.Drag(Native.Cursor);
            else pet.Stroke(e.GetPosition(this));
        };
        MouseLeftButtonUp += (_, _) => ReleaseMouseCapture();
        LostMouseCapture += (_, _) => { pet.Release(); den.Tick(); };
        MouseLeave += (_, _) => pet.StopStroking();
        MouseRightButtonUp += (_, _) => den.OpenMenu(pet);
    }

    public void Raise() => Native.Raise(handle);

    public void Show(Pose pose, BitmapSource? picture)
    {
        view.Show(pose, picture);
        if (spot == (Pet.X, Pet.Y)) return;
        spot = (Pet.X, Pet.Y);
        Native.Move(handle, Pet.X, Pet.Y);
    }
}
