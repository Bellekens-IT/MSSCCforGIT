using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MSSCCforGIT;

/// <summary>
/// Shows the "git log" history for a single file as a ListView, replacing the plain MessageBoxW
/// output that SccHistory previously used.
/// </summary>
public partial class HistoryForm : Form
{
    private readonly string _fullPath;

    public HistoryForm(string dialogTitle, string fullPath, string relativePath, IReadOnlyList<HistoryEntry> entries)
    {
        _fullPath = fullPath;

        InitializeComponent();

        Text = dialogTitle;
        headerLabel.Text = System.IO.Path.GetFileName(relativePath);

        if (File.Exists(fullPath))
        {
            pathLabel.Text = fullPath;
            pathLabel.ForeColor = SystemColors.WindowText;
        }
        else
        {
            pathLabel.Text = $"{fullPath} (missing)";
            pathLabel.ForeColor = Color.Red;
        }

        PopulateHistoryListView(entries);
    }

    private void PopulateHistoryListView(IReadOnlyList<HistoryEntry> entries)
    {
        foreach (HistoryEntry entry in entries)
        {
            var item = new ListViewItem(entry.Hash);
            item.SubItems.Add(entry.Date);
            item.SubItems.Add(entry.Author);
            item.SubItems.Add(entry.Message);
            historyListView.Items.Add(item);
        }

        if (entries.Count == 0)
        {
            historyListView.Items.Add(new ListViewItem(new[] { "", "", "", "(no history available)" }));
        }
    }

    private void openExplorerButton_Click(object sender, EventArgs e)
    {
        OpenInExplorer(_fullPath);
    }

    /// <summary>
    /// Opens Windows Explorer with the given file pre-selected, using the standard
    /// "explorer.exe /select,&lt;path&gt;" convention. If the file no longer exists (e.g. it was
    /// since deleted from version control), falls back to opening its containing folder instead,
    /// since "/select" on a non-existent path silently opens Explorer at its default location
    /// (the desktop) rather than erroring or at least showing the right folder.
    /// </summary>
    private static void OpenInExplorer(string fullPath)
    {
        try
        {
            if (File.Exists(fullPath))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    ArgumentList = { $"/select,{fullPath}" },
                    UseShellExecute = true,
                });
                return;
            }

            string? directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    ArgumentList = { directory },
                    UseShellExecute = true,
                });
                return;
            }

            MessageBox.Show($"The file (or its containing folder) no longer exists:\n{fullPath}", "File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch
        {
            // Best-effort only; not critical if Explorer can't be launched.
        }
    }

    /// <summary>
    /// Convenience helper used by MsscciExports so callers don't need to know about the form's
    /// constructor/ShowDialog details.
    /// </summary>
    public static void ShowHistory(IntPtr owner, string dialogTitle, string fullPath, string relativePath, IReadOnlyList<HistoryEntry> entries)
    {
        using var form = new HistoryForm(dialogTitle, fullPath, relativePath, entries);
        form.ShowDialog(new Win32Window(owner));
    }
}
