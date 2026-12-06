using Panther.Core.Services;

namespace Panther.Core.Tests.Fakes;

internal sealed class ImmediateDispatcher : IUiDispatcher
{
    public void Post(Action action) => action();
}
