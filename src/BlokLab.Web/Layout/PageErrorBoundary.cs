using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace BlokLab.Web.Layout;

/// <summary>
/// Catches an error in the page content and shows <see cref="ErrorPanel"/> instead (top bar and footer stay).
/// The retry button is handled here, so only this boundary renders again: when the page still fails, the panel
/// comes back instead of an empty page.
/// </summary>
public sealed class PageErrorBoundary : ErrorBoundary
{
    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (CurrentException is null)
        {
            builder.AddContent(0, ChildContent);
            return;
        }

        builder.OpenComponent<ErrorPanel>(1);
        builder.AddComponentParameter(2, nameof(ErrorPanel.Error), CurrentException);
        builder.AddComponentParameter(3, nameof(ErrorPanel.OnRetry), EventCallback.Factory.Create(this, Recover));
        builder.CloseComponent();
    }
}
