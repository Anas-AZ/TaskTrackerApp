using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using TaskTrackerApp.Dialogs;
using TaskTrackerApp.Models;
using TaskTrackerApp.Services;

namespace TaskTrackerApp
{
    public partial class MainWindow : Window
    {
        private readonly TaskManagerService _service = new();
        private readonly AppSettings _settings;
        private readonly ObservableCollection<TaskItem> _tasks = new();
        private readonly ICollectionView _tasksView;

        private TaskItem? _selectedTask;
        private bool _isUpdatingFilters = false;
        private bool _isUpdatingDetailStatus = false;

        public MainWindow()
        {
            InitializeComponent();

            _settings = _service.LoadSettings();
            ApplyTheme(_settings.IsDarkTheme);

            _tasksView = CollectionViewSource.GetDefaultView(_tasks);
            _tasksView.Filter = FilterTaskItem;
            TasksDataGrid.ItemsSource = _tasksView;

            StatusFolderSummary.Text = $"Storage Root: {_settings.TaskFilesRootPath}";
            StatusExcelSummary.Text = $"✓ Linked Sheet: {Path.GetFileName(_settings.StructuredExcelPath)}";

            LoadTasksData();
        }

        private void LoadTasksData()
        {
            _tasks.Clear();
            var loadedList = _service.LoadTasks(_settings.TaskFilesRootPath);

            foreach (var t in loadedList)
            {
                _tasks.Add(t);
            }

            InitFilterDropdowns();
            UpdateKpis();

            // Auto-sync initial structured Excel if not existing yet
            if (!File.Exists(_settings.StructuredExcelPath) && _tasks.Count > 0)
            {
                try
                {
                    _service.SyncToExcel(_tasks.ToList(), _settings.StructuredExcelPath);
                }
                catch { }
            }

            if (_tasks.Count > 0)
            {
                TasksDataGrid.SelectedIndex = 0;
            }
        }

        private static string GetCurrentMonthLabel(out string currentYear)
        {
            currentYear = DateTime.Now.Year.ToString();
            string yrSuffix = currentYear.Length >= 2 ? currentYear.Substring(currentYear.Length - 2) : "26";
            string currentMonthShort = DateTime.Now.ToString("MMM");
            if (currentMonthShort == "Jun") currentMonthShort = "June";
            if (currentMonthShort == "Jul") currentMonthShort = "July";
            if (currentMonthShort == "Sep") currentMonthShort = "Sept";
            return $"{currentMonthShort} {yrSuffix}";
        }

        private void SelectCurrentYearInCombo()
        {
            GetCurrentMonthLabel(out string currentYear);
            if (YearFilterCombo.ItemsSource is IList<string> years)
            {
                int targetYearIndex = years.IndexOf(currentYear);
                YearFilterCombo.SelectedIndex = targetYearIndex > 0 ? targetYearIndex : (years.Count > 1 ? 1 : 0);
            }
        }

