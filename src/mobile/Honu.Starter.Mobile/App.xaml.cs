using Honu.Maui.EntityFlow;

namespace Honu.Starter.Mobile;

/// <summary>Shell host: a flyout whose items are EntityFlow lists.</summary>
public partial class App : Application
{
    private readonly IEntityFlowNavigator _navigator;

    public App(IEntityFlowNavigator navigator)
    {
        _navigator = navigator;
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState) => new(new AppShell(_navigator));
}
