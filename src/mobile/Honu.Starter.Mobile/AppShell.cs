using Honu.Maui.EntityFlow;

namespace Honu.Starter.Mobile;

/// <summary>
/// A flyout item per entity with screens (Pages/AppScreens.g.cs), each rooted in its EntityFlow list. Detail, edit and
/// select pages are pushed onto the item's Shell stack. A new entity in the model appears here after scripts/generate.sh.
/// </summary>
public sealed class AppShell : Shell
{
    public AppShell(IEntityFlowNavigator navigator)
    {
        FlyoutBehavior = FlyoutBehavior.Flyout;

        foreach (var screen in AppScreens.All)
        {
            Items.Add(new ShellContent
            {
                Title = screen.Title,
                Route = screen.Route,
                ContentTemplate = new DataTemplate(() => screen.CreateListPage(navigator)),
            });
        }
    }
}
