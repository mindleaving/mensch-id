using Mensch.Id.API.Test.TestInfrastructure;
using NUnit.Framework;

namespace Mensch.Id.API.Test.Integration;

[SetUpFixture]
public class IntegrationTestDatabaseSetup
{
    [OneTimeSetUp]
    public void DropTestDatabase()
    {
        TestDatabase.Drop();
    }
}
