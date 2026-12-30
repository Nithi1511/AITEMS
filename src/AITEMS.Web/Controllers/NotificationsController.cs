using AITEMS.Application.Abstractions;
using AITEMS.Application.Notifications;
using AITEMS.Domain.Enums;
using AITEMS.Web.Models.Dashboard;
using AITEMS.Web.Security;
using Microsoft.AspNetCore.Mvc;

namespace AITEMS.Web.Controllers;

/// <summary>The notification bell: its contents, opening a message, and the full list.</summary>
public class NotificationsController(INotificationService notifications, IClock clock, ICurrentUser currentUser, LiveNotifications live) : Controller
{
    /// <summary>How many messages the bell's dropdown shows.</summary>
    public const int BellSize = 6;

    /// <summary>The route the bell polls. It must not keep an idle session alive (see EmployeeCookieEvents).</summary>
    public const string SummaryPath = "/Notifications/Summary";

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await notifications.ListAsync(100, cancellationToken));

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Summary(CancellationToken cancellationToken)
    {
        var summary = await notifications.SummaryAsync(BellSize, cancellationToken);
        var now = clock.Now;
        return Json(new
        {
            unread = summary.UnreadCount,
            items = summary.Latest.Select(n => new
            {
                message = n.Message,
                time = TimeText.Ago(n.CreatedAt, now),
                isRead = n.IsRead,
                url = Url.Action(nameof(Open), new { id = n.Id }),
            }),
        });
    }

    /// <summary>The route of the live stream. Like the bell's check, it must not keep an idle session alive.</summary>
    public const string StreamPath = "/Notifications/Stream";

    /// <summary>How often an idle stream sends a blank line, so proxies and tunnels do not close it.</summary>
    private static readonly TimeSpan KeepAlive = TimeSpan.FromSeconds(20);

    /// <summary>
    /// A connection the browser keeps open (server-sent events). A line is written the moment a notification
    /// is saved for the signed-in employee; the browser then asks <see cref="Summary"/> for the details.
    /// </summary>
    [HttpGet]
    public async Task Stream(CancellationToken cancellationToken)
    {
        if (currentUser.EmployeeId is not { } employeeId)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Accel-Buffering"] = "no"; // ask proxies not to hold the lines back

        using var subscription = live.Subscribe(employeeId);
        try
        {
            await Response.WriteAsync(": connected\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);

            while (!cancellationToken.IsCancellationRequested)
            {
                using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                wait.CancelAfter(KeepAlive);
                string line;
                try
                {
                    await subscription.Signals.ReadAsync(wait.Token);
                    line = "event: notification\ndata: new\n\n";
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    line = ": keep-alive\n\n";
                }

                await Response.WriteAsync(line, cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // The browser closed the page: nothing to do.
        }
    }

    /// <summary>Marks the message as read and goes to the screen it is about.</summary>
    [HttpGet]
    public async Task<IActionResult> Open(Guid id, CancellationToken cancellationToken)
    {
        var target = await notifications.OpenAsync(id, cancellationToken);
        var isLeave = target.Kind == NotificationKind.LeaveRequest;
        if (target.OwnRequest) return RedirectToAction("Index", isLeave ? "Leave" : "Permission");

        // A request the reader approves: straight to the pending list, or to all statuses once it has been decided.
        return RedirectToAction("Index", isLeave ? "LeaveApprovals" : "PermissionApprovals", target.Pending ? null : new { status = "All" });
    }

    [HttpPost]
    public async Task<IActionResult> MarkAllRead(string? returnUrl, CancellationToken cancellationToken)
    {
        await notifications.MarkAllReadAsync(cancellationToken);
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : RedirectToAction(nameof(Index));
    }
}
