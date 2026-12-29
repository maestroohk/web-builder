using WebBuilder.Core.Common;
using WebBuilder.Core.Sites;
using WebBuilder.Core.Workspaces;

namespace WebBuilder.Tests.Common;

public class EditorSessionTests
{
    private readonly List<string> _saved = [];

    private EditorSession<Site> Session() => new(new Site { Name = "One" }, site => _saved.Add(site.Name));

    [Fact]
    public void Undo_and_redo_restore_the_document_and_save_each_step()
    {
        var session = Session();
        session.Apply(site => site.Name = "Two");
        session.Undo();
        Assert.Equal("One", session.Document.Name);
        session.Redo();
        Assert.Equal("Two", session.Document.Name);
        Assert.Equal(["Two", "One", "Two"], _saved);
    }

    [Fact]
    public void An_edit_that_changes_nothing_adds_no_history()
    {
        var session = Session();
        session.Apply(_ => { });
        Assert.False(session.CanUndo);
        Assert.Empty(_saved);
    }

    [Fact]
    public void A_failing_edit_leaves_the_document_unchanged()
    {
        var session = Session();
        Assert.Throws<InvalidOperationException>(() => session.Apply(site =>
        {
            site.Name = "Half done";
            throw new InvalidOperationException();
        }));
        Assert.Equal("One", session.Document.Name);
        Assert.False(session.CanUndo);
    }

    [Fact]
    public void Workspace_reloads_saved_documents_and_skips_damaged_files()
    {
        var folder = Directory.CreateTempSubdirectory("webbuilder-tests-").FullName;
        try
        {
            var added = new Workspace<Site>(new(folder)).Add(new Site { Name = "Kept" });
            File.WriteAllText(Path.Combine(folder, "broken.json"), "{ nope");
            var reloaded = new Workspace<Site>(new(folder));
            Assert.Equal("Kept", Assert.Single(reloaded.Documents).Name);
            Assert.Equal("Kept copy", reloaded.Duplicate(added.Id)!.Name);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}

public class NamingTests
{
    [Theory]
    [InlineData("order lines", "OrderLines")]
    [InlineData("3d scans", "_3dScans")]
    [InlineData("!!", "Item")]
    public void Pascal_makes_identifiers(string text, string expected) => Assert.Equal(expected, Naming.Pascal(text));

    [Theory]
    [InlineData("Items", "Item")]
    [InlineData("Categories", "Category")]
    [InlineData("Addresses", "Address")]
    [InlineData("Address", "AddressItem")]
    [InlineData("Data", "DataItem")]
    public void Singular_names_list_items(string plural, string expected) => Assert.Equal(expected, Naming.Singular(plural));

    [Fact]
    public void Namespace_escapes_keywords_and_drops_junk() =>
        Assert.Equal("Acme.Web.App", Naming.Namespace("acme.web; .app", "X"));
}
