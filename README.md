# WebBuilder

A local, visual builder written in Blazor. Design on a live canvas, then take clean, componentised code into your own repository.

- **Websites** → Blazor components with typed C# content, or a Next.js app-router site.
- **PDF documents** → organised C# for [QuestPDF](https://www.questpdf.com), designed against your own object.

## Run it

```powershell
dotnet run --project src/WebBuilder.App
```

Open http://localhost:5231. You need the .NET 10 SDK. Node is not required.

Projects are saved as JSON in `src/WebBuilder.App/App_Data`. Set `DataFolder` in the configuration to keep them elsewhere.

## Websites

1. Pick a starter, then click any text on the page to edit it in place.
2. Change colours, fonts and corners under **Look**, and a section's items and links under **Section**.
3. Open **Code**, choose Blazor or Next.js, and copy single files or download the zip.

The exported components and the canvas are printed from the same description, so they match.

## PDF documents

Connect the object the document is made from, in one of three ways:

| Way | Use it when |
| --- | --- |
| JSON | You have a sample response or record. Classes are generated for you. |
| C# classes | You already have the types. The generated code uses yours. They are read, never run. |
| Live | Your app is running. Post the object and the preview changes at once. |

For the live connection, copy the snippet from the **Data** tab. It looks like this:

```csharp
using var http = new HttpClient();
await http.PostAsJsonAsync("http://localhost:5231/api/documents/<id>/data", invoice);
```

Then click fields to place them, or press **Draft a layout from these fields**. Click a block on the page to change it. Text can mix words and fields, with standard .NET formats: `Due {DueOn:d MMM yyyy}`.

The preview is the real thing: it compiles the generated code and shows what QuestPDF draws.

### Using the generated code

```
Documents/
  InvoiceDocument.cs          one method per part of the page
  Models/Invoice.cs           only when the data came from JSON
  Shared/DocumentTheme.cs     colours and text styles
  Shared/DocumentElements.cs  building blocks shared by documents
```

```csharp
QuestPDF.Settings.License = LicenseType.Community;
new InvoiceDocument(invoice).GeneratePdf("invoice.pdf");
```

Copy the folder into your project and run `dotnet add package QuestPDF`. Tick **Include runnable project** to get a console app that writes the PDF.

### Licence, and other libraries

QuestPDF's Community licence is free for organisations under $1M in yearly revenue; larger ones need a paid licence. If it does not suit you:

| Library | Good for | Watch out for |
| --- | --- | --- |
| PDFsharp + MigraDoc | MIT licence, simple documents | Less precise layout, more manual work |
| HTML printed by a browser (Playwright) | Reusing web pages as PDFs | Your server must run a browser |
| iText | Forms, signatures, PDF/A | AGPL or a commercial licence |

## Code layout

```
src/WebBuilder.Core   sites: model, section catalogue, Blazor and Next.js exporters
src/WebBuilder.Pdf    documents: data readers, block model, C# generator, preview
src/WebBuilder.App    the Blazor editor for both
tests/                unit tests, plus builds of the exported projects
```

To add a website section, add one entry to `SectionCatalog`. It appears in the editor and in both exports. After using new Tailwind classes, run `npm install` once and then `npm run css`.

## Tests

```powershell
dotnet test
```

The suite builds the exported Blazor project and runs the exported PDF projects. To build the exported Next.js project as well (needs Node 20+), run the tests first, then:

```powershell
powershell -ExecutionPolicy Bypass -File tools/verify-next.ps1
```
