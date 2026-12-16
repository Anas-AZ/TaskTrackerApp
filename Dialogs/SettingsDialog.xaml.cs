using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using TaskTrackerApp.Models;
using TaskTrackerApp.Services;

namespace TaskTrackerApp.Dialogs
{
    public partial class SettingsDialog : Window
    {
        private readonly TaskManagerService _service;
        private readonly AppSettings _settings;
        public bool HasChanges { get; private set; }

        public SettingsDialog(TaskManagerService service, AppSettings settings)
        {
            InitializeComponent();
            _service = service;
            _settings = settings;

            TaskFilesBox.Text = _settings.TaskFilesRootPath;
            ExcelPathBox.Text = _settings.StructuredExcelPath;
            DataDirText.Text = $"Database path: {_service.TasksJsonPath}";
        }

        private void BrowseTaskFiles_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new OpenFolderDialog
                {
                    Title = "Select Task Files Root Storage Directory",
                    InitialDirectory = Directory.Exists(TaskFilesBox.Text) ? TaskFilesBox.Text : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                if (dlg.ShowDialog() == true)
                {
                    TaskFilesBox.Text = dlg.FolderName;
                    // Auto-update Excel path if it was inside previous task files root
                    string currentExcel = ExcelPathBox.Text;
                    if (string.IsNullOrWhiteSpace(currentExcel) || !File.Exists(currentExcel))
                    {
                        ExcelPathBox.Text = Path.Combine(dlg.FolderName, "Tasks Worked (Structured).xlsx");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to browse folder: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BrowseExcel_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var dlg = new SaveFileDialog
                {
                    Title = "Select or Create Linked Structured Excel Workbook",
                    Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                    FileName = "Tasks Worked (Structured).xlsx",
                    InitialDirectory = Directory.Exists(TaskFilesBox.Text) ? TaskFilesBox.Text : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
                };

                if (dlg.ShowDialog() == true)
                {
                    ExcelPathBox.Text = dlg.FileName;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to browse file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OpenTaskFiles_Click(object sender, RoutedEventArgs e)
        {
            string path = TaskFilesBox.Text.Trim();
            if (Directory.Exists(path))
            {
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            }
            else
            {
                MessageBox.Show($"Directory does not exist yet:\n{path}", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OpenExcel_Click(object sender, RoutedEventArgs e)
        {
            string path = ExcelPathBox.Text.Trim();
            if (File.Exists(path))
            {
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            }
            else
            {
                MessageBox.Show($"Excel file has not been generated yet at:\n{path}\nClick 'Sync Excel' on the main window to generate it.", "Notice", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ResetTaskFiles_Click(object sender, RoutedEventArgs e)
        {
            TaskFilesBox.Text = AppSettings.GetDefaultTaskFilesRoot();
        }

        private void ResetExcel_Click(object sender, RoutedEventArgs e)
        {
            string root = TaskFilesBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(root)) root = AppSettings.GetDefaultTaskFilesRoot();
            ExcelPathBox.Text = Path.Combine(root, "Tasks Worked (Structured).xlsx");
        }

        private void OpenDataDir_Click(object sender, RoutedEventArgs e)
        {
            string dir = _service.DataDirectory;
            if (Directory.Exists(dir))
            {
                Process.Start(new ProcessStartInfo { FileName = dir, UseShellExecute = true });
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string newRoot = TaskFilesBox.Text.Trim();
            string newExcel = ExcelPathBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(newRoot))
            {
                MessageBox.Show("Please enter or select a Task Files storage directory.", "Validation", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (!Directory.Exists(newRoot))
                {
                    Directory.CreateDirectory(newRoot);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Cannot create or access selected folder:\n{ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            _settings.TaskFilesRootPath = newRoot;
            _settings.StructuredExcelPath = string.IsNullOrWhiteSpace(newExcel) ? Path.Combine(newRoot, "Tasks Worked (Structured).xlsx") : newExcel;

            _service.SaveSettings(_settings);
            HasChanges = true;
            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
