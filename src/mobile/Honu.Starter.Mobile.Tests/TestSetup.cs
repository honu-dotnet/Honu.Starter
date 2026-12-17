using System.Runtime.CompilerServices;
using Microsoft.Maui.Dispatching;

namespace Honu.Starter.Mobile.Tests;

/// <summary>Outside a running app MAUI has no dispatcher; this one runs everything inline.</summary>
internal static class TestSetup
{
    [ModuleInitializer]
    internal static void Initialize() => DispatcherProvider.SetCurrent(new InlineDispatcherProvider());

    private sealed class InlineDispatcherProvider : IDispatcherProvider
    {
        private readonly InlineDispatcher _dispatcher = new();

        public IDispatcher? GetForCurrentThread() => _dispatcher;
    }

    private sealed class InlineDispatcher : IDispatcher
    {
        public bool IsDispatchRequired => false;

        public bool Dispatch(Action action)
        {
            action();
            return true;
        }

        public bool DispatchDelayed(TimeSpan delay, Action action)
        {
            action();
            return true;
        }

        public IDispatcherTimer CreateTimer() => throw new NotSupportedException();
    }
}