        private static int ParseMonthSortKey(string monthLabel)
        {
            if (string.IsNullOrWhiteSpace(monthLabel)) return 0;

            var parts = monthLabel.Trim().Split(new[] { ' ', '-', '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return 0;

            string mPart = parts[0].Trim().ToLowerInvariant();
            int monthNum = mPart switch
            {
                "jan" or "january" => 1,
                "feb" or "february" => 2,
                "mar" or "march" => 3,
                "apr" or "april" => 4,
                "may" => 5,
                "jun" or "june" => 6,
                "jul" or "july" => 7,
                "aug" or "august" => 8,
                "sep" or "sept" or "september" => 9,
                "oct" or "october" => 10,
                "nov" or "november" => 11,
                "dec" or "december" => 12,
                _ => 0
            };

            int yearNum = 0;
            if (parts.Length >= 2 && int.TryParse(parts[parts.Length - 1], out int parsedYr))
            {
                yearNum = parsedYr < 100 ? 2000 + parsedYr : parsedYr;
            }

            return (yearNum * 100) + monthNum;
        }

        private void UpdateMonthFilterOptions(bool selectCurrentMonthIfAvailable = false)
        {
            string selectedYear = YearFilterCombo.SelectedItem?.ToString() ?? "All Years";
            string currentMonthTarget = GetCurrentMonthLabel(out string currentYear);

            IEnumerable<string> yearMonths = _tasks
                .Where(t => selectedYear == "All Years" || string.Equals(t.Year, selectedYear, StringComparison.OrdinalIgnoreCase))
                .Select(t => t.Month)
                .Where(m => !string.IsNullOrWhiteSpace(m));

            if (selectedYear == "All Years" || string.Equals(selectedYear, currentYear, StringComparison.OrdinalIgnoreCase))
            {
                yearMonths = yearMonths.Append(currentMonthTarget);
            }

            var monthsList = yearMonths
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(ParseMonthSortKey)
                .ThenByDescending(m => m)
                .ToList();

            var months = new List<string> { "All Months" };
            months.AddRange(monthsList);
            MonthFilterCombo.ItemsSource = months;

            if (selectCurrentMonthIfAvailable)
            {
                int targetMonthIndex = -1;
                for (int i = 0; i < months.Count; i++)
                {
                    if (months[i].Equals(currentMonthTarget, StringComparison.OrdinalIgnoreCase))
                    {
                        targetMonthIndex = i;
                        break;
                    }
                }
                MonthFilterCombo.SelectedIndex = targetMonthIndex > 0 ? targetMonthIndex : (months.Count > 1 ? 1 : 0);
            }
            else
            {
                MonthFilterCombo.SelectedIndex = 0; // "All Months"
            }
        }

        private void InitFilterDropdowns()
        {
            _isUpdatingFilters = true;

            GetCurrentMonthLabel(out string currentYear);

            // Years (most recent on top)
            var yearsList = _tasks.Select(t => t.Year)
                .Where(y => !string.IsNullOrWhiteSpace(y))
                .Append(currentYear)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(y => int.TryParse(y, out int yr) ? yr : 0)
                .ThenByDescending(y => y)
                .ToList();
            var years = new List<string> { "All Years" };
            years.AddRange(yearsList);
            YearFilterCombo.ItemsSource = years;

            SelectCurrentYearInCombo();

            // Months filtered to the selected year (most recent on top)
            UpdateMonthFilterOptions(selectCurrentMonthIfAvailable: true);

            // Categories
            var categories = new List<string> { "All Categories" };
            categories.AddRange(_tasks.Select(t => t.Category).Where(c => !string.IsNullOrEmpty(c)).Distinct().OrderBy(c => c));
            CategoryFilterCombo.ItemsSource = categories;
            CategoryFilterCombo.SelectedIndex = 0;

            _isUpdatingFilters = false;
            _tasksView.Refresh();
        }

        private bool FilterTaskItem(object obj)
        {
            if (obj is not TaskItem task) return false;

            // Year filter
            string selYear = YearFilterCombo.SelectedItem?.ToString() ?? "All Years";
            if (selYear != "All Years" && task.Year != selYear) return false;

            // Month filter
            string selMonth = MonthFilterCombo.SelectedItem?.ToString() ?? "All Months";
            if (selMonth != "All Months" && task.Month != selMonth) return false;

            // Category filter
            string selCat = CategoryFilterCombo.SelectedItem?.ToString() ?? "All Categories";
            if (selCat != "All Categories" && task.Category != selCat) return false;

            // Search query
            string query = SearchBox.Text.Trim();
            if (!string.IsNullOrEmpty(query))
            {
                bool match =
                    (!string.IsNullOrEmpty(task.TaskId) && task.TaskId.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(task.Title) && task.Title.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(task.Country) && task.Country.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(task.Category) && task.Category.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(task.Notes) && task.Notes.Contains(query, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(task.TaskLink) && task.TaskLink.Contains(query, StringComparison.OrdinalIgnoreCase));

                if (!match) return false;
            }

            return true;
        }

        private void FilterChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingFilters) return;

            if (sender == YearFilterCombo)
            {
                _isUpdatingFilters = true;
                UpdateMonthFilterOptions(selectCurrentMonthIfAvailable: false);
                _isUpdatingFilters = false;
            }

            _tasksView.Refresh();
            UpdateKpis();
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ClearSearchBtn.Visibility = string.IsNullOrWhiteSpace(SearchBox.Text) ? Visibility.Collapsed : Visibility.Visible;
            _tasksView.Refresh();
            UpdateKpis();
        }

        private void ClearSearchBtn_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = string.Empty;
        }

