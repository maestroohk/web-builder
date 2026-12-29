using Microsoft.AspNetCore.Components;
using WebBuilder.Core.Workspaces;

namespace WebBuilder.App.Components;

/// <summary>Base for anything that shows a document and must follow edits made elsewhere.</summary>
public abstract class SessionComponent<T> : ComponentBase, IDisposable where T : class, IWorkspaceDocument
{
    private EditorSession<T>? _subscribed;

    [Parameter, EditorRequired] public required EditorSession<T> Session { get; set; }

    protected T Document => Session.Document;

    protected override void OnParametersSet()
    {
        if (ReferenceEquals(_subscribed, Session)) return;
        Unsubscribe();
        _subscribed = Session;
        Session.Changed += Refresh;
    }

    protected virtual void OnSessionChanged() { }

    private void Refresh() => _ = InvokeAsync(() =>
    {
        OnSessionChanged();
        StateHasChanged();
    });

    private void Unsubscribe()
    {
        if (_subscribed is not null) _subscribed.Changed -= Refresh;
    }

    public virtual void Dispose()
    {
        Unsubscribe();
        GC.SuppressFinalize(this);
    }
}
