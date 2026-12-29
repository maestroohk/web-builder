using Microsoft.JSInterop;

namespace WebBuilder.App;

/// <summary>Loads a script module once and ignores calls made after the browser has gone.</summary>
public sealed class StudioScript(IJSRuntime js, string path) : IAsyncDisposable
{
    private readonly Lazy<Task<IJSObjectReference>> _module =
        new(() => js.InvokeAsync<IJSObjectReference>("import", path).AsTask());

    public async Task Call(string function, params object?[] arguments)
    {
        try { await (await _module.Value).InvokeVoidAsync(function, arguments); }
        catch (JSDisconnectedException) { }
    }

    public async ValueTask DisposeAsync()
    {
        if (!_module.IsValueCreated) return;
        try { await (await _module.Value).DisposeAsync(); }
        catch (JSDisconnectedException) { }
    }
}
