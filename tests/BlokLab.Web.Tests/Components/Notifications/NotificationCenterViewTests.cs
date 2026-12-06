using BlokLab.Web.Components.Notifications;
using BlokLab.Web.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlokLab.Web.Tests.Components.Notifications;

public sealed class NotificationCenterViewTests : BunitContext
{
    public NotificationCenterViewTests() => Services.AddScoped<NotificationCenter>();

    [Theory]
    [InlineData(NotificationKind.Success, "status", "polite", "notification-success")]
    [InlineData(NotificationKind.Information, "status", "polite", "notification-information")]
    [InlineData(NotificationKind.Error, "alert", "assertive", "notification-error")]
    public void Show_UsesSeverityRoleAndLiveAnnouncement(NotificationKind kind, string role, string live, string cssClass)
    {
        IRenderedComponent<NotificationCenterView> view = Render<NotificationCenterView>();
        NotificationCenter center = Services.GetRequiredService<NotificationCenter>();
        switch (kind)
        {
            case NotificationKind.Success:
                center.ShowSuccess("Wiadomość", TimeSpan.FromSeconds(1));
                break;
            case NotificationKind.Information:
                center.ShowInformation("Wiadomość", TimeSpan.FromSeconds(1));
                break;
            case NotificationKind.Error:
                center.ShowError("Wiadomość", TimeSpan.FromSeconds(1));
                break;
        }

        var alert = view.Find(".notification");
        Assert.Contains(cssClass, alert.ClassList);
        Assert.Equal(role, alert.GetAttribute("role"));
        Assert.Equal(live, alert.GetAttribute("aria-live"));
        Assert.Equal("true", alert.GetAttribute("aria-atomic"));
        Assert.Equal(Ui.NotificationDismiss, alert.QuerySelector("button")!.GetAttribute("aria-label"));
        Assert.Equal("Wiadomość", alert.QuerySelector("span")!.TextContent);
    }

    [Fact]
    public async Task Show_AutomaticallyDismissesAfterTimeout()
    {
        IRenderedComponent<NotificationCenterView> view = Render<NotificationCenterView>();
        NotificationCenter center = Services.GetRequiredService<NotificationCenter>();
        center.ShowSuccess("Gotowe", TimeSpan.FromMilliseconds(100));
        Assert.Single(view.FindAll(".notification"));

        await Task.Delay(500, Xunit.TestContext.Current.CancellationToken);

        Assert.Empty(view.FindAll(".notification"));
    }
}
