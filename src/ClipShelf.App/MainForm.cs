using ClipShelf.UI;
using Microsoft.AspNetCore.Components.WebView.WindowsForms;
using Microsoft.Extensions.DependencyInjection;

namespace ClipShelf.App;

[System.ComponentModel.DesignerCategory("Code")]
internal sealed class MainForm : Form
{
    public MainForm(IServiceProvider services)
    {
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
}
