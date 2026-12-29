using WebBuilder.App.Pdfs;
using WebBuilder.Pdf.Model;

namespace WebBuilder.Tests.Pdf;

public class PreviewServiceTests
{
    [Fact]
    public void Pages_stay_available_after_a_newer_render()
    {
        var previews = new PreviewService();
        var template = PdfTemplates.All[0].Create();
        template.Id = Guid.NewGuid();

        var first = previews.Render(template);
        var second = previews.Render(template);

        Assert.NotNull(previews.Page(template.Id, first.Version, 0));
        Assert.NotNull(previews.Page(template.Id, second.Version, 0));
        Assert.Null(previews.Page(Guid.NewGuid(), second.Version, 0));
    }
}
