using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using TaskTrackerApp.Models;

namespace TaskTrackerApp.Dialogs
{
    public partial class TaskEditDialog : Window
    {
        private readonly string _rootTaskFilesPath;
        public TaskItem ResultTask { get; private set; }
        public bool ShouldCreateFolder => CreateFolderCheckBox.IsChecked == true;

        public TaskEditDialog(string rootTaskFilesPath, TaskItem? existingTask = null)
        {
            InitializeComponent();
            _rootTaskFilesPath = rootTaskFilesPath;

            InitDropdowns();

            if (existingTask != null)
            {
                DialogTitleText.Text = "Edit Task";
                ResultTask = existingTask;
                PopulateFields(existingTask);
            }
            else
            {
                DialogTitleText.Text = "Add New Task";
                ResultTask = new TaskItem();
                SetDefaults();
            }

            TaskIdBox.TextChanged += (s, e) => UpdatePlannedPath();
            MonthComboBox.SelectionChanged += (s, e) => UpdatePlannedPath();
            MonthComboBox.AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler((s, e) => UpdatePlannedPath()));
            UpdatePlannedPath();
        }

        private void InitDropdowns()
        {
            // Years
            YearComboBox.ItemsSource = new[] { "2026", "2025", "2027", "2028" };
            YearComboBox.SelectedItem = DateTime.Now.Year.ToString();

            // Countries
            CountryComboBox.ItemsSource = new[] {
                "", "DE", "ES", "UK", "IT", "FR", "ZA", "KSA", "NG", "LK", "IQ", "AT", "BG", "EG", "FI", "NL", "PT", "PL", "MT", "CH", "US"
            };
            CountryComboBox.SelectedIndex = 0;

            // Categories
            CategoryComboBox.ItemsSource = new[] {
                "Conversion Action",
                "New Integration",
                "Mids Update",
                "Page Design",
                "Google Data Manager",
                "AI / Internal Tool",
                "Bug Fix / Maintenance",
                "General Task"
            };
            CategoryComboBox.SelectedIndex = 0;

            PopulateMonthsForYear(YearComboBox.SelectedItem?.ToString() ?? "2026");
        }

        private void PopulateMonthsForYear(string year)
        {
            string suffix = year.Length >= 2 ? year.Substring(year.Length - 2) : "26";
            string[] months = new[] {
                $"Jan {suffix}", $"Feb {suffix}", $"Mar {suffix}", $"Apr {suffix}",
                $"May {suffix}", $"June {suffix}", $"July {suffix}", $"Aug {suffix}",
                $"Sept {suffix}", $"Oct {suffix}", $"Nov {suffix}", $"Dec {suffix}"
            };

            MonthComboBox.ItemsSource = months;

            // Pick current month by default
            string currentMonthName = DateTime.Now.ToString("MMM");
            if (currentMonthName == "Jun") currentMonthName = "June";
            if (currentMonthName == "Jul") currentMonthName = "July";
            if (currentMonthName == "Sep") currentMonthName = "Sept";

            string target = $"{currentMonthName} {suffix}";
            int idx = Array.IndexOf(months, target);
            MonthComboBox.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void SetDefaults()
        {
            StatusComboBox.SelectedIndex = 0; // Completed
        }

        private void PopulateFields(TaskItem task)
        {
            TaskIdBox.Text = task.TaskId;
            TitleBox.Text = task.Title;
            YearComboBox.SelectedItem = task.Year;
            MonthComboBox.Text = task.Month;
            CountryComboBox.Text = task.Country;
            CategoryComboBox.Text = task.Category;
            NotesBox.Text = task.Notes;
            TaskLinkBox.Text = task.TaskLink;

            for (int i = 0; i < StatusComboBox.Items.Count; i++)
            {
                if (StatusComboBox.Items[i] is ComboBoxItem item && item.Content.ToString() == task.Status)
                {
                    StatusComboBox.SelectedIndex = i;
                    break;
                }
            }

            CreateFolderCheckBox.IsChecked = !task.FolderExists;
        }

        private void YearComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (YearComboBox.SelectedItem != null)
            {
                PopulateMonthsForYear(YearComboBox.SelectedItem.ToString()!);
                UpdatePlannedPath();
            }
        }

        private void UpdatePlannedPath()
        {
            string tid = string.IsNullOrWhiteSpace(TaskIdBox.Text) ? "<TaskID>" : TaskIdBox.Text.Trim();
            string yr = YearComboBox.Text ?? "2026";
            string mo = MonthComboBox.Text ?? "Nov 26";

            string path = Path.Combine(_rootTaskFilesPath, yr, mo, tid);
            PlannedPathText.Text = $"Folder: {path}";
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string taskId = TaskIdBox.Text.Trim();
            string title = TitleBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(taskId))
            {
                MessageBox.Show("Please enter a Task ID (e.g. EU-18178, AF-8761).", "Required Field", MessageBoxButton.OK, MessageBoxImage.Warning);
                TaskIdBox.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                MessageBox.Show("Please enter a Task Title or Description.", "Required Field", MessageBoxButton.OK, MessageBoxImage.Warning);
                TitleBox.Focus();
                return;
            }

            ResultTask.TaskId = taskId;
            ResultTask.Title = title;
            ResultTask.Year = YearComboBox.Text.Trim();
            ResultTask.Month = MonthComboBox.Text.Trim();
            ResultTask.Country = CountryComboBox.Text.Trim();
            ResultTask.Category = CategoryComboBox.Text.Trim();
            ResultTask.Notes = NotesBox.Text.Trim();
            ResultTask.TaskLink = TaskLinkBox.Text.Trim();

            if (StatusComboBox.SelectedItem is ComboBoxItem selectedStatus)
            {
                ResultTask.Status = selectedStatus.Content.ToString()!;
            }

            // Update planned folder path if not set or if folder changed
            string expectedPath = Path.Combine(_rootTaskFilesPath, ResultTask.Year, ResultTask.Month, ResultTask.TaskId);
            if (string.IsNullOrEmpty(ResultTask.FolderPath) || !ResultTask.FolderExists)
            {
                ResultTask.FolderPath = expectedPath;
            }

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
