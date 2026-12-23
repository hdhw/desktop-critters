namespace DesktopCritters;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("/DesktopCritters;component/Theme.xaml", UriKind.Relative) });
        if (args is ["--check"]) return SelfCheck.Run();
        if (args is ["--previews", var folder]) { Previews.Save(folder); return 0; }

        if (args is ["--tease", var picture])
        {
            Console.Out.WriteLine(Task.Run(() => Peek.Tease(File.ReadAllBytes(picture))).GetAwaiter().GetResult());
            return 0;
        }

        if (args is ["--banter", var view])
        {
            foreach (var topic in Task.Run(() => Peek.Banter(File.ReadAllBytes(view), "Bit and Bun: friends\nBit and Rusty: enemies\nBun and Rusty: besties\nLast fights: Rusty beat Bit", ["Bit", "Bun", "Rusty"])).GetAwaiter().GetResult())
                Console.Out.WriteLine($"{topic.A} + {topic.B} ({topic.Chat.Feeling}): {string.Join(" / ", topic.Chat.Lines)}");
            return 0;
        }

        if (args is ["--episodes", .. var words])
        {
            var shows = Show.All.OrderBy(_ => Random.Shared.Next()).Take(4);
            foreach (var episode in Task.Run(() => Writers.Write(shows, string.Join(' ', words), Console.Out.WriteLine)).GetAwaiter().GetResult())
                Console.Out.WriteLine($"\n=== {episode.Show.Name}\n{episode.Script}");
            return 0;
        }

        // Opening the exe again brings up the running critter's menu instead of a second critter.
        using var again = new EventWaitHandle(false, EventResetMode.AutoReset, "DesktopCritters.OpenMenu", out var first);
        if (!first)
        {
            Native.AllowSetForegroundWindow(-1);
            again.Set();
            return 0;
        }
        var settings = Settings.Load();
        Theme.Apply(settings.Dark);
        Startup.Prepare(settings);
        var den = new Den(settings);
        new Thread(() => { while (again.WaitOne()) app.Dispatcher.BeginInvoke(() => den.OpenMenu()); }) { IsBackground = true }.Start();
        app.Exit += (_, _) => SecretLink.CloseAll();
        return app.Run();
    }
}
