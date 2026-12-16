using System;

namespace TaskTrackerApp.Models
{
    public class TaskFileItem
    {
        public string Name { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public string SizeFormatted { get; set; } = string.Empty;
        public DateTime LastModified { get; set; }
        public string Extension { get; set; } = string.Empty;
        public string IconDisplay { get; set; } = "📄";
        public string TypeDescription { get; set; } = string.Empty;

        public static TaskFileItem FromFileInfo(System.IO.FileInfo fi)
        {
            string ext = fi.Extension.ToLowerInvariant();
            string icon = "📄";
            string desc = "File";

            switch (ext)
            {
                case ".sql":
                    icon = "🗄️";
                    desc = "SQL Script";
                    break;
                case ".mp4":
                case ".mov":
                case ".avi":
                case ".mkv":
                    icon = "🎬";
                    desc = "Video Recording";
                    break;
                case ".pdf":
                    icon = "📑";
                    desc = "PDF Document";
                    break;
                case ".xlsx":
                case ".xls":
                case ".csv":
                    icon = "📊";
                    desc = "Spreadsheet";
                    break;
                case ".docx":
                case ".doc":
                case ".txt":
                case ".md":
                    icon = "📝";
                    desc = "Text Document";
                    break;
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".gif":
                case ".bmp":
                    icon = "🖼️";
                    desc = "Image";
                    break;
                case ".zip":
                case ".rar":
                case ".7z":
                    icon = "📦";
                    desc = "Archive";
                    break;
                case ".json":
                case ".xml":
                case ".config":
                    icon = "⚙️";
                    desc = "Config / Data";
                    break;
            }

            string sizeStr;
            if (fi.Length > 1024 * 1024)
            {
                sizeStr = $"{fi.Length / (1024.0 * 1024.0):F1} MB";
            }
            else if (fi.Length > 1024)
            {
                sizeStr = $"{fi.Length / 1024.0:F1} KB";
            }
            else
            {
                sizeStr = $"{fi.Length} B";
            }

            return new TaskFileItem
            {
                Name = fi.Name,
                FullPath = fi.FullName,
                SizeBytes = fi.Length,
                SizeFormatted = sizeStr,
                LastModified = fi.LastWriteTime,
                Extension = ext,
                IconDisplay = icon,
                TypeDescription = desc
            };
        }
    }
}
