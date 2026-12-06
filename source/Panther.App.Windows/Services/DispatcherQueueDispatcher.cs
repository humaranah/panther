using System;
using Microsoft.UI.Dispatching;
using Panther.Core.Services;

namespace Panther.App.Windows.Services;

/// <summary>Runs actions on the UI thread through the WinUI <see cref="DispatcherQueue"/>.</summary>
public sealed class DispatcherQueueDispatcher(DispatcherQueue queue) : IUiDispatcher
{
    public void Post(Action action)
    {
        if (queue.HasThreadAccess)
        {
            action();
        }
        else
        {
            queue.TryEnqueue(() => action());
        }
    }
}
