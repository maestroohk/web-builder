using System.Collections.Concurrent;

namespace WebBuilder.Core.Workspaces;

/// <summary>The user's collection of documents of one kind, backed by a folder.</summary>
public sealed class Workspace<T> where T : class, IWorkspaceDocument
{
    private readonly JsonDocumentStore<T> _store;
    private readonly ConcurrentDictionary<Guid, EditorSession<T>> _sessions;

    public Workspace(JsonDocumentStore<T> store)
    {
        _store = store;
        _sessions = new(store.LoadAll()
            .DistinctBy(document => document.Id)
            .Select(document => KeyValuePair.Create(document.Id, Open(document))));
    }

    public IReadOnlyList<T> Documents =>
        [.. _sessions.Values.Select(session => session.Document).OrderByDescending(document => document.UpdatedAt)];

    public EditorSession<T>? Find(Guid id) => _sessions.GetValueOrDefault(id);

    public T Add(T document)
    {
        document.Id = Guid.NewGuid();
        document.UpdatedAt = DateTimeOffset.UtcNow;
        _store.Save(document);
        _sessions[document.Id] = Open(document);
        return document;
    }

    public T? Duplicate(Guid id)
    {
        if (Find(id) is not { } session) return null;
        var copy = JsonDocumentStore<T>.Deserialize(JsonDocumentStore<T>.Serialize(session.Document));
        copy.Name += " copy";
        return Add(copy);
    }

    public void Delete(Guid id)
    {
        if (_sessions.TryRemove(id, out _)) _store.Delete(id);
    }

    private EditorSession<T> Open(T document) => new(document, _store.Save);
}
