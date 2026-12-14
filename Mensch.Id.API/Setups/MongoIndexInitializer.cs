using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Mensch.Id.API.Models;
using Mensch.Id.API.Models.AccessControl;
using Mensch.Id.API.Models.ExternalServices;
using Mensch.Id.API.Models.Signing;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Mensch.Id.API.Setups;

public class MongoIndexInitializer : IHostedService
{
    public static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);
    public const string ChallengeExpiryIndexName = "ChallengeExpiry";
    public const string ServiceChallengeExpiryIndexName = "ServiceChallengeExpiry";
    public const string WebSessionExpiryIndexName = "WebSessionExpiry";
    public const string UniqueEmailIndexName = "UniqueEmail";
    public const string SignatureRequestExpiryIndexName = "SignatureRequestExpiry";
    public const string UniqueActiveSigningKeyIndexName = "UniqueActiveSigningKey";
    public static readonly TimeSpan SignatureRequestRetentionAfterExpiry = TimeSpan.FromDays(7);
    public static readonly TimeSpan ServiceChallengeRetentionAfterExpiry = TimeSpan.FromHours(1);
    private readonly IMongoDatabase database;
    private readonly ILogger<MongoIndexInitializer> logger;

    public MongoIndexInitializer(
        IMongoDatabase database,
        ILogger<MongoIndexInitializer> logger)
    {
        this.database = database;
        this.logger = logger;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await EnsureChallengeExpiryIndex(cancellationToken);
            await EnsureServiceChallengeExpiryIndex(cancellationToken);
            await EnsureWebSessionExpiryIndex(cancellationToken);
            await EnsureSignatureRequestExpiryIndex(cancellationToken);
        }
        catch (MongoException exception)
        {
            logger.LogError(exception, "Could not create the expiry index for challenges. Challenges will not expire automatically");
        }
        try
        {
            await EnsureUniqueEmailIndex(cancellationToken);
        }
        catch (MongoException exception)
        {
            logger.LogError(exception, "Could not create the unique index on account e-mails. Check for duplicate e-mail addresses");
        }
        try
        {
            await EnsureUniqueActiveSigningKeyIndex(cancellationToken);
        }
        catch (MongoException exception)
        {
            logger.LogError(exception, "Could not create the unique index on active signing keys. Check for persons with multiple active keys");
        }
    }

    private async Task EnsureSignatureRequestExpiryIndex(CancellationToken cancellationToken)
    {
        var collection = database.GetCollection<SignatureRequest>(nameof(SignatureRequest));
        var indexKeys = Builders<SignatureRequest>.IndexKeys.Ascending(x => x.ExpiresAt);
        var indexOptions = new CreateIndexOptions
        {
            Name = SignatureRequestExpiryIndexName,
            ExpireAfter = SignatureRequestRetentionAfterExpiry
        };
        var indexModel = new CreateIndexModel<SignatureRequest>(indexKeys, indexOptions);
        await collection.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    private async Task EnsureUniqueActiveSigningKeyIndex(CancellationToken cancellationToken)
    {
        var collection = database.GetCollection<BsonDocument>(nameof(SigningKey));
        var indexKeys = Builders<BsonDocument>.IndexKeys.Ascending(nameof(SigningKey.PersonId));
        var partialFilter = new BsonDocument(nameof(SigningKey.Status), SigningKeyStatus.Active.ToString());
        var indexOptions = new CreateIndexOptions<BsonDocument>
        {
            Name = UniqueActiveSigningKeyIndexName,
            Unique = true,
            PartialFilterExpression = partialFilter
        };
        var indexModel = new CreateIndexModel<BsonDocument>(indexKeys, indexOptions);
        await collection.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    private async Task EnsureUniqueEmailIndex(CancellationToken cancellationToken)
    {
        var collection = database.GetCollection<BsonDocument>(nameof(Account));
        var emailField = nameof(LocalAccount.Email);
        var indexKeys = Builders<BsonDocument>.IndexKeys.Ascending(emailField);
        var partialFilter = new BsonDocument(emailField, new BsonDocument("$type", "string"));
        var indexOptions = new CreateIndexOptions<BsonDocument>
        {
            Name = UniqueEmailIndexName,
            Unique = true,
            Collation = Storage.AccountStore.EmailCollation,
            PartialFilterExpression = partialFilter
        };
        var indexModel = new CreateIndexModel<BsonDocument>(indexKeys, indexOptions);
        await collection.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    private async Task EnsureChallengeExpiryIndex(CancellationToken cancellationToken)
    {
        var collection = database.GetCollection<MenschIdChallenge>(nameof(MenschIdChallenge));
        var timestampField = nameof(MenschIdChallenge.CreatedTimestamp);
        using var cursor = await collection.Indexes.ListAsync(cancellationToken);
        var indexes = await cursor.ToListAsync(cancellationToken);
        var existingIndex = indexes.FirstOrDefault(x => IsSingleFieldIndexOn(x, timestampField));
        if (existingIndex != null)
        {
            if (HasExpectedExpiry(existingIndex))
                return;
            var existingIndexName = existingIndex["name"].AsString;
            logger.LogInformation("Replacing index {IndexName} on challenges to set an expiry of {Lifetime}", existingIndexName, ChallengeLifetime);
            await collection.Indexes.DropOneAsync(existingIndexName, cancellationToken);
        }
        var indexKeys = Builders<MenschIdChallenge>.IndexKeys.Ascending(x => x.CreatedTimestamp);
        var indexOptions = new CreateIndexOptions
        {
            Name = ChallengeExpiryIndexName,
            ExpireAfter = ChallengeLifetime
        };
        var indexModel = new CreateIndexModel<MenschIdChallenge>(indexKeys, indexOptions);
        await collection.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    private async Task EnsureServiceChallengeExpiryIndex(CancellationToken cancellationToken)
    {
        var collection = database.GetCollection<ServiceChallenge>(nameof(ServiceChallenge));
        var indexKeys = Builders<ServiceChallenge>.IndexKeys.Ascending(x => x.ExpiresAt);
        var indexOptions = new CreateIndexOptions
        {
            Name = ServiceChallengeExpiryIndexName,
            ExpireAfter = ServiceChallengeRetentionAfterExpiry
        };
        var indexModel = new CreateIndexModel<ServiceChallenge>(indexKeys, indexOptions);
        await collection.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    private async Task EnsureWebSessionExpiryIndex(CancellationToken cancellationToken)
    {
        var collection = database.GetCollection<WebSession>(nameof(WebSession));
        var indexKeys = Builders<WebSession>.IndexKeys.Ascending(x => x.ExpiresAt);
        var indexOptions = new CreateIndexOptions
        {
            Name = WebSessionExpiryIndexName,
            ExpireAfter = TimeSpan.Zero
        };
        var indexModel = new CreateIndexModel<WebSession>(indexKeys, indexOptions);
        await collection.Indexes.CreateOneAsync(indexModel, cancellationToken: cancellationToken);
    }

    private static bool IsSingleFieldIndexOn(
        BsonDocument index,
        string fieldName)
    {
        var keys = index.GetValue("key", new BsonDocument()).AsBsonDocument;
        return keys.ElementCount == 1 && keys.Names.Single() == fieldName;
    }

    private static bool HasExpectedExpiry(BsonDocument index)
    {
        var expiry = index.GetValue("expireAfterSeconds", BsonNull.Value);
        return expiry.IsNumeric && Math.Abs(expiry.ToDouble() - ChallengeLifetime.TotalSeconds) < 0.5;
    }
}
