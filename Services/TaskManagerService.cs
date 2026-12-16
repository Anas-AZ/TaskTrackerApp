using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using ClosedXML.Excel;
using TaskTrackerApp.Models;

namespace TaskTrackerApp.Services
{
    public class TaskManagerService
    {
        private readonly string _dataDir;
        private readonly string _tasksJsonPath;
        private readonly string _settingsJsonPath;
        private readonly JsonSerializerOptions _jsonOptions = new() { WriteIndented = true };

        public TaskManagerService()
        {
            _dataDir = GetDataDirectory();
            Directory.CreateDirectory(_dataDir);

            _tasksJsonPath = Path.Combine(_dataDir, "tasks_data.json");
            _settingsJsonPath = Path.Combine(_dataDir, "settings.json");

            // If tasks_data.json doesn't exist in target data directory, seed from bundled application copy
            if (!File.Exists(_tasksJsonPath))
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                var candidatePaths = new[]
                {
                    Path.Combine(baseDir, "Data", "tasks_data.json"),
                    Path.Combine(baseDir, "tasks_data.json"),
                    Path.Combine(baseDir, "..", "..", "..", "Data", "tasks_data.json")
                };

                foreach (var path in candidatePaths)
                {
                    if (File.Exists(path))
                    {
                        try
                        {
                            File.Copy(path, _tasksJsonPath, true);
                            break;
                        }
                        catch { }
                    }
                }
            }
        }

