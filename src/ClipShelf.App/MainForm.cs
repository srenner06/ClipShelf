using ClipShelf.App.Desktop;
using ClipShelf.Core.Files;
using ClipShelf.Core.Settings;
using ClipShelf.UI;
using ClipShelf.UI.Appearance;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace ClipShelf.App;

[System.ComponentModel.DesignerCategory("Code")]
internal sealed class MainForm : Form
{
    private const int MinimumReachableWidth = 100;

    private static readonly TimeSpan StopTimeout = TimeSpan.FromSeconds(10);

    private readonly TransferQueue _transfers;
    private readonly WindowStore _windowStore;
    private readonly ThemeState _theme;
    private readonly ZoomState _zoom;
    private readonly WindowPlacement? _lastPlacement;
    private readonly BlazorWebView _webView;
    private bool _isMaximized;

    public MainForm(IServiceProvider services)
    {
        _transfers = services.GetRequiredService<TransferQueue>();
        _windowStore = services.GetRequiredService<WindowStore>();
        _theme = services.GetRequiredService<ThemeState>();
        _zoom = services.GetRequiredService<ZoomState>();
        _lastPlacement = _windowStore.Load();
        _zoom.Use(_lastPlacement?.Zoom ?? ZoomState.Normal);

        SuspendLayout();

        Text = "ClipShelf";
        Icon = new Icon(typeof(MainForm), "ClipShelf.ico");
        AutoScaleDimensions = new SizeF(96, 96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(1280, 800);
        MinimumSize = new Size(900, 600);
        StartPosition = FormStartPosition.CenterScreen;

        _webView = new BlazorWebView
        {
            Dock = DockStyle.Fill,
            HostPage = Path.Combine("wwwroot", "index.html"),
            Services = services,
        };

        // WebView2 only applies folder mappings to pages loaded afterwards.
        _webView.BlazorWebViewInitialized += (_, e) =>
        {
            services.GetRequiredService<WebViewMediaSource>().Attach(e.WebView.CoreWebView2);
            services.GetRequiredService<WebViewFileDrops>().Attach(e.WebView.CoreWebView2);
            e.WebView.CoreWebView2.Settings.IsZoomControlEnabled = false;
            e.WebView.CoreWebView2.Settings.IsPinchZoomEnabled = false;
            ShowTheme();
        };

        _webView.RootComponents.Add<Routes>("#app");
        Controls.Add(_webView);

        ShowTheme();
        ShowZoom();
        _theme.Changed += OnThemeChanged;
        _zoom.Changed += ShowZoom;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

        ResumeLayout(performLayout: true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _theme.Changed -= OnThemeChanged;
            _zoom.Changed -= ShowZoom;
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        }

        base.Dispose(disposing);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        TitleBar.SetDark(Handle, _theme.IsDark);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        if (_lastPlacement is not null)
            Restore(_lastPlacement);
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
        _windowStore.TrySave(new WindowPlacement(bounds.X, bounds.Y, bounds.Width, bounds.Height, _isMaximized, _zoom.Percent));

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

    private void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category == UserPreferenceCategory.General)
            _theme.Refresh();
    }

    // SetColorMode processes waiting window messages, so it can't run inside an event of the page.
    private void OnThemeChanged() => BeginInvoke(() =>
    {
        Application.SetColorMode(_theme.IsDark ? SystemColorMode.Dark : SystemColorMode.Classic);
        ShowTheme();
    });

    private void ShowTheme()
    {
        BackColor = ColorTranslator.FromHtml(_theme.Background);
        _webView.WebView.DefaultBackgroundColor = BackColor;
        if (_webView.WebView.CoreWebView2 is { } browser)
            browser.Profile.PreferredColorScheme = _theme.IsDark ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Light;

        if (IsHandleCreated)
            TitleBar.SetDark(Handle, _theme.IsDark);
    }

    private void ShowZoom() => _webView.WebView.ZoomFactor = _zoom.Percent / 100.0;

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
