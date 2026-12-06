namespace Panther.Core.Services;

/// <summary>
/// Marshals work to the UI thread, so ViewModels can react to events raised from audio threads
/// without depending on a UI framework.
/// </summary>
public interface IUiDispatcher
{
    void Post(Action action);
}