        private void CurrentMonth_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingFilters = true;
            SearchBox.Text = string.Empty;
            CategoryFilterCombo.SelectedIndex = 0;
            SelectCurrentYearInCombo();
            UpdateMonthFilterOptions(selectCurrentMonthIfAvailable: true);
            _isUpdatingFilters = false;
            _tasksView.Refresh();
            UpdateKpis();
            if (TasksDataGrid.Items.Count > 0)
            {
                TasksDataGrid.SelectedIndex = 0;
            }
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            _isUpdatingFilters = true;
            SearchBox.Text = string.Empty;
            YearFilterCombo.SelectedIndex = 0;
            UpdateMonthFilterOptions(selectCurrentMonthIfAvailable: false);
            CategoryFilterCombo.SelectedIndex = 0;
            _isUpdatingFilters = false;
            _tasksView.Refresh();
            UpdateKpis();
        }

        private void UpdateKpis()
        {
            int total = _tasks.Count;
            int count2026 = _tasks.Count(t => t.Year == "2026");
            int linkedFolders = _tasks.Count(t => t.FolderExists);

            TotalTasksBadge.Text = $"{total} Tasks";
            Count2026Text.Text = count2026.ToString();
            LinkedFoldersText.Text = linkedFolders.ToString();

            int visibleCount = _tasksView.Cast<object>().Count();
            StatusFilterSummary.Text = $"Showing {visibleCount} of {total} tasks";
        }

        #region Task Selection & Details View

