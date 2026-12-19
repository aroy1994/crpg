// HH-15 fix (QA 0.1.10.1): the start-up freeze.
//
// When Windows starts a program from a shortcut (.lnk), it tells the program so (STARTF_TITLEISLINKNAME, with the
// shortcut's path). Unity's input start-up then loads the Game Bar library, whose start-up code asks Windows which
// app the shortcut belongs to. On this laptop's Windows build that query waits on a shell worker thread while the
// library is still loading, and the worker waits for the loader: a deadlock, before any game code runs. Every start
// from a shortcut froze (20 of 20); starts from a script or another program never did.
//
// This launcher sits beside Crpg.exe. Shortcuts point at it; it starts Crpg.exe itself, with the same arguments and
// a fresh start-up record (no shortcut flag), and exits. Build: Tools/Launcher/build-launcher.cmd.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;

internal static class CrpgLauncher
{
    [STAThread]
    private static int Main(string[] args)
    {
        var folder = AppDomain.CurrentDomain.BaseDirectory;
        var game = Path.Combine(folder, "Crpg.exe");
        if (!File.Exists(game))
        {
            MessageBox.Show("Crpg.exe wasn't found beside this launcher:\n" + folder, "Chronicles of Tellune");
            return 1;
        }

        var start = new ProcessStartInfo(game, string.Join(" ", args.Select(Quote)))
        {
            // CreateProcess with a fresh STARTUPINFO, so the game never sees the shortcut flag.
            UseShellExecute = false,
            WorkingDirectory = folder,
        };
        try
        {
            Process.Start(start);
            return 0;
        }
        catch (Exception e)
        {
            MessageBox.Show("The game couldn't be started:\n" + e.Message, "Chronicles of Tellune");
            return 1;
        }
    }

    // Windows command-line quoting for one argument (the rules CommandLineToArgvW reads back).
    private static string Quote(string arg)
    {
        if (arg.Length > 0 && arg.IndexOfAny(new[] { ' ', '\t', '"' }) < 0)
        {
            return arg;
        }

        var sb = new System.Text.StringBuilder("\"");
        var slashes = 0;
        foreach (var c in arg)
        {
            if (c == '\\')
            {
                slashes++;
                continue;
            }

            sb.Append('\\', c == '"' ? slashes * 2 + 1 : slashes);
            slashes = 0;
            sb.Append(c);
        }

        sb.Append('\\', slashes * 2).Append('"');
        return sb.ToString();
    }
}
