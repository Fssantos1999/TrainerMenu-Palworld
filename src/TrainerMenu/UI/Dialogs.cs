#if !PAL_WPF
global using TrainerDialog = System.Windows.Forms.Form;
global using DesktopTimer = System.Windows.Forms.Timer;
global using TrainerState = System.Windows.Forms.Form;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private static string? SelectFolder(Form owner, string description, bool allowNewFolder)
    {
        using var picker = new FolderBrowserDialog { Description = description, ShowNewFolderButton = allowNewFolder };
        return picker.ShowDialog(owner) == DialogResult.OK ? picker.SelectedPath : null;
    }

    private void ScheduleClose()
    {
        if (IsHandleCreated) BeginInvoke(Close);
    }

    private static void ConfigureDialog(TrainerDialog dialog, bool resizable, bool keyPreview = false)
    {
        dialog.StartPosition = FormStartPosition.CenterParent;
        dialog.ShowInTaskbar = !resizable && !keyPreview;
        dialog.KeyPreview = keyPreview;
        if (resizable) return;
        dialog.FormBorderStyle = FormBorderStyle.FixedDialog;
        dialog.MaximizeBox = dialog.MinimizeBox = false;
    }
}
#endif
