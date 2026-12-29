# WebBuilder

A local, visual builder written in Blazor. Design on a live canvas, then take clean, componentised code into your own repository.

- **Websites** → Blazor components with typed C# content, or a Next.js app-router site.
- **PDF documents** → coming in the next milestone.

## Run it

```powershell
dotnet run --project src/WebBuilder.App
```

Open http://localhost:5231. You need the .NET 10 SDK. Node is not required.

## Tests

```powershell
dotnet test
```

The suite builds an exported Blazor project. To build the exported Next.js project as well (needs Node 20+), run the tests first, then:

```powershell
powershell -ExecutionPolicy Bypass -File tools/verify-next.ps1
```
