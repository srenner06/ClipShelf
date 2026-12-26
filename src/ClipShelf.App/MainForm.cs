using ClipShelf.Core;
using ClipShelf.UI;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;

namespace ClipShelf.App;

[System.ComponentModel.DesignerCategory("Code")]
internal sealed class MainForm : Form
{
    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(10);

    private readonly TransferQueue _transfers;

    public MainForm(IServiceProvider services)
    {
        _transfers = services.GetRequiredService<TransferQueue>();

        SuspendLayout();

        Text = "ClipShelf";
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1280, 800);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(0x15, 0x17, 0x1B);

        var webView = new BlazorWebView
        {
            Dock = DockStyle.Fill,
            HostPage = Path.Combine("wwwroot", "index.html"),
            Services = services,
        };

        webView.WebView.DefaultBackgroundColor = BackColor;

        // WebView2 only applies folder mappings to pages loaded afterwards.
        webView.BlazorWebViewInitialized += (_, e) =>
            services.GetRequiredService<WebViewMediaSource>().Attach(e.WebView.CoreWebView2);

        webView.RootComponents.Add<Routes>("#app");
        Controls.Add(webView);

        ResumeLayout(performLayout: true);
    }

    protected override async void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);

        if (e.CloseReason is CloseReason.WindowsShutDown or CloseReason.ApplicationExitCall || _transfers.Active.Count == 0)
            return;

        e.Cancel = true;
        if (!Enabled || !ConfirmStoppingTransfers())
            return;

        Enabled = false;
        try
        {
            await _transfers.StopAsync().WaitAsync(StopTimeout);
        }
        catch (TimeoutException)
        {
        }

        Application.Exit();
    }

    private bool ConfirmStoppingTransfers() =>
        MessageBox.Show(
            this,
            "ClipShelf is still moving files. If you close it now, the unfinished ones stay where they are.\n\nClose anyway?",
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
}
