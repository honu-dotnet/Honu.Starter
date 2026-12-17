using System.ComponentModel.DataAnnotations;
using Honu.Maui.EntityFlow;

namespace Honu.Starter.Mobile;

/// <summary>Shows EntityFlow errors (validation, loading, saving) as an alert.</summary>
public sealed class AppErrorHandler : IEntityFlowErrorHandler
{
    public async ValueTask HandleAsync(Exception exception, Page? page)
    {
        page ??= Application.Current?.Windows.FirstOrDefault()?.Page;

        if (page is null)
        {
            return;
        }

        var title = exception is ValidationException ? "Cannot save" : "Error";
        await page.DisplayAlertAsync(title, exception.Message, "OK").ConfigureAwait(true);
    }
}
