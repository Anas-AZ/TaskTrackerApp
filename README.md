# Tasks Tracker (WPF C# .NET Desktop App)

A modern, high-contrast desktop application for Windows built with **C# (.NET 10)**, **WPF**, and **ClosedXML** to organize tasks worked, manage monthly task folders/files, store clickable Jira/external task links, and keep a linked structured Excel workbook synchronized in real time.

---

## 🚀 Installation (For End Users)

1. Go to the **Releases** section on the right side of this GitHub repository.
2. Download **`TaskTracker_Setup.exe`** (self-contained Windows installer — no .NET installation required) or **`TaskTracker-v1.0.0-Portable.zip`**.
3. Run `TaskTracker_Setup.exe` to install Tasks Tracker with Desktop & Start Menu shortcuts and configure your `Task Files` storage directory.

### Running from Source (Developers)
* **Requirements**: .NET 10 SDK (Windows)
```powershell
git clone <your-repo-url>
cd TaskTrackerApp
dotnet run
```

---

## ✨ Features

### 1. 📂 Automatic Monthly Folder Management
* **Automatic Creation**: When adding a new task, the application automatically creates its dedicated folder under your configured storage root:
  ```
  <Task Files Root>\<Year>\<Month Folder>\<TaskId>
  ```
  *(e.g., `Task Files\2026\Nov 26\EU-21050`)*
* **Folder File Explorer**:
  * View all files in the task folder in real time (`.sql`, `.pdf`, `.docx`, images, logs, etc.).
  * **Double-click any file** to open it immediately in its default Windows app.
  * **Drag & Drop**: Drag files directly from Windows Explorer into the task's files view to copy them into the task folder.
  * **Open in Explorer / Add Files**: Quick buttons for folder navigation and multi-file import.

### 2. 🔗 Task Links (Jira / External URLs)
* Attach a Jira or external URL to any task via the **Add / Edit Task** dialog.
* Open links in one click directly from the **Link (`🔗`)** column in the task table or the **🔗 Open Link** button in the task detail pane.

### 3. 📊 Linked Structured Excel Workbook
* Synchronizes all tasks to **`Tasks Worked (Structured).xlsx`** inside your configured storage folder.
* **4 Structured Sheets**:
  1. **`Master Tasks`**: All tasks, auto-filtered, styled headers, zebra striping, clickable **Task Link** URLs, and clickable **Folder Link** hyperlinks.
  2. **`2026 Tasks`** & **`2025 Tasks`**: Year-specific views.
  3. **`Summary & Metrics`**: Live KPI summary table.
* **Real-Time Sync**: Adding, editing, or deleting tasks automatically updates the local JSON database and linked Excel sheet, plus a manual **📊 Sync Excel** button in the toolbar.

### 4. 🔍 Smart Search, Filters & Settings
* **Current Month Default**: Opens filtered to the current year and month automatically.
* **Search Bar**: Multi-field search across Task ID, Title, Country, Category, Notes, Task Link, and Files.
* **⚙️ Settings Dialog**: Configure your `Task Files` root folder and linked Excel workbook path anytime.
* **🌙 / ☀️ Dark & Light Themes**: High-contrast dark and light modes persisted in `Data/settings.json`.

---

## 📁 Project Structure

```
TaskTrackerApp/
├── App.xaml / App.xaml.cs          # Theme resources and high-contrast control templates
├── MainWindow.xaml / .cs           # Split-view UI, DataGrid, file explorer, drag & drop
├── Dialogs/
│   ├── TaskEditDialog.xaml / .cs   # Add/Edit task modal with auto-folder creation & task link
│   └── SettingsDialog.xaml / .cs   # Storage root & Excel workbook configuration
├── Models/
│   ├── TaskItem.cs                 # Task entity model with INotifyPropertyChanged
│   ├── TaskFileItem.cs             # File metadata model
│   └── AppSettings.cs              # Dynamic default paths and theme settings
├── Services/
│   └── TaskManagerService.cs       # JSON persistence, folder scanning, ClosedXML Excel sync
├── Installer/
│   └── TaskTracker_Setup.cs        # Self-contained Windows Setup Wizard source
└── TaskTrackerApp.csproj           # .NET 10 WPF project file
```
