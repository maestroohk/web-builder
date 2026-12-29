using WebBuilder.Core.Workspaces;

namespace WebBuilder.Pdf.Model;

/// <summary>A PDF design: page setup, the data it shows, and three zones of blocks.</summary>
public sealed class PdfTemplate : IWorkspaceDocument
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "Untitled document";
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Namespace for the generated C#.</summary>
    public string Namespace { get; set; } = "MyApp.Documents";

    public PageSetup Page { get; set; } = new();
    public DataSource Data { get; set; } = new();

    public List<Block> Header { get; set; } = [];
    public List<Block> Content { get; set; } = [];
    public List<Block> Footer { get; set; } = [];

    public List<Block> Zone(Zone zone) => zone switch
    {
        Model.Zone.Header => Header,
        Model.Zone.Footer => Footer,
        _ => Content,
    };
}

public enum Zone { Header, Content, Footer }

public enum PaperSize { A4, A5, A3, Letter, Legal }

public sealed class PageSetup
{
    public PaperSize Paper { get; set; } = PaperSize.A4;
    public bool Landscape { get; set; }
    public int Margin { get; set; } = 40;
    public int Spacing { get; set; } = 14;
    public string Font { get; set; } = "Lato";
    public int FontSize { get; set; } = 10;
    public string Accent { get; set; } = "#0f766e";
}

/// <summary>The object the document is generated from.</summary>
public sealed class DataSource
{
    /// <summary>Class name of the root object.</summary>
    public string TypeName { get; set; } = "Model";

    /// <summary>Values shown in the preview. Also defines the fields when <see cref="CSharp"/> is empty.</summary>
    public string SampleJson { get; set; } = "{}";

    /// <summary>Your own classes. When set, they define the fields and the export does not repeat them.</summary>
    public string? CSharp { get; set; }

    public bool UsesOwnClasses => !string.IsNullOrWhiteSpace(CSharp);
}
