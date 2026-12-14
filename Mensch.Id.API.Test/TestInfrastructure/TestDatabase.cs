using System.IO;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Mensch.Id.API.Test.TestInfrastructure;

public static class TestDatabase
{
    private const string SystemCollectionPrefix = "system.";

    public static void Drop()
    {
        using var mongoClient = CreateClient();
        mongoClient.DropDatabase(MenschIdWebApplicationFactory.DatabaseName);
    }

    public static void DeleteAllDocuments()
    {
        using var mongoClient = CreateClient();
        var database = mongoClient.GetDatabase(MenschIdWebApplicationFactory.DatabaseName);
        var collectionNames = database.ListCollectionNames().ToList();
        foreach (var collectionName in collectionNames)
        {
            if (collectionName.StartsWith(SystemCollectionPrefix))
                continue;
            var collection = database.GetCollection<BsonDocument>(collectionName);
            collection.DeleteMany(FilterDefinition<BsonDocument>.Empty);
        }
    }

    public static string ReadPassword()
    {
        return File.ReadAllText(MenschIdWebApplicationFactory.MongoCredentialFilePath);
    }

    private static MongoClient CreateClient()
    {
        var mongoSettings = new MongoClientSettings
        {
            Server = MongoServerAddress.Parse(MenschIdWebApplicationFactory.MongoServer),
            Credential = MongoCredential.CreateCredential("admin", MenschIdWebApplicationFactory.MongoUser, ReadPassword())
        };
        return new MongoClient(mongoSettings);
    }
}
