using Mensch.Id.API.Helpers;
using NUnit.Framework;

namespace Mensch.Id.API.Test.Helpers;

public class ViewableContentTypeResolverTest
{
    [Test]
    [TestCase("application/pdf", null, "application/pdf")]
    [TestCase("Text/Plain; charset=utf-8", null, "text/plain")]
    [TestCase(null, "photo.PNG", "image/png")]
    [TestCase(null, "notes.txt", "text/plain")]
    [TestCase("image/jpeg", "document.pdf", "image/jpeg")]
    public void ViewableTypesAreResolved(
        string mimeType,
        string filename,
        string expected)
    {
        var actual = ViewableContentTypeResolver.Resolve(mimeType, filename);

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    [TestCase("image/svg+xml", null)]
    [TestCase("text/html", "page.pdf")]
    [TestCase(null, "contract.docx")]
    [TestCase(null, "no-extension")]
    [TestCase(null, null)]
    public void NonViewableTypesResolveToNull(
        string mimeType,
        string filename)
    {
        var actual = ViewableContentTypeResolver.Resolve(mimeType, filename);

        Assert.That(actual, Is.Null);
    }
}
