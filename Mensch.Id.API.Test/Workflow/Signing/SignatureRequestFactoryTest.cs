using System;
using Mensch.Id.API.Models.Signing;
using Mensch.Id.API.Workflow.Signing;
using NUnit.Framework;

namespace Mensch.Id.API.Test.Workflow.Signing;

public class SignatureRequestFactoryTest
{
    [Test]
    public void RequestIsPendingAndExpiresAfter48Hours()
    {
        var now = new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc);

        var request = SignatureRequestFactory.Create(
            "19900101-ACDEF",
            "  ",
            " Please sign ",
            "",
            " application/pdf ",
            "abc",
            3,
            true,
            now);

        Assert.That(request.State, Is.EqualTo(SignatureRequestState.Pending));
        Assert.That(request.ExpiresAt, Is.EqualTo(now.AddHours(48)));
        Assert.That(request.Description, Is.EqualTo("Please sign"));
        Assert.That(request.SubmitterName, Is.Null);
        Assert.That(request.Filename, Is.Null);
        Assert.That(request.MimeType, Is.EqualTo("application/pdf"));
    }

    [Test]
    public void DataIdCanBeParsed()
    {
        var requestId = Guid.NewGuid();

        var dataId = SignatureRequestFactory.GetDataId(requestId);
        var parsedId = SignatureRequestFactory.ParseDataId(dataId);

        Assert.That(dataId, Does.Match("^[a-zA-Z0-9-_]+$"));
        Assert.That(parsedId, Is.EqualTo(requestId));
        Assert.That(SignatureRequestFactory.ParseDataId("signature-request-invalid"), Is.Null);
        Assert.That(SignatureRequestFactory.ParseDataId("other-file"), Is.Null);
    }

    [Test]
    public void LinksContainRequestId()
    {
        var requestId = Guid.NewGuid();

        var appLink = SignatureRequestFactory.BuildAppLink(requestId);
        var requestLink = SignatureRequestFactory.BuildRequestLink("https://mensch.id/", requestId);

        Assert.That(appLink, Is.EqualTo($"menschid://signature-request/{requestId}"));
        Assert.That(requestLink, Is.EqualTo($"https://mensch.id/signature-requests/{requestId}"));
    }
}
