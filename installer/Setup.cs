using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;

internal static class Setup
{
    private const string SupportedGame = "B2AC73E07C4A731EB50F4B09AA65269FF2642A3167FEC0455FCFD7EC46BBF173";
    private const string GamePath = @"TC5\Binaries\Win64\TimeCrisisGame-Win64-Shipping.exe";
    private static readonly string[] InputFiles = {
        "DemulShooterX64.exe", "DemulShooter_GUI.exe", "DemulShooterX64.exe.config", "DsCore.dll"
    };

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 0)
        {
            if (args.Length != 3 || args[0] != "--install") return 2;
            try { Install(args[1], args[2]); return 0; }
            catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var form = new Form {
            Text = "Time Crisis 5 Launcher Setup", ClientSize = new Size(635, 237),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, Font = SystemFonts.MessageBoxFont
        })
        {
            var game = AddFolder(form, "Existing Time Crisis 5 folder", "Select the folder containing TC5 and Data.", 8);
            var input = AddFolder(form, "Compatible portable input helper", "Leave this blank to use the game's existing Input folder.", 86);
            var install = new Button { Text = "Install", Left = 438, Top = 191, Width = 84, Height = 30 };
            var cancel = new Button { Text = "Close", Left = 530, Top = 191, Width = 84, Height = 30 };
            form.Controls.AddRange(new Control[] { install, cancel });
            form.AcceptButton = install;
            form.CancelButton = cancel;
            cancel.Click += delegate { form.Close(); };
            install.Click += delegate {
                try
                {
                    Install(game.Text, input.Text);
                    MessageBox.Show(form, "Installation complete. Open Play Time Crisis 5.exe in your game folder.",
                        form.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    form.Close();
                }
                catch (Exception error) { MessageBox.Show(form, error.Message, form.Text, MessageBoxButtons.OK, MessageBoxIcon.Error); }
            };
            Application.Run(form);
        }
        return 0;
    }

    private static TextBox AddFolder(Form form, string name, string detail, int top)
    {
        var label = new Label { Text = name, Left = 20, Top = top + 8, Width = 585 };
        var description = new Label { Text = detail, Left = 20, Top = top + 49, Width = 585 };
        var textbox = new TextBox { Left = 20, Top = top + 27, Width = 500, AccessibleName = name };
        var browse = new Button { Text = "Browse…", Left = 530, Top = top + 25, Width = 84 };
        browse.Click += delegate {
            using (var dialog = new FolderBrowserDialog { Description = name, ShowNewFolderButton = false })
                if (dialog.ShowDialog(form) == DialogResult.OK) textbox.Text = dialog.SelectedPath;
        };
        form.Controls.AddRange(new Control[] { label, description, textbox, browse });
        return textbox;
    }

    private static string Hash(string file)
    {
        using (var sha = SHA256.Create())
        using (var source = File.OpenRead(file))
            return BitConverter.ToString(sha.ComputeHash(source)).Replace("-", "");
    }

    private static void Install(string location, string inputLocation)
    {
        if (String.IsNullOrWhiteSpace(location)) throw new InvalidOperationException("Choose your existing game folder.");
        string root = Path.GetFullPath(location.Trim());
        string exe = Path.Combine(root, GamePath);
        if (!File.Exists(exe) || !String.Equals(Hash(exe), SupportedGame, StringComparison.Ordinal))
            throw new InvalidOperationException("This folder does not contain the supported original Windows executable.");
        foreach (string required in new[] {
            @"TC5\Engine\Config\BaseInput.ini", @"TC5\TimeCrisisGame\Config\DefaultEngine.ini",
            @"TC5\TimeCrisisGame\CookedPC\TimeCrisisGame.u"
        })
            if (!File.Exists(Path.Combine(root, required)))
                throw new InvalidOperationException("Missing from your game folder: " + required);

        var running = Process.GetProcessesByName("TimeCrisisGame-Win64-Shipping");
        try { if (running.Length != 0) throw new InvalidOperationException("Close Time Crisis 5 before installing."); }
        finally { foreach (var process in running) process.Dispose(); }

        string input = String.IsNullOrWhiteSpace(inputLocation) ? Path.Combine(root, "Input") : Path.GetFullPath(inputLocation.Trim());
        foreach (string name in InputFiles)
            if (!File.Exists(Path.Combine(input, name)))
                throw new InvalidOperationException("Choose the compatible Time Crisis 5 portable input helper folder. Missing: " + name);

        string backupRoot = Path.Combine(root, "Backups", "LauncherSetup-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff"));
        var installed = new List<KeyValuePair<string, string>>();
        try
        {
            using (var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("LauncherPayload"))
            using (var archive = new ZipArchive(payload, ZipArchiveMode.Read))
            {
                foreach (var entry in archive.Entries)
                {
                    if (entry.Name.Length == 0) continue;
                    string relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                    string target = SafeTarget(root, relative);
                    if (relative == "openssl.cnf" && File.Exists(target)) continue;
                    using (var source = entry.Open()) WriteFile(source, target, Path.Combine(backupRoot, relative), installed);
                }
            }

            foreach (string name in InputFiles.Concat(new[] { "config.ini" }))
            {
                string source = Path.Combine(input, name);
                string relative = Path.Combine("Input", name);
                string target = SafeTarget(root, relative);
                if (String.Equals(source, target, StringComparison.OrdinalIgnoreCase) || !File.Exists(source)) continue;
                if (name == "config.ini" && File.Exists(target)) continue;
                using (var stream = File.OpenRead(source)) WriteFile(stream, target, Path.Combine(backupRoot, relative), installed);
            }
            string inputConfig = Path.Combine(root, "Input", "config.ini");
            if (!File.Exists(inputConfig))
            {
                byte[] defaults = System.Text.Encoding.ASCII.GetBytes("P1Mode = RAWINPUT\r\nOutputEnabled = False\r\nHookTimeout = 80\r\n");
                using (var stream = new MemoryStream(defaults)) WriteFile(stream, inputConfig, null, installed);
            }
        }
        catch
        {
            foreach (var change in installed.AsEnumerable().Reverse())
            {
                if (change.Value == null) File.Delete(change.Key);
                else File.Copy(change.Value, change.Key, true);
            }
            throw;
        }
    }

    private static string SafeTarget(string root, string relative)
    {
        if (Path.IsPathRooted(relative) || relative.Split(Path.DirectorySeparatorChar).Any(part =>
            String.IsNullOrEmpty(part) || part == "." || part == ".." || part.Contains(":")))
            throw new InvalidDataException("Invalid installer path.");
        return Path.Combine(root, relative);
    }

    private static void WriteFile(Stream source, string target, string backup, List<KeyValuePair<string, string>> installed)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target));
        string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write)) source.CopyTo(stream);
            if (File.Exists(target))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(backup));
                File.Replace(temp, target, backup, true);
                installed.Add(new KeyValuePair<string, string>(target, backup));
            }
            else
            {
                File.Move(temp, target);
                installed.Add(new KeyValuePair<string, string>(target, null));
            }
        }
        finally { File.Delete(temp); }
    }
}
