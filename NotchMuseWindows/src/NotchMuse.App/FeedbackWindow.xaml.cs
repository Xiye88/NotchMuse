using System.Net.Http;
using System.Windows;
using NotchMuse.App.Themes;
using NotchMuse.Core;

namespace NotchMuse.App;

public partial class FeedbackWindow : Window
{
    private readonly HttpClient client;
    private readonly bool english;
    private readonly string info;
    private readonly CancellationTokenSource lifetime = new();

    public FeedbackWindow(HttpClient client, bool english, string info)
    {
        this.client = client;
        this.english = english;
        this.info = info;
        InitializeComponent();
        SourceInitialized += (_, _) => ThemeManager.ApplyWindowChrome(this, ThemeManager.IsDarkActive);
        Closed += (_, _) =>
        {
            lifetime.Cancel();
            lifetime.Dispose();
        };
        Title = english ? "Send Feedback" : "意见反馈";
        Intro.Text = english ? "Independently built and still improving — bugs happen. Bug reports, lyrics fixes, and feature ideas are very welcome." : "独立开发维护中，难免还有 Bug，欢迎反馈问题、歌词错漏或功能建议。";
        Suggestion.Content = english ? "Issue / Idea" : "问题 / 建议";
        Missing.Content = english ? "Missing lyrics" : "歌词缺失";
        Wrong.Content = english ? "Wrong lyrics" : "歌词错配";
        Praise.Content = english ? "Praise" : "好评鼓励";
        DescriptionLabel.Content = english ? "Description" : "问题描述";
        ContactLabel.Content = english ? "Email or QQ (optional)" : "联系方式（邮箱或 QQ，选填）";
        Consent.Text = english ? "Include version, player, current song & lyrics source (helps us troubleshoot)"
            : "附带版本、播放器及当前歌曲/歌词源信息（帮助更快排查）";
        IncludeInfo.ToolTip = info;
        CopyGroup.Content = english ? "Copy QQ group 1137981671" : "复制 QQ 群 1137981671";
        CancelButton.Content = english ? "Cancel" : "取消";
        Submit.Content = english ? "Submit" : "提交反馈";
    }

    private void OnCopy(object sender, RoutedEventArgs e)
    {
        try
        {
            System.Windows.Clipboard.SetText("1137981671");
            StatusLine.Text = english ? "Group number copied." : "已复制群号";
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            StatusLine.Text = english ? "Clipboard busy. Try again." : "剪贴板忙，请重试";
        }
    }

    private async void OnSubmit(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Description.Text))
        {
            StatusLine.Text = english ? "Please enter a description." : "请填写问题描述";
            Description.Focus();
            return;
        }

        var selected = Types.Children.OfType<System.Windows.Controls.RadioButton>().First(r => r.IsChecked == true);
        using var request = FeedbackSubmission.CreateRequest(Description.Text, Contact.Text, (string)selected.Tag, english,
            UpdateService.CurrentVersion, IncludeInfo.IsChecked == true ? info : "");
        var token = lifetime.Token;
        Submit.IsEnabled = CopyGroup.IsEnabled = Types.IsEnabled = IncludeInfo.IsEnabled = false;
        Description.IsReadOnly = Contact.IsReadOnly = true;
        StatusLine.Text = english ? "Sending…" : "提交中…";
        var succeeded = false;
        try
        {
            using var response = await client.SendAsync(request, token);
            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                StatusLine.Text = english ? "Too many submissions. Please wait a few minutes and try again." : "提交过于频繁，请稍后再试。";
                return;
            }
            response.EnsureSuccessStatusCode();
            succeeded = true;
            StatusLine.Text = english ? "Feedback received. Thank you!" : "已收到反馈，非常感谢！";
            await Task.Delay(1200, token);
            Close();
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            if (token.IsCancellationRequested) return;
            StatusLine.Text = english ? "Please retry or join QQ group 1137981671." : "提交失败，请重试或加入 QQ 群 1137981671。";
        }
        finally
        {
            if (!succeeded && !token.IsCancellationRequested)
            {
                Submit.IsEnabled = CopyGroup.IsEnabled = Types.IsEnabled = IncludeInfo.IsEnabled = true;
                Description.IsReadOnly = Contact.IsReadOnly = false;
            }
        }
    }
}
