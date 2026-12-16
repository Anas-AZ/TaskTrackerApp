using System;
using System.IO;

namespace TaskTrackerApp.Models
{
    public class AppSettings
    {
        private string _taskFilesRootPath = string.Empty;
        private string _structuredExcelPath = string.Empty;

        public string TaskFilesRootPath
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_taskFilesRootPath))
                {
                    return GetDefaultTaskFilesRoot();
                }
                return _taskFilesRootPath;
            }
            set => _taskFilesRootPath = value;
        }

        public string StructuredExcelPath
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_structuredExcelPath))
                {
                    return Path.Combine(TaskFilesRootPath, "Tasks Worked (Structured).xlsx");
                }
                return _structuredExcelPath;
            }
            set => _structuredExcelPath = value;
        }

        public bool IsDarkTheme { get; set; } = true;
        public string LastExcelSyncTime { get; set; } = string.Empty;

        public static string GetDefaultTaskFilesRoot()
        {
            // 1. If adjacent "Task Files" folder exists next to the application, use it
            try
            {
                string appAdjacent = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Task Files");
                if (Directory.Exists(appAdjacent))
                {
                    return appAdjacent;
                }
            }
            catch { }

            // 2. If user's Desktop has "Task Files", use it
            try
            {
                string desktopPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "Task Files");
                if (Directory.Exists(desktopPath))
                {
                    return desktopPath;
                }
            }
            catch { }

            // 3. Default to user's Documents\Task Files
            try
            {
                string docPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Task Files");
                return docPath;
            }
            catch { }

            return @"C:\Task Files";
        }
    }
}
