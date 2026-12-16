using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TaskTrackerApp.Models
{
    public class TaskItem : INotifyPropertyChanged
    {
        private string _id = Guid.NewGuid().ToString("N");
        private string _taskId = string.Empty;
        private string _year = DateTime.Now.Year.ToString();
        private string _month = DateTime.Now.ToString("MMM yy");
        private string _title = string.Empty;
        private string _country = string.Empty;
        private string _category = "General Task";
        private string _notes = string.Empty;
        private string _taskLink = string.Empty;
        private bool _hasVideo = false;
        private string _status = "Completed";
        private int _fileCount = 0;
        private string _folderPath = string.Empty;
        private bool _folderExists = false;
        private string _dateAdded = DateTime.Now.ToString("yyyy-MM-dd");

        public string Id
        {
            get => _id;
            set { _id = value; OnPropertyChanged(); }
        }

        public string TaskId
        {
            get => _taskId;
            set { _taskId = value; OnPropertyChanged(); }
        }

        public string Year
        {
            get => _year;
            set { _year = value; OnPropertyChanged(); }
        }

        public string Month
        {
            get => _month;
            set { _month = value; OnPropertyChanged(); }
        }

        public string Title
        {
            get => _title;
            set { _title = value; OnPropertyChanged(); }
        }

        public string Country
        {
            get => _country;
            set { _country = value; OnPropertyChanged(); }
        }

        public string Category
        {
            get => _category;
            set { _category = value; OnPropertyChanged(); }
        }

        public string Notes
        {
            get => _notes;
            set { _notes = value; OnPropertyChanged(); }
        }

        public string TaskLink
        {
            get => _taskLink;
            set
            {
                _taskLink = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasTaskLink));
            }
        }

        [System.Text.Json.Serialization.JsonIgnore]
        public bool HasTaskLink => !string.IsNullOrWhiteSpace(_taskLink);

        public bool HasVideo
        {
            get => _hasVideo;
            set { _hasVideo = value; OnPropertyChanged(); }
        }

        public string Status
        {
            get => _status;
            set { _status = value; OnPropertyChanged(); }
        }

        public int FileCount
        {
            get => _fileCount;
            set { _fileCount = value; OnPropertyChanged(); }
        }

        public string FolderPath
        {
            get => _folderPath;
            set { _folderPath = value; OnPropertyChanged(); }
        }

        public bool FolderExists
        {
            get => _folderExists;
            set { _folderExists = value; OnPropertyChanged(); }
        }

        public string DateAdded
        {
            get => _dateAdded;
            set { _dateAdded = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
        }
    }
}
