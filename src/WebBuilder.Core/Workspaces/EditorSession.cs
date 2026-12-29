namespace WebBuilder.Core.Workspaces;

/// <summary>
/// One open document. <see cref="Apply"/> is the only way to change it, so undo, saving and
/// change notifications behave the same for sites and PDF templates.
/// </summary>
public sealed class EditorSession<T> where T : class, IWorkspaceDocument
{
    private const int HistoryLimit = 100;

    private readonly Lock _gate = new();
    private readonly Action<T> _save;
    private readonly LinkedList<string> _undo = [];
    private readonly Stack<string> _redo = [];

    public EditorSession(T document, Action<T> save)
    {
        Document = document;
        _save = save;
    }

    public T Document { get; private set; }

    /// <summary>What the user has selected; shared by every view of this document.</summary>
    public string? Selection { get; private set; }

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    /// <summary>Raised after the document or the selection changes, possibly from another circuit.</summary>
    public event Action? Changed;

    public void Select(string? selection)
    {
        if (Selection == selection) return;
        Selection = selection;
        Changed?.Invoke();
    }

    /// <summary>Runs an edit. If it throws or changes nothing, the document and history are left as they were.</summary>
    public void Apply(Action<T> edit)
    {
        lock (_gate)
        {
            var before = JsonDocumentStore<T>.Serialize(Document);
            try
            {
                edit(Document);
            }
            catch
            {
                Document = JsonDocumentStore<T>.Deserialize(before);
                throw;
            }

            if (JsonDocumentStore<T>.Serialize(Document) == before) return;

            _undo.AddLast(before);
            if (_undo.Count > HistoryLimit) _undo.RemoveFirst();
            _redo.Clear();
            Commit();
        }

        Changed?.Invoke();
    }

    public void Undo() => Step(
        () => CanUndo,
        () => { var state = _undo.Last!.Value; _undo.RemoveLast(); return state; },
        current => _redo.Push(current));

    public void Redo() => Step(() => CanRedo, _redo.Pop, current => _undo.AddLast(current));

    private void Step(Func<bool> available, Func<string> take, Action<string> keep)
    {
        lock (_gate)
        {
            if (!available()) return;
            var target = take();
            keep(JsonDocumentStore<T>.Serialize(Document));
            Document = JsonDocumentStore<T>.Deserialize(target);
            Commit();
        }

        Changed?.Invoke();
    }

    private void Commit()
    {
        Document.UpdatedAt = DateTimeOffset.UtcNow;
        _save(Document);
    }
}
