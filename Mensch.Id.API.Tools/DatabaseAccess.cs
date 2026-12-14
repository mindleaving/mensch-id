using System.IO;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Mensch.Id.API.Tools
{
    public abstract class DatabaseAccess
    {
        private const string DatabaseName = "menschid";
        private readonly IMongoDatabase database;

        protected DatabaseAccess()
        {
            var settings = new MongoClientSettings
            {
                Server = new MongoServerAddress("mongodb", 27017),
                Credential = MongoCredential.CreateCredential("admin", "dev", File.ReadAllText("/home/vscode/mongodb-dev-credential.txt"))
            };
            var mongoClient = new MongoClient(settings);
            ConventionRegistry.Register("EnumStringConvetion", new ConventionPack
            {
                new EnumRepresentationConvention(BsonType.String)
            }, type => true);
            database = mongoClient.GetDatabase(DatabaseName);
        }

        protected IMongoCollection<T> GetCollection<T>(string collectionName = null) => database.GetCollection<T>(collectionName ?? typeof(T).Name);

    }
}
