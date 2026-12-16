using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TaskTrackerInstaller
{
    public class SetupForm : Form
    {
        private Panel headerPanel;
        private Label titleLabel;
        private Label subtitleLabel;
        private Panel contentPanel;
        private Panel footerPanel;
        private Button btnCancel;
        private Button btnAction;

        // Step 1: Config
        private Panel configPanel;
        private TextBox txtInstallDir;
        private Button btnBrowseInstall;
        private TextBox txtTaskFilesDir;
        private Button btnBrowseTaskFiles;
        private CheckBox chkDesktopShortcut;
        private CheckBox chkStartMenuShortcut;
        private CheckBox chkRegisterUninstall;

        // Step 2: Progress
        private Panel progressPanel;
        private ProgressBar progressBar;
        private Label lblStatus;

        // Step 3: Finish
        private Panel finishPanel;
        private Label lblFinishTitle;
        private Label lblFinishDesc;
        private CheckBox chkLaunchNow;

        private string defaultInstallDir;
        private string defaultTaskFilesDir;
        private bool isInstalled = false;

        public SetupForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Tasks Tracker - Setup Wizard";
            this.Size = new Size(620, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = true;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            this.BackColor = Color.FromArgb(248, 250, 252);

            defaultInstallDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "TaskTracker");
            defaultTaskFilesDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Task Files");

            // Header
            headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 75,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(24, 14, 24, 10)
            };

            titleLabel = new Label
            {
                Text = "📋 Tasks Tracker Setup",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 12)
            };

            subtitleLabel = new Label
            {
                Text = "Worked Tasks & Monthly File Storage Manager • Version 1.0.0",
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                ForeColor = Color.FromArgb(148, 163, 184),
                AutoSize = true,
                Location = new Point(23, 42)
            };

            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(subtitleLabel);

            // Footer
            footerPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 60,
                BackColor = Color.FromArgb(241, 245, 249),
                Padding = new Padding(20, 12, 20, 12)
            };

            btnCancel = new Button
            {
                Text = "Cancel",
                Size = new Size(95, 34),
                Location = new Point(390, 13),
                BackColor = Color.White,
                FlatStyle = FlatStyle.System
            };
            btnCancel.Click += (s, e) => { this.Close(); };

            btnAction = new Button
            {
                Text = "Install",
                Size = new Size(100, 34),
                Location = new Point(495, 13),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.System,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            btnAction.Click += BtnAction_Click;

            footerPanel.Controls.Add(btnCancel);
            footerPanel.Controls.Add(btnAction);

            // Content Panel Container
            contentPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(24, 16, 24, 16)
            };

            BuildStep1Config();
            BuildStep2Progress();
            BuildStep3Finish();

            this.Controls.Add(contentPanel);
            this.Controls.Add(footerPanel);
            this.Controls.Add(headerPanel);

            ShowStep1();
        }

        private void BuildStep1Config()
        {
            configPanel = new Panel { Dock = DockStyle.Fill };

            Label lblIntro = new Label
            {
                Text = "Select installation destination and storage configuration for Tasks Tracker:",
                Location = new Point(0, 0),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Regular),
                ForeColor = Color.FromArgb(30, 41, 59)
            };
            configPanel.Controls.Add(lblIntro);

            // Group 1: Installation Directory
            Label lblInstall = new Label
            {
                Text = "Installation Directory:",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(0, 34),
                AutoSize = true
            };
            configPanel.Controls.Add(lblInstall);

            txtInstallDir = new TextBox
            {
                Text = defaultInstallDir,
                Location = new Point(0, 56),
                Size = new Size(460, 26),
                Font = new Font("Segoe UI", 9.5F)
            };
            configPanel.Controls.Add(txtInstallDir);

            btnBrowseInstall = new Button
            {
                Text = "Browse...",
                Location = new Point(470, 54),
                Size = new Size(85, 29),
                FlatStyle = FlatStyle.System
            };
            btnBrowseInstall.Click += (s, e) =>
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Select Installation Directory";
                    fbd.SelectedPath = txtInstallDir.Text;
                    if (fbd.ShowDialog() == DialogResult.OK)
                    {
                        txtInstallDir.Text = fbd.SelectedPath;
                    }
                }
            };
            configPanel.Controls.Add(btnBrowseInstall);

            // Group 2: Task Files Root Directory
            Label lblTaskFiles = new Label
            {
                Text = "Task Files Root Storage Directory (Where monthly folders are created):",
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                Location = new Point(0, 100),
                AutoSize = true
            };
            configPanel.Controls.Add(lblTaskFiles);

            txtTaskFilesDir = new TextBox
            {
                Text = defaultTaskFilesDir,
                Location = new Point(0, 122),
                Size = new Size(460, 26),
                Font = new Font("Segoe UI", 9.5F)
            };
            configPanel.Controls.Add(txtTaskFilesDir);

            btnBrowseTaskFiles = new Button
            {
                Text = "Browse...",
                Location = new Point(470, 120),
                Size = new Size(85, 29),
                FlatStyle = FlatStyle.System
            };
            btnBrowseTaskFiles.Click += (s, e) =>
            {
                using (FolderBrowserDialog fbd = new FolderBrowserDialog())
                {
                    fbd.Description = "Select Task Files Root Storage Directory";
                    fbd.SelectedPath = txtTaskFilesDir.Text;
                    if (fbd.ShowDialog() == DialogResult.OK)
                    {
                        txtTaskFilesDir.Text = fbd.SelectedPath;
                    }
                }
            };
            configPanel.Controls.Add(btnBrowseTaskFiles);

            // Group 3: Shortcuts & Settings Checkboxes
            GroupBox grpOptions = new GroupBox
            {
                Text = "Installation Options",
                Location = new Point(0, 168),
                Size = new Size(555, 115),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };

            chkDesktopShortcut = new CheckBox
            {
                Text = "Create Desktop Shortcut",
                Checked = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Location = new Point(16, 26),
                AutoSize = true
            };
            grpOptions.Controls.Add(chkDesktopShortcut);

            chkStartMenuShortcut = new CheckBox
            {
                Text = "Create Start Menu Shortcut",
                Checked = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Location = new Point(16, 54),
                AutoSize = true
            };
            grpOptions.Controls.Add(chkStartMenuShortcut);

            chkRegisterUninstall = new CheckBox
            {
                Text = "Register in Windows Installed Apps (Settings / Control Panel)",
                Checked = true,
                Font = new Font("Segoe UI", 9F, FontStyle.Regular),
                Location = new Point(16, 82),
                AutoSize = true
            };
            grpOptions.Controls.Add(chkRegisterUninstall);

            configPanel.Controls.Add(grpOptions);
            contentPanel.Controls.Add(configPanel);
        }

        private void BuildStep2Progress()
        {
            progressPanel = new Panel { Dock = DockStyle.Fill, Visible = false };

            Label lblInstalling = new Label
            {
                Text = "Installing Tasks Tracker...",
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Location = new Point(0, 30),
                AutoSize = true
            };
            progressPanel.Controls.Add(lblInstalling);

            lblStatus = new Label
            {
                Text = "Extracting application payload...",
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(0, 65),
                AutoSize = true
            };
            progressPanel.Controls.Add(lblStatus);

            progressBar = new ProgressBar
            {
                Location = new Point(0, 95),
                Size = new Size(555, 26),
                Style = ProgressBarStyle.Marquee
            };
            progressPanel.Controls.Add(progressBar);

            contentPanel.Controls.Add(progressPanel);
        }

        private void BuildStep3Finish()
        {
            finishPanel = new Panel { Dock = DockStyle.Fill, Visible = false };

            Label lblCheck = new Label
            {
                Text = "✓",
                Font = new Font("Segoe UI", 36F, FontStyle.Bold),
                ForeColor = Color.FromArgb(16, 185, 129),
                Location = new Point(0, 20),
                Size = new Size(60, 60)
            };
            finishPanel.Controls.Add(lblCheck);

            lblFinishTitle = new Label
            {
                Text = "Tasks Tracker Successfully Installed!",
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(65, 30),
                AutoSize = true
            };
            finishPanel.Controls.Add(lblFinishTitle);

            lblFinishDesc = new Label
            {
                Text = "Tasks Tracker has been installed on your computer.\nYou can launch it anytime from your Desktop or Start Menu.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(71, 85, 105),
                Location = new Point(68, 65),
                AutoSize = true
            };
            finishPanel.Controls.Add(lblFinishDesc);

            chkLaunchNow = new CheckBox
            {
                Text = "Launch Tasks Tracker now",
                Checked = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Location = new Point(68, 140),
                AutoSize = true
            };
            finishPanel.Controls.Add(chkLaunchNow);

            contentPanel.Controls.Add(finishPanel);
        }

        private void ShowStep1()
        {
            configPanel.Visible = true;
            progressPanel.Visible = false;
            finishPanel.Visible = false;
            btnCancel.Visible = true;
            btnAction.Text = "Install";
        }

        private void ShowStep2()
        {
            configPanel.Visible = false;
            progressPanel.Visible = true;
            finishPanel.Visible = false;
            btnCancel.Enabled = false;
            btnAction.Enabled = false;
        }

        private void ShowStep3()
        {
            configPanel.Visible = false;
            progressPanel.Visible = false;
            finishPanel.Visible = true;
            btnCancel.Visible = false;
            btnAction.Enabled = true;
            btnAction.Text = "Finish";
            isInstalled = true;
        }

        private void BtnAction_Click(object sender, EventArgs e)
        {
            if (isInstalled)
            {
                if (chkLaunchNow.Checked)
                {
                    string exePath = Path.Combine(txtInstallDir.Text.Trim(), "TaskTrackerApp.exe");
                    if (File.Exists(exePath))
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = exePath,
                            WorkingDirectory = Path.GetDirectoryName(exePath)
                        });
                    }
                }
                this.Close();
                return;
            }

            // Start Installation
            string installDir = txtInstallDir.Text.Trim();
            string taskFilesDir = txtTaskFilesDir.Text.Trim();

            if (string.IsNullOrWhiteSpace(installDir))
            {
                MessageBox.Show("Please select a valid installation directory.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ShowStep2();

            Thread installThread = new Thread(() =>
            {
                try
                {
                    DoInstall(installDir, taskFilesDir);
                    this.Invoke(new Action(() => { ShowStep3(); }));
                }
                catch (Exception ex)
                {
                    this.Invoke(new Action(() =>
                    {
                        MessageBox.Show(string.Format("Installation failed:\n{0}", ex.Message), "Installation Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        ShowStep1();
                        btnCancel.Enabled = true;
                        btnAction.Enabled = true;
                    }));
                }
            });
            installThread.IsBackground = true;
            installThread.Start();
        }

        private void DoInstall(string installDir, string taskFilesDir)
        {
            UpdateStatus("Preparing destination directories...");
            Directory.CreateDirectory(installDir);

            if (!string.IsNullOrWhiteSpace(taskFilesDir))
            {
                Directory.CreateDirectory(taskFilesDir);
            }

            // Extract embedded ZIP payload
            UpdateStatus("Extracting application binaries and dependencies...");
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream zipStream = asm.GetManifestResourceStream("TaskTrackerPayload.zip"))
            {
                if (zipStream == null)
                {
                    throw new InvalidOperationException("Embedded application payload was not found.");
                }

                using (ZipArchive archive = new ZipArchive(zipStream))
                {
                    int total = archive.Entries.Count;
                    int count = 0;

                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        count++;
                        string destPath = Path.Combine(installDir, entry.FullName);

                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(destPath);
                        }
                        else
                        {
                            Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                            entry.ExtractToFile(destPath, true);
                        }

                        if (count % 15 == 0)
                        {
                            UpdateStatus(string.Format("Extracting: {0} ({1}/{2})...", entry.Name, count, total));
                        }
                    }
                }
            }

            // Configure initial settings.json
            UpdateStatus("Writing application settings...");
            string dataDir = Path.Combine(installDir, "Data");
            Directory.CreateDirectory(dataDir);
            string settingsFile = Path.Combine(dataDir, "settings.json");

            string excelPath = Path.Combine(taskFilesDir, "Tasks Worked (Structured).xlsx");
            string settingsJson = string.Format(
                "{{\r\n  \"TaskFilesRootPath\": \"{0}\",\r\n  \"StructuredExcelPath\": \"{1}\",\r\n  \"IsDarkTheme\": true\r\n}}",
                taskFilesDir.Replace("\\", "\\\\"),
                excelPath.Replace("\\", "\\\\")
            );
            File.WriteAllText(settingsFile, settingsJson);

            string exePath = Path.Combine(installDir, "TaskTrackerApp.exe");
            string icoPath = Path.Combine(installDir, "app.ico");

            // Shortcuts
            if (chkDesktopShortcut.Checked)
            {
                UpdateStatus("Creating Desktop shortcut...");
                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Tasks Tracker.lnk");
                CreateShortcut(desktopLnk, exePath, installDir, icoPath, "Tasks Tracker - Worked Tasks & File Manager");
            }

            if (chkStartMenuShortcut.Checked)
            {
                UpdateStatus("Creating Start Menu shortcut...");
                string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "Tasks Tracker.lnk");
                CreateShortcut(startMenuLnk, exePath, installDir, icoPath, "Tasks Tracker - Worked Tasks & File Manager");
            }

            // Register in Add/Remove Programs
            if (chkRegisterUninstall.Checked)
            {
                UpdateStatus("Registering in Windows Installed Apps...");
                RegisterUninstall(installDir, exePath, icoPath);
            }

            UpdateStatus("Installation complete!");
        }

        private void UpdateStatus(string text)
        {
            if (lblStatus.InvokeRequired)
            {
                lblStatus.Invoke(new Action(() => { lblStatus.Text = text; }));
            }
            else
            {
                lblStatus.Text = text;
            }
        }

        private void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string iconPath, string description)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType != null)
                {
                    object shell = Activator.CreateInstance(shellType);
                    object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
                    Type scType = shortcut.GetType();

                    scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
                    scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
                    scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });

                    if (File.Exists(iconPath))
                    {
                        scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { iconPath + ",0" });
                    }

                    scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
                }
            }
            catch { }
        }

        private void RegisterUninstall(string installDir, string exePath, string icoPath)
        {
            try
            {
                string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\TaskTracker";
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(keyPath))
                {
                    if (key != null)
                    {
                        key.SetValue("DisplayName", "Tasks Tracker");
                        key.SetValue("DisplayVersion", "1.0.0");
                        key.SetValue("Publisher", "Task Tracker App");
                        key.SetValue("DisplayIcon", icoPath);
                        key.SetValue("InstallLocation", installDir);

                        // Batch command for clean uninstallation
                        string uninstallCmd = string.Format("cmd.exe /c \"del /f /q \\\"{0}\\\" & del /f /q \\\"{1}\\\" & reg delete HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\TaskTracker /f & rmdir /s /q \\\"{2}\\\"\"",
                            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Tasks Tracker.lnk"),
                            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "Tasks Tracker.lnk"),
                            installDir
                        );

                        key.SetValue("UninstallString", uninstallCmd);
                        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }
    }
}
