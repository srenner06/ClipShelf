using ClipShelf.App.Desktop;
using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.UI;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;

namespace ClipShelf.App;

[System.ComponentModel.DesignerCategory("Code")]
internal sealed class MainForm : Form
{
    private const int MinimumReachableWidth = 100;

    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(10);

    private readonly TransferQueue _transfers;
    private readonly WindowStore _windowStore;
    private bool _isMaximized;

    public MainForm(IServiceProvider services)
    {
        _transfers = services.GetRequiredService<TransferQueue>();
        _windowStore = services.GetRequiredService<WindowStore>();

        SuspendLayout();

        Text = "ClipShelf";
        Icon = new Icon(typeof(MainForm), "ClipShelf.ico");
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

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (_windowStore.Load() is { } placement)
            Restore(placement);
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);

        if (WindowState != FormWindowState.Minimized)
            _isMaximized = WindowState == FormWindowState.Maximized;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        var bounds = GetNormalBounds();
        _windowStore.TrySave(new WindowPlacement(bounds.X, bounds.Y, bounds.Width, bounds.Height, _isMaximized));

        base.OnFormClosed(e);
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

    private Rectangle GetNormalBounds()
    {
        if (WindowState == FormWindowState.Normal)
            return Bounds;

        var screen = Screen.FromControl(this);
        return WindowState == FormWindowState.Minimized || screen.Equals(Screen.FromRectangle(RestoreBounds))
            ? RestoreBounds
            : new Rectangle(screen.WorkingArea.Location, RestoreBounds.Size);
    }

    private void Restore(WindowPlacement placement)
    {
        var bounds = new Rectangle(placement.X, placement.Y, placement.Width, placement.Height);
        if (IsTitleBarReachable(bounds))
        {
            Location = bounds.Location;
            Size = bounds.Size;
        }
        else
        {
            var screen = Screen.FromControl(this).WorkingArea;
            Size = new Size(Math.Min(bounds.Width, screen.Width), Math.Min(bounds.Height, screen.Height));
            Location = new Point(screen.X + ((screen.Width - Width) / 2), screen.Y + ((screen.Height - Height) / 2));
        }

        if (placement.IsMaximized)
            WindowState = FormWindowState.Maximized;
    }

    private static bool IsTitleBarReachable(Rectangle windowBounds)
    {
        var titleBar = new Rectangle(windowBounds.Location, new Size(windowBounds.Width, SystemInformation.CaptionHeight));
        return Screen.AllScreens
            .Select(s => Rectangle.Intersect(s.WorkingArea, titleBar))
            .Any(visible => visible.Width >= MinimumReachableWidth && visible.Height > 0);
    }

    private bool ConfirmStoppingTransfers() =>
        MessageBox.Show(
            this,
            $"{Texts.CloseWhileMoving}\n\n{Texts.CloseAnyway}",
            Text,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
}