        private void TasksDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TasksDataGrid.SelectedItem is TaskItem task)
            {
                _selectedTask = task;
                ShowTaskDetails(task);
            }
            else
            {
                _selectedTask = null;
                TaskDetailPanel.Visibility = Visibility.Collapsed;
                NoTaskSelectedText.Visibility = Visibility.Visible;
            }
        }

        private void ShowTaskDetails(TaskItem task)
        {
            NoTaskSelectedText.Visibility = Visibility.Collapsed;
            TaskDetailPanel.Visibility = Visibility.Visible;

            DetailTaskIdText.Text = task.TaskId;
            DetailTitleText.Text = task.Title;
            DetailCategoryText.Text = task.Category;
            DetailYearMonthText.Text = $"{task.Year} • {task.Month}";
            DetailDateAddedText.Text = task.DateAdded;

            _isUpdatingDetailStatus = true;
            int statusIdx = -1;
            for (int i = 0; i < DetailStatusCombo.Items.Count; i++)
            {
                if (DetailStatusCombo.Items[i] is ComboBoxItem item &&
                    string.Equals(item.Content?.ToString(), task.Status, StringComparison.OrdinalIgnoreCase))
                {
                    statusIdx = i;
                    break;
                }
            }
            DetailStatusCombo.SelectedIndex = statusIdx >= 0 ? statusIdx : 0;
            _isUpdatingDetailStatus = false;

            // Country
            if (!string.IsNullOrEmpty(task.Country))
            {
                DetailCountryBadge.Visibility = Visibility.Visible;
                DetailCountryText.Text = task.Country;
            }
            else
            {
                DetailCountryBadge.Visibility = Visibility.Collapsed;
            }

            // Notes
            if (!string.IsNullOrEmpty(task.Notes))
            {
                DetailNotesPanel.Visibility = Visibility.Visible;
                DetailNotesText.Text = task.Notes;
            }
            else
            {
                DetailNotesPanel.Visibility = Visibility.Collapsed;
            }

            // Task Link
            if (!string.IsNullOrWhiteSpace(task.TaskLink))
            {
                DetailOpenLinkBtn.Visibility = Visibility.Visible;
                DetailLinkPanel.Visibility = Visibility.Visible;
                DetailTaskLinkText.Text = task.TaskLink;
            }
            else
            {
                DetailOpenLinkBtn.Visibility = Visibility.Collapsed;
                DetailLinkPanel.Visibility = Visibility.Collapsed;
                DetailTaskLinkText.Text = string.Empty;
            }

            // Folder & Files
            UpdateFolderUi(task);
            LoadFilesForTask(task);
        }

        private void OpenDetailLink_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTask != null && !string.IsNullOrWhiteSpace(_selectedTask.TaskLink))
            {
                _service.OpenUrl(_selectedTask.TaskLink);
            }
        }

        private void DetailStatusCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isUpdatingDetailStatus || _selectedTask == null) return;

            if (DetailStatusCombo.SelectedItem is ComboBoxItem item &&
                item.Content?.ToString() is string newStatus &&
                !string.Equals(_selectedTask.Status, newStatus, StringComparison.Ordinal))
            {
                _selectedTask.Status = newStatus;
                _service.SaveTasks(_tasks);
                SyncExcelSilently();
            }
        }

        private void OpenTaskLinkCell_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string url && !string.IsNullOrWhiteSpace(url))
            {
                _service.OpenUrl(url);
            }
        }

        private void UpdateFolderUi(TaskItem task)
        {
            DetailFolderPathBox.Text = task.FolderPath;

            if (task.FolderExists && Directory.Exists(task.FolderPath))
            {
                FolderStatusBadge.Background = new SolidColorBrush(Color.FromRgb(6, 78, 59));
                FolderStatusText.Text = $"✓ Folder Exists ({task.FileCount} files)";
                FolderStatusText.Foreground = new SolidColorBrush(Color.FromRgb(52, 211, 153));
                OpenFolderBtn.Visibility = Visibility.Visible;
                CreateFolderBtn.Visibility = Visibility.Collapsed;
            }
            else
            {
                FolderStatusBadge.Background = new SolidColorBrush(Color.FromRgb(120, 53, 15));
                FolderStatusText.Text = "⚠️ Folder Not Created Yet";
                FolderStatusText.Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                OpenFolderBtn.Visibility = Visibility.Collapsed;
                CreateFolderBtn.Visibility = Visibility.Visible;
            }
        }

        private void LoadFilesForTask(TaskItem task)
        {
            var files = _service.GetFilesForTask(task);
            FilesListView.ItemsSource = files;
            EmptyFilesMessage.Visibility = files.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            UpdateFolderUi(task);
            UpdateKpis();
        }

        #endregion

        #region Folder & File Actions

        private void OpenFolderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTask != null && !string.IsNullOrEmpty(_selectedTask.FolderPath))
            {
                _service.OpenFolderInExplorer(_selectedTask.FolderPath);
            }
        }

        private void CreateFolderBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTask != null)
            {
                string path = _service.EnsureTaskFolder(_selectedTask, _settings.TaskFilesRootPath);
                _service.SaveTasks(_tasks);
                UpdateFolderUi(_selectedTask);
                LoadFilesForTask(_selectedTask);
                MessageBox.Show($"Folder created successfully at:\n{path}", "Folder Created", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void AddFilesBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTask == null) return;

            var dlg = new OpenFileDialog
            {
                Multiselect = true,
                Title = $"Select files to add to task {_selectedTask.TaskId}"
            };

            if (dlg.ShowDialog() == true && dlg.FileNames.Length > 0)
            {
                _service.AddFilesToTask(_selectedTask, dlg.FileNames, _settings.TaskFilesRootPath);
                _service.SaveTasks(_tasks);
                LoadFilesForTask(_selectedTask);
            }
        }

        private void RefreshFilesBtn_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTask != null)
            {
                LoadFilesForTask(_selectedTask);
            }
        }

        private void OpenRootFolder_Click(object sender, RoutedEventArgs e)
        {
            _service.OpenFolderInExplorer(_settings.TaskFilesRootPath);
        }

        private void OpenFileItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string path)
            {
                _service.OpenFile(path);
            }
        }

        private void FilesListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (FilesListView.SelectedItem is TaskFileItem file)
            {
                _service.OpenFile(file.FullPath);
            }
        }

        private void FilesListView_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
            e.Handled = true;
        }

        private void FilesListView_Drop(object sender, DragEventArgs e)
        {
            if (_selectedTask == null) return;

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    _service.AddFilesToTask(_selectedTask, files, _settings.TaskFilesRootPath);
                    _service.SaveTasks(_tasks);
                    LoadFilesForTask(_selectedTask);
                }
            }
        }

        #endregion

        #region Task Add, Edit, Delete

        private void NewTaskButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new TaskEditDialog(_settings.TaskFilesRootPath)
            {
                Owner = this
            };

            if (dialog.ShowDialog() == true)
            {
                var newTask = dialog.ResultTask;

                // Ensure folder if requested
                if (dialog.ShouldCreateFolder)
                {
                    _service.EnsureTaskFolder(newTask, _settings.TaskFilesRootPath);
                }

                _tasks.Insert(0, newTask);
                _service.SaveTasks(_tasks);

                // Auto-sync to Excel
                SyncExcelSilently();

                InitFilterDropdowns();
                UpdateKpis();

                TasksDataGrid.SelectedItem = newTask;
                TasksDataGrid.ScrollIntoView(newTask);
            }
        }

        private void EditTaskButton_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedTask();
        }

        private void TasksDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            EditSelectedTask();
        }

        private void EditSelectedTask()
        {
            if (_selectedTask == null) return;

            var dialog = new TaskEditDialog(_settings.TaskFilesRootPath, _selectedTask)
            {
                Owner = this
            };

            if (dialog.ShowDialog() == true)
            {
                if (dialog.ShouldCreateFolder && !_selectedTask.FolderExists)
                {
                    _service.EnsureTaskFolder(_selectedTask, _settings.TaskFilesRootPath);
                }

                _service.SaveTasks(_tasks);
                SyncExcelSilently();

                ShowTaskDetails(_selectedTask);
                _tasksView.Refresh();
                UpdateKpis();
            }
        }

        private void DeleteTaskButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedTask == null) return;

            var res = MessageBox.Show(
                $"Are you sure you want to remove task \"{_selectedTask.TaskId}\"?\n(Files on disk will NOT be deleted)",
                "Confirm Delete",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res == MessageBoxResult.Yes)
            {
                _tasks.Remove(_selectedTask);
                _service.SaveTasks(_tasks);
                SyncExcelSilently();

                UpdateKpis();
                if (_tasks.Count > 0)
                {
                    TasksDataGrid.SelectedIndex = 0;
                }
            }
        }

        #endregion

        #region Excel Sync

        private void SyncExcelButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                _service.SyncToExcel(_tasks.ToList(), _settings.StructuredExcelPath);
                string timeStr = DateTime.Now.ToString("h:mm tt");
                StatusExcelSummary.Text = $"✓ Excel Synced ({timeStr})";
                _settings.LastExcelSyncTime = timeStr;
                _service.SaveSettings(_settings);

                MessageBox.Show(
                    $"All {_tasks.Count} tasks have been synchronized successfully to:\n{_settings.StructuredExcelPath}\n\nSheets included:\n- Master Tasks\n- 2026 Tasks\n- 2025 Tasks\n- Summary & Metrics",
                    "Excel Synchronized",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (IOException ioEx)
            {
                MessageBox.Show(
                    $"Could not write to the Excel file because it is currently open in another program (e.g. Microsoft Excel).\n\nPlease close the file and try again.\n\nError: {ioEx.Message}",
                    "File In Use",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to sync to Excel: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SyncExcelSilently()
        {
            try
            {
                _service.SyncToExcel(_tasks.ToList(), _settings.StructuredExcelPath);
                StatusExcelSummary.Text = $"✓ Excel Synced ({DateTime.Now:h:mm tt})";
            }
            catch { }
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SettingsDialog(_service, _settings)
            {
                Owner = this
            };

            if (dlg.ShowDialog() == true && dlg.HasChanges)
            {
                StatusFolderSummary.Text = $"Storage Root: {_settings.TaskFilesRootPath}";
                StatusExcelSummary.Text = $"✓ Linked Sheet: {Path.GetFileName(_settings.StructuredExcelPath)}";

                LoadTasksData();
            }
        }

        #endregion

        #region Theme Switching

        private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
        {
            _settings.IsDarkTheme = !_settings.IsDarkTheme;
            ApplyTheme(_settings.IsDarkTheme);
            _service.SaveSettings(_settings);
        }

        private void ApplyTheme(bool isDark)
        {
            ThemeIconText.Text = isDark ? "☀️" : "🌙";
            ThemeToggleButton.ToolTip = isDark ? "Switch to Light Theme" : "Switch to Dark Theme";

            var res = Application.Current.Resources;

            if (isDark)
            {
                res["WindowBgBrush"] = new SolidColorBrush(Color.FromRgb(15, 23, 42));       // #0F172A
                res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(30, 41, 59));      // #1E293B
                res["CardBgBrush"] = new SolidColorBrush(Color.FromRgb(30, 41, 59));         // #1E293B
                res["CardHoverBrush"] = new SolidColorBrush(Color.FromRgb(51, 65, 85));      // #334155
                res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(71, 85, 105));        // #475569
                res["TextPrimaryBrush"] = new SolidColorBrush(Color.FromRgb(255, 255, 255)); // #FFFFFF
                res["TextSecondaryBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));// #94A3B8
                res["InputBgBrush"] = new SolidColorBrush(Color.FromRgb(30, 41, 59));        // #1E293B
                res["HeaderBgBrush"] = new SolidColorBrush(Color.FromRgb(30, 41, 59));       // #1E293B
                res["DataGridRowAltBrush"] = new SolidColorBrush(Color.FromRgb(24, 34, 52)); // #182234
                res["ButtonHoverBgBrush"] = new SolidColorBrush(Color.FromRgb(51, 65, 85));
                res["ButtonHoverBorderBrush"] = new SolidColorBrush(Color.FromRgb(100, 116, 139));
                res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(51, 65, 85));
                res["BadgeTextBrush"] = new SolidColorBrush(Color.FromRgb(248, 250, 252));
                res["CountryBadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(15, 23, 42));
                res["CountryBadgeBorderBrush"] = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                res["CountryBadgeTextBrush"] = new SolidColorBrush(Color.FromRgb(56, 189, 248));
                res["StatusCompletedBgBrush"] = new SolidColorBrush(Color.FromRgb(6, 78, 59));
                res["StatusCompletedBorderBrush"] = new SolidColorBrush(Color.FromRgb(5, 150, 105));
                res["StatusCompletedTextBrush"] = new SolidColorBrush(Color.FromRgb(52, 211, 153));
            }
            else
            {
                res["WindowBgBrush"] = new SolidColorBrush(Color.FromRgb(248, 250, 252));    // #F8FAFC
                res["SidebarBgBrush"] = new SolidColorBrush(Color.FromRgb(241, 245, 249));   // #F1F5F9
                res["CardBgBrush"] = new SolidColorBrush(Colors.White);
                res["CardHoverBrush"] = new SolidColorBrush(Color.FromRgb(241, 245, 249));
                res["BorderBrush"] = new SolidColorBrush(Color.FromRgb(203, 213, 225));      // #CBD5E1
                res["TextPrimaryBrush"] = new SolidColorBrush(Color.FromRgb(15, 23, 42));     // #0F172A (Deep Slate)
                res["TextSecondaryBrush"] = new SolidColorBrush(Color.FromRgb(71, 85, 105)); // #475569 (Crisp Medium)
                res["InputBgBrush"] = new SolidColorBrush(Colors.White);
                res["HeaderBgBrush"] = new SolidColorBrush(Colors.White);
                res["DataGridRowAltBrush"] = new SolidColorBrush(Color.FromRgb(241, 245, 249));
                res["ButtonHoverBgBrush"] = new SolidColorBrush(Color.FromRgb(241, 245, 249));
                res["ButtonHoverBorderBrush"] = new SolidColorBrush(Color.FromRgb(148, 163, 184));
                res["BadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(226, 232, 240));     // #E2E8F0
                res["BadgeTextBrush"] = new SolidColorBrush(Color.FromRgb(30, 41, 59));      // #1E293B (Dark Navy)
                res["CountryBadgeBgBrush"] = new SolidColorBrush(Color.FromRgb(224, 242, 254));
                res["CountryBadgeBorderBrush"] = new SolidColorBrush(Color.FromRgb(2, 132, 199));
                res["CountryBadgeTextBrush"] = new SolidColorBrush(Color.FromRgb(3, 105, 161));
                res["StatusCompletedBgBrush"] = new SolidColorBrush(Color.FromRgb(220, 252, 231));
                res["StatusCompletedBorderBrush"] = new SolidColorBrush(Color.FromRgb(22, 163, 74));
                res["StatusCompletedTextBrush"] = new SolidColorBrush(Color.FromRgb(21, 128, 61));
            }
        }

        #endregion
    }
}
