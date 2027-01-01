using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;

namespace DiskPilot;

public partial class MainWindow : Window
{
    private static readonly TimeSpan MinAge = TimeSpan.FromHours(24);

    public ObservableCollection<Category> Categories { get; } = new();

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct SHQUERYRBINFO { public int cbSize; public long i64Size; public long i64NumItems; }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHQueryRecycleBin(string? path, ref SHQUERYRBINFO info);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? path, uint flags);

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        BuildCategories();
        UpdateSelectionInfo();
    }

    private static string Local => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    private static string Roaming => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    private static string WindowsDir => Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    private void BuildCategories()
    {
        Categories.Add(new Category("temp", "\uE74D", "Temporary files", "Current user's temp folder", true, Path.GetTempPath()));
        Categories.Add(new Category("thumbs", "\uEB9F", "Thumbnail cache", "Explorer thumbnails, rebuilt automatically", true, Path.Combine(Local, "Microsoft", "Windows", "Explorer")));
        Categories.Add(new Category("wer", "\uE7BA", "Error reports", "Windows Error Reporting archives", true, Path.Combine(Local, "Microsoft", "Windows", "WER")));
        Categories.Add(new Category("chrome", "\uE774", "Chrome cache", "Browser cache, if installed", false, Path.Combine(Local, "Google", "Chrome", "User Data", "Default", "Cache")));
        Categories.Add(new Category("edge", "\uE774", "Edge cache", "Microsoft Edge browser cache", false, Path.Combine(Local, "Microsoft", "Edge", "User Data", "Default", "Cache")));
        Categories.Add(new Category("recent", "\uE81C", "Recent documents", "Shortcuts from the recent files list", false, Path.Combine(Roaming, "Microsoft", "Windows", "Recent")));
        Categories.Add(new Category("wu", "\uE896", "Windows Update downloads", "Downloaded update packages", true, Path.Combine(WindowsDir, "SoftwareDistribution", "Download")));

        var recycle = new Category("recycle", "\uE74D", "Recycle Bin", "All items in the bin, age is ignored", false, "");
        recycle.IsRecycle = true;
        Categories.Add(recycle);

        foreach (var c in Categories)
        {
            c.IsSelected = true;
            c.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(Category.IsSelected)) UpdateSelectionInfo(); };
        }
    }

    private void UpdateSelectionInfo() =>
        SelectionText.Text = $"Categories selected: {Categories.Count(c => c.IsSelected)}";

    private void SetBusy(bool busy)
    {
        AnalyzeButton.IsEnabled = !busy;
        CleanButton.IsEnabled = !busy;
        ToggleButton.IsEnabled = !busy;
        OpenTempButton.IsEnabled = !busy;
        Progress.IsIndeterminate = busy;
    }

    private static string Format(long bytes) =>
        bytes < 1024 * 1024 ? $"{bytes / 1024.0:F0} KB" : $"{bytes / 1024.0 / 1024.0:F1} MB";

    private static (long Bytes, int Files) MeasureFolder(string root)
    {
        if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return (0, 0);
        long bytes = 0; int files = 0;
        var cutoff = DateTime.UtcNow - MinAge;
        var options = new EnumerationOptions
        {
            IgnoreInaccessible = true,
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        try
        {
            foreach (var f in Directory.EnumerateFiles(root, "*", options))
            {
                try
                {
                    var info = new FileInfo(f);
                    if (info.LastWriteTimeUtc > cutoff) continue;
                    bytes += info.Length; files++;
                }
                catch { }
            }
        }
        catch { }
        return (bytes, files);
    }

    private static (long Bytes, int Files) MeasureRecycle()
    {
        try
        {
            var info = new SHQUERYRBINFO { cbSize = Marshal.SizeOf<SHQUERYRBINFO>() };
            if (SHQueryRecycleBin(null, ref info) == 0) return (info.i64Size, (int)info.i64NumItems);
        }
        catch { }
        return (0, 0);
    }

    private static (long Freed, int Deleted, int Skipped) CleanFolder(string root)
    {
        long freed = 0; int deleted = 0, skipped = 0;
        if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return (0, 0, 0);
        var cutoff = DateTime.UtcNow - MinAge;
        var options = new EnumerationOptions
        {
            IgnoreInaccessible = true,
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        try
        {
            foreach (var f in Directory.EnumerateFiles(root, "*", options))
            {
                try
                {
                    var info = new FileInfo(f);
                    if (!info.Exists || info.LastWriteTimeUtc > cutoff) { skipped++; continue; }
                    long len = info.Length;
                    File.Delete(f);
                    freed += len; deleted++;
                }
                catch { skipped++; }
            }
        }
        catch { }
        return (freed, deleted, skipped);
    }

    private async void AnalyzeButton_Click(object sender, RoutedEventArgs e)
    {
        var targets = Categories.Where(c => c.IsSelected).ToList();
        if (targets.Count == 0) { StatusText.Text = "Select at least one category."; return; }

        SetBusy(true);
        StatusText.Text = "Scanning selected categories...";

        long total = 0;
        try
        {
            foreach (var c in targets)
            {
                var (bytes, files) = await Task.Run(() => c.IsRecycle ? MeasureRecycle() : MeasureFolder(c.Path));
                c.SizeText = c.IsRecycle
                    ? (bytes == 0 ? "empty" : $"{Format(bytes)} · {files} items")
                    : (bytes == 0 ? "—" : $"{Format(bytes)} · {files} files");
                total += bytes;
            }

            StatusText.Text = $"Scan finished. About {Format(total)} can be cleaned with the 24 h filter. " +
                              "Busy and newer files will be skipped.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Scan failed: " + ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ToggleButton_Click(object sender, RoutedEventArgs e)
    {
        bool select = Categories.Any(c => !c.IsSelected);
        foreach (var c in Categories) c.IsSelected = select;
        ToggleButton.Content = select ? "Clear all" : "Select all";
    }

    private void OpenTempButton_Click(object sender, RoutedEventArgs e) =>
        Process.Start(new ProcessStartInfo(Path.GetTempPath()) { UseShellExecute = true })?.Dispose();

    private async void CleanButton_Click(object sender, RoutedEventArgs e)
    {
        var targets = Categories.Where(c => c.IsSelected).ToList();
        if (targets.Count == 0) { StatusText.Text = "Select at least one category."; return; }

        var names = string.Join("\n- ", targets.Select(t => t.Title));
        var answer = MessageBox.Show(
            "Selected for cleaning:\n- " + names +
            "\n\nFiles younger than 24 hours and files in use are kept. Continue?",
            "Confirm cleanup", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        SetBusy(true);
        StatusText.Text = "Cleaning...";

        try
        {
            long freed = 0; int deleted = 0, skipped = 0;

            foreach (var c in targets)
            {
                if (c.IsRecycle)
                {
                    long size = MeasureRecycle().Bytes;
                    bool ok = await Task.Run(() => SHEmptyRecycleBin(IntPtr.Zero, null, 0x7) == 0);
                    if (ok) freed += size;
                    c.SizeText = "empty";
                    continue;
                }

                var r = await Task.Run(() => CleanFolder(c.Path));
                freed += r.Freed; deleted += r.Deleted; skipped += r.Skipped;
                c.SizeText = "—";
            }

            StatusText.Text = $"Done. Deleted: {deleted}. Freed: {Format(freed)}. " +
                              $"Skipped (in use or newer): {skipped}.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "Cleanup failed: " + ex.Message;
        }
        finally
        {
            SetBusy(false);
        }
    }
}

public class Category : INotifyPropertyChanged
{
    private bool _selected;
    private string _size = "—";

    public Category(string id, string icon, string title, string description, bool needsAdmin, string path)
    {
        Id = id; Icon = icon; Title = title; Description = description; Path = path;
        AdminBadge = needsAdmin ? Visibility.Visible : Visibility.Collapsed;
    }

    public string Id { get; }
    public string Icon { get; }
    public string Title { get; }
    public string Description { get; }
    public string Path { get; }
    public Visibility AdminBadge { get; }
    public bool IsRecycle { get; set; }

    public bool IsSelected
    {
        get => _selected;
        set { _selected = value; OnPropertyChanged(nameof(IsSelected)); }
    }

    public string SizeText
    {
        get => _size;
        set { _size = value; OnPropertyChanged(nameof(SizeText)); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
