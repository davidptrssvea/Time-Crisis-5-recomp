using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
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
            if ((args.Length != 2 && args.Length != 3) || args[0] != "--install") return 2;
            try { Install(args[1], args.Length == 3 ? args[2] : null); return 0; }
            catch (Exception error) { Console.Error.WriteLine(error.Message); return 1; }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var form = new Form {
            Text = "Time Crisis 5 Launcher Setup", ClientSize = new Size(635, 162),
            StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, Font = SystemFonts.MessageBoxFont
        })
        {
            var game = AddFolder(form, "Existing Time Crisis 5 folder", "Select the folder containing TC5 and Data.", 8);
            var status = new Label { Left = 20, Top = 82, Width = 594, Height = 24,
                Text = "Setup downloads and prepares the input helper automatically." };
            var install = new Button { Text = "Install", Left = 438, Top = 112, Width = 84, Height = 30 };
            var cancel = new Button { Text = "Close", Left = 530, Top = 112, Width = 84, Height = 30 };
            form.Controls.AddRange(new Control[] { status, install, cancel });
            form.AcceptButton = install;
            form.CancelButton = cancel;
            cancel.Click += delegate { form.Close(); };
            form.FormClosing += delegate(object sender, FormClosingEventArgs e) {
                if (!install.Enabled && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            };
            install.Click += async delegate {
                string folder = game.Text;
                game.ReadOnly = true;
                install.Enabled = cancel.Enabled = false;
                status.Text = "Downloading and preparing input support. This can take a minute.";
                try
                {
                    await Task.Run(() => Install(folder, null));
                    install.Enabled = true;
                    MessageBox.Show(form, "Installation complete. Open Play Time Crisis 5.exe in your game folder.",
                        form.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    form.Close();
                }
                catch (Exception error)
                {
                    status.Text = "Installation stopped. You can try again.";
                    MessageBox.Show(form, error.Message, form.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (!form.IsDisposed)
                    {
                        game.ReadOnly = false;
                        install.Enabled = cancel.Enabled = true;
                    }
                }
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
                if (textbox.ReadOnly) return;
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

        if (!String.IsNullOrWhiteSpace(inputLocation))
        {
            InstallFiles(root, Path.GetFullPath(inputLocation.Trim()));
            return;
        }

        string stage = Path.Combine(Path.GetTempPath(), "TC5LauncherSetup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        try { InstallFiles(root, PrepareInputHelper(root, stage)); }
        finally
        {
            try { Directory.Delete(stage, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    private static string PrepareInputHelper(string root, string stage)
    {
        string scriptDirectory = Path.Combine(stage, "installer");
        string sourceDirectory = Path.Combine(stage, "Input");
        Directory.CreateDirectory(scriptDirectory);
        Directory.CreateDirectory(sourceDirectory);
        string script = Path.Combine(scriptDirectory, "Build-InputHelper.ps1");
        CopyResource("InputHelperBuildScript", script);
        CopyResource("InputHelperEdits", Path.Combine(scriptDirectory, "input-helper-edits.json"));
        CopyResource("InputHelperCursorResponse", Path.Combine(sourceDirectory, "TC5CursorResponse.cs"));

        string shellDirectory = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0");
        string output = Path.Combine(stage, "BuiltInput");
        var start = new ProcessStartInfo {
            FileName = Path.Combine(shellDirectory, "powershell.exe"),
            Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + script + "\" -Output \"" + output + "\"",
            WorkingDirectory = stage, CreateNoWindow = true, UseShellExecute = false,
            RedirectStandardOutput = true, RedirectStandardError = true
        };
        start.EnvironmentVariables["PSModulePath"] = Path.Combine(shellDirectory, "Modules");
        start.EnvironmentVariables["MSBUILDDISABLENODEREUSE"] = "1";
        using (var process = Process.Start(start))
        {
            var stdout = process.StandardOutput.ReadToEndAsync();
            var stderr = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            if (process.ExitCode == 0) return output;
            string error = "Setup could not prepare the input helper. Check your internet connection and try again.";
            try
            {
                string logs = Path.Combine(root, "Logs");
                Directory.CreateDirectory(logs);
                string log = Path.Combine(logs, "latest-setup.log");
                File.WriteAllText(log, stdout.Result + Environment.NewLine + stderr.Result);
                error += Environment.NewLine + Environment.NewLine + log;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            throw new InvalidOperationException(error);
        }
    }

    private static void CopyResource(string name, string path)
    {
        using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var destination = File.Create(path))
            source.CopyTo(destination);
    }

    private static void InstallFiles(string root, string input)
    {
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
                var previous = new FileInfo(target);
                bool wasReadOnly = previous.IsReadOnly;
                if (wasReadOnly) previous.IsReadOnly = false;
                try { File.Replace(temp, target, backup, true); }
                catch
                {
                    if (wasReadOnly && File.Exists(target)) previous.IsReadOnly = true;
                    throw;
                }
                installed.Add(new KeyValuePair<string, string>(target, backup));
                if (wasReadOnly) new FileInfo(backup).IsReadOnly = true;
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
