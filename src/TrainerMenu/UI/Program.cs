namespace TrainerMenuExternal;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        if (args.FirstOrDefault() == RestartUpdate.Worker)
            return RestartUpdate.RunWorker(args, text => MessageBox.Show(text, "PalTrainer · Atualização",
                MessageBoxButtons.OK, MessageBoxIcon.Warning));
        string? ticket = args is [RestartUpdate.Restart, var id] ? id : null;
        if (ticket == null && RestartUpdate.Updating)
        {
            MessageBox.Show("Aguarde o término da atualização.", "PalTrainer");
            return 1;
        }
        using var form = new MainForm();
        if (ticket != null) form.Enabled = false;
        form.Shown += async (_, _) =>
        {
            if (ticket != null)
            {
                await Task.Yield();
                bool accepted = await RestartUpdate.ConfirmStartup(ticket);
                if (form.IsDisposed) return;
                if (!accepted) { form.Close(); return; }
                form.Enabled = true;
            }
            form.CheckModuleUpdates();
            form.CheckReleasePreference();
        };
        Application.Run(form);
        using var pending = form.PendingUpdate;
        pending?.Commit();
        return 0;
    }
}