        public static string GetDataDirectory()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string localData = Path.Combine(baseDir, "Data");
            try
            {
                Directory.CreateDirectory(localData);
                string testFile = Path.Combine(localData, ".write_test");
                File.WriteAllText(testFile, "test");
                File.Delete(testFile);
                return localData;
            }
            catch
            {
                string appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TaskTracker", "Data");
                Directory.CreateDirectory(appData);
                return appData;
            }
        }

        public string DataDirectory => _dataDir;
        public string TasksJsonPath => _tasksJsonPath;
        public string SettingsJsonPath => _settingsJsonPath;

        public AppSettings LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsJsonPath))
                {
                    string json = File.ReadAllText(_settingsJsonPath);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json, _jsonOptions);
                    if (settings != null) return settings;
                }
            }
            catch { }
            return new AppSettings();
        }

        public void SaveSettings(AppSettings settings)
        {
            try
            {
                string json = JsonSerializer.Serialize(settings, _jsonOptions);
                File.WriteAllText(_settingsJsonPath, json);
            }
            catch { }
        }

        public List<TaskItem> LoadTasks(string rootTaskFilesPath)
        {
            List<TaskItem> tasks = new();
            try
            {
                if (File.Exists(_tasksJsonPath))
                {
                    string json = File.ReadAllText(_tasksJsonPath);
                    var list = JsonSerializer.Deserialize<List<TaskItem>>(json, _jsonOptions);
                    if (list != null)
                    {
                        tasks = list;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to load tasks: {ex.Message}");
            }

            // Refresh folder existence and file counts
            RefreshAllTasksFolders(tasks, rootTaskFilesPath);
            return tasks;
        }

        public void SaveTasks(IEnumerable<TaskItem> tasks)
        {
            try
            {
                string json = JsonSerializer.Serialize(tasks, _jsonOptions);
                File.WriteAllText(_tasksJsonPath, json);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to save tasks: {ex.Message}");
            }
        }

        public void RefreshAllTasksFolders(IEnumerable<TaskItem> tasks, string rootPath)
        {
            foreach (var task in tasks)
            {
                ResolveAndScanTaskFolder(task, rootPath);
            }
        }

        public void ResolveAndScanTaskFolder(TaskItem task, string rootPath)
        {
            // If task has FolderPath and it exists, scan it
            if (!string.IsNullOrWhiteSpace(task.FolderPath) && Directory.Exists(task.FolderPath))
            {
                task.FolderExists = true;
                ScanFolderFiles(task);
                return;
            }

            // Otherwise search for candidate folder under Task Files\<Year>\<Month>*\<TaskId>*
            string yearDir = Path.Combine(rootPath, task.Year);
            bool found = false;

            if (Directory.Exists(yearDir))
            {
                var monthDirs = Directory.GetDirectories(yearDir);
                foreach (var md in monthDirs)
                {
                    var taskDirs = Directory.GetDirectories(md);
                    foreach (var td in taskDirs)
                    {
                        string dirName = Path.GetFileName(td);
                        if (dirName.Equals(task.TaskId, StringComparison.OrdinalIgnoreCase) ||
                            dirName.StartsWith(task.TaskId + " ", StringComparison.OrdinalIgnoreCase) ||
                            dirName.StartsWith(task.TaskId + "(", StringComparison.OrdinalIgnoreCase))
                        {
                            task.FolderPath = td;
                            task.FolderExists = true;
                            task.Month = Path.GetFileName(md);
                            ScanFolderFiles(task);
                            found = true;
                            break;
                        }
                    }
                    if (found) break;
                }
            }

            if (!found)
            {
                // Default planned folder path
                task.FolderPath = Path.Combine(rootPath, task.Year, task.Month, task.TaskId);
                task.FolderExists = Directory.Exists(task.FolderPath);
                if (task.FolderExists)
                {
                    ScanFolderFiles(task);
                }
                else
                {
                    task.FileCount = 0;
                }
            }
        }

        public string EnsureTaskFolder(TaskItem task, string rootPath)
        {
            if (string.IsNullOrWhiteSpace(task.FolderPath))
            {
                task.FolderPath = Path.Combine(rootPath, task.Year, task.Month, task.TaskId);
            }

            if (!Directory.Exists(task.FolderPath))
            {
                Directory.CreateDirectory(task.FolderPath);
            }

            task.FolderExists = true;
            ScanFolderFiles(task);
            return task.FolderPath;
        }

        public List<TaskFileItem> GetFilesForTask(TaskItem task)
        {
            List<TaskFileItem> items = new();
            if (string.IsNullOrWhiteSpace(task.FolderPath) || !Directory.Exists(task.FolderPath))
            {
                task.FileCount = 0;
                task.FolderExists = false;
                return items;
            }

            task.FolderExists = true;
            try
            {
                var dirInfo = new DirectoryInfo(task.FolderPath);
                var files = dirInfo.GetFiles("*", SearchOption.AllDirectories);

                foreach (var fi in files)
                {
                    items.Add(TaskFileItem.FromFileInfo(fi));
                }

                task.FileCount = items.Count;
                task.HasVideo = items.Any(f => f.Extension == ".mp4" || f.Extension == ".mov" || f.Extension == ".avi" || f.Extension == ".mkv");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error scanning files: {ex.Message}");
            }

            return items.OrderByDescending(f => f.LastModified).ToList();
        }

        private void ScanFolderFiles(TaskItem task)
        {
            if (Directory.Exists(task.FolderPath))
            {
                try
                {
                    var files = Directory.GetFiles(task.FolderPath, "*", SearchOption.AllDirectories);
                    task.FileCount = files.Length;
                    task.HasVideo = files.Any(f => f.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase));
                }
                catch
                {
                    task.FileCount = 0;
                }
            }
        }

        public void AddFilesToTask(TaskItem task, string[] sourceFiles, string rootPath)
        {
            EnsureTaskFolder(task, rootPath);
            foreach (var src in sourceFiles)
            {
                if (File.Exists(src))
                {
                    string fileName = Path.GetFileName(src);
                    string dest = Path.Combine(task.FolderPath, fileName);

                    // If file exists, create non-conflicting name
                    int counter = 1;
                    while (File.Exists(dest))
                    {
                        string nameWithoutExt = Path.GetFileNameWithoutExtension(fileName);
                        string ext = Path.GetExtension(fileName);
                        dest = Path.Combine(task.FolderPath, $"{nameWithoutExt} ({counter}){ext}");
                        counter++;
                    }

                    File.Copy(src, dest);
                }
            }
            ScanFolderFiles(task);
        }

        public void OpenFolderInExplorer(string folderPath)
        {
            if (Directory.Exists(folderPath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"\"{folderPath}\"",
                    UseShellExecute = true
                });
            }
        }

        public void OpenFile(string filePath)
        {
            if (File.Exists(filePath))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
        }

        public void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url.Trim(),
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to open URL: {ex.Message}");
            }
        }

        #region Excel Synchronization (ClosedXML)

        public void SyncToExcel(List<TaskItem> tasks, string excelFilePath)
        {
            using var wb = new XLWorkbook();

            // 1. Master Tasks Sheet
            var wsMaster = wb.Worksheets.Add("Master Tasks");
            PopulateExcelSheet(wsMaster, tasks);

            // 2. 2026 Tasks Sheet
            var tasks2026 = tasks.Where(t => t.Year == "2026").ToList();
            var ws2026 = wb.Worksheets.Add("2026 Tasks");
            PopulateExcelSheet(ws2026, tasks2026);

            // 3. 2025 Tasks Sheet
            var tasks2025 = tasks.Where(t => t.Year == "2025").ToList();
            var ws2025 = wb.Worksheets.Add("2025 Tasks");
            PopulateExcelSheet(ws2025, tasks2025);

            // 4. Summary & Metrics Sheet
            var wsMetrics = wb.Worksheets.Add("Summary & Metrics");
            BuildMetricsSheet(wsMetrics, tasks);

            // Ensure directory exists
            var dir = Path.GetDirectoryName(excelFilePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            wb.SaveAs(excelFilePath);
        }

        private void PopulateExcelSheet(IXLWorksheet ws, List<TaskItem> tasks)
        {
            string[] headers = {
                "Task ID", "Year", "Month", "Country", "Category",
                "Title / Description", "Status", "Has Video", "File Count",
                "Notes / Remarks", "Task Link", "Folder Link"
            };

            // Header Row
            for (int col = 0; col < headers.Length; col++)
            {
                var cell = ws.Cell(1, col + 1);
                cell.Value = headers[col];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Font.FontName = "Segoe UI";
                cell.Style.Fill.BackgroundColor = XLColor.FromArgb(31, 78, 121); // #1F4E79
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            int row = 2;
            foreach (var t in tasks)
            {
                ws.Cell(row, 1).Value = t.TaskId;
                ws.Cell(row, 1).Style.Font.Bold = true;

                ws.Cell(row, 2).Value = t.Year;
                ws.Cell(row, 3).Value = t.Month;
                ws.Cell(row, 4).Value = t.Country;
                ws.Cell(row, 5).Value = t.Category;
                ws.Cell(row, 6).Value = t.Title;
                ws.Cell(row, 7).Value = t.Status;
                ws.Cell(row, 8).Value = t.HasVideo ? "Yes" : "No";
                ws.Cell(row, 9).Value = t.FileCount;
                ws.Cell(row, 10).Value = t.Notes;

                // Task Link Hyperlink (Jira / External)
                if (!string.IsNullOrWhiteSpace(t.TaskLink) && Uri.TryCreate(t.TaskLink.Trim(), UriKind.Absolute, out _))
                {
                    var taskLinkCell = ws.Cell(row, 11);
                    taskLinkCell.Value = t.TaskLink.Trim();
                    taskLinkCell.SetHyperlink(new XLHyperlink(t.TaskLink.Trim(), "Open Task Link"));
                    taskLinkCell.Style.Font.Underline = XLFontUnderlineValues.Single;
                    taskLinkCell.Style.Font.FontColor = XLColor.FromArgb(37, 99, 235);
                }
                else
                {
                    ws.Cell(row, 11).Value = string.IsNullOrWhiteSpace(t.TaskLink) ? "" : t.TaskLink.Trim();
                }

                // Folder Hyperlink
                if (!string.IsNullOrWhiteSpace(t.FolderPath) && Directory.Exists(t.FolderPath))
                {
                    var linkCell = ws.Cell(row, 12);
                    linkCell.Value = "Open Folder";
                    linkCell.SetHyperlink(new XLHyperlink(t.FolderPath, "Open task folder in Explorer"));
                    linkCell.Style.Font.Underline = XLFontUnderlineValues.Single;
                    linkCell.Style.Font.FontColor = XLColor.FromArgb(37, 99, 235);
                }
                else
                {
                    ws.Cell(row, 12).Value = "No Folder";
                    ws.Cell(row, 12).Style.Font.FontColor = XLColor.Gray;
                }

                // Zebra striping
                if (row % 2 == 0)
                {
                    ws.Range(row, 1, row, headers.Length).Style.Fill.BackgroundColor = XLColor.FromArgb(248, 250, 252);
                }

                row++;
            }

            int lastRow = Math.Max(row - 1, 2);
            var tableRange = ws.Range(1, 1, lastRow, headers.Length);
            tableRange.SetAutoFilter();
            tableRange.Style.Font.FontName = "Segoe UI";
            tableRange.Style.Font.FontSize = 10;
            tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.InsideBorderColor = XLColor.FromArgb(226, 232, 240);
            tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.OutsideBorderColor = XLColor.FromArgb(203, 213, 225);

            ws.Columns().AdjustToContents();
            if (ws.Column(6).Width > 60)
            {
                ws.Column(6).Width = 60;
                ws.Column(6).Style.Alignment.WrapText = true;
            }
            if (ws.Column(10).Width > 40)
            {
                ws.Column(10).Width = 40;
                ws.Column(10).Style.Alignment.WrapText = true;
            }
            if (ws.Column(11).Width > 48)
            {
                ws.Column(11).Width = 48;
            }
        }

        private void BuildMetricsSheet(IXLWorksheet ws, List<TaskItem> tasks)
        {
            ws.Cell(1, 1).Value = "Task Management Dashboard & Summary Metrics";
            ws.Cell(1, 1).Style.Font.Bold = true;
            ws.Cell(1, 1).Style.Font.FontSize = 14;
            ws.Cell(1, 1).Style.Font.FontName = "Segoe UI";
            ws.Cell(1, 1).Style.Font.FontColor = XLColor.FromArgb(15, 23, 42);

            // Metrics Table
            ws.Cell(3, 1).Value = "Key Metric";
            ws.Cell(3, 2).Value = "Value";
            var headerRange = ws.Range("A3:B3");
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromArgb(31, 78, 121);

            int totalTasks = tasks.Count;
            int tasks2026 = tasks.Count(t => t.Year == "2026");
            int tasks2025 = tasks.Count(t => t.Year == "2025");
            int videoTasks = tasks.Count(t => t.HasVideo);
            int linkedFolders = tasks.Count(t => t.FolderExists);
            int totalFiles = tasks.Sum(t => t.FileCount);

            var metricItems = new[]
            {
                ("Total Tasks Recorded", totalTasks),
                ("Tasks in 2026", tasks2026),
                ("Tasks in 2025", tasks2025),
                ("Tasks with Video Recordings", videoTasks),
                ("Tasks with Linked Local Folders", linkedFolders),
                ("Total Files Managed Across Tasks", totalFiles)
            };

            for (int i = 0; i < metricItems.Length; i++)
            {
                int r = 4 + i;
                ws.Cell(r, 1).Value = metricItems[i].Item1;
                ws.Cell(r, 2).Value = metricItems[i].Item2;
                ws.Cell(r, 2).Style.Font.Bold = true;
                if (r % 2 == 0) ws.Range($"A{r}:B{r}").Style.Fill.BackgroundColor = XLColor.FromArgb(248, 250, 252);
            }

            // Categories Table
            ws.Cell(12, 1).Value = "Tasks by Category";
            ws.Cell(12, 2).Value = "Count";
            var catHeader = ws.Range("A12:B12");
            catHeader.Style.Font.Bold = true;
            catHeader.Style.Font.FontColor = XLColor.White;
            catHeader.Style.Fill.BackgroundColor = XLColor.FromArgb(31, 78, 121);

            var catGroups = tasks.GroupBy(t => t.Category)
                                 .OrderByDescending(g => g.Count())
                                 .ToList();

            int cr = 13;
            foreach (var cg in catGroups)
            {
                ws.Cell(cr, 1).Value = cg.Key;
                ws.Cell(cr, 2).Value = cg.Count();
                if (cr % 2 == 0) ws.Range($"A{cr}:B{cr}").Style.Fill.BackgroundColor = XLColor.FromArgb(248, 250, 252);
                cr++;
            }

            ws.Columns().AdjustToContents();
        }

        #endregion
    }
}
