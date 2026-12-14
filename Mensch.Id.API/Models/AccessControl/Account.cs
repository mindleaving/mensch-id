using System.Text.Json.Serialization;
using MongoDB.Bson.Serialization.Attributes;

namespace Mensch.Id.API.Models.AccessControl
{
    [BsonKnownTypes(
        typeof(ExternalAccount), 
        typeof(LocalAnonymousAccount), 
        typeof(LocalAccount),
        typeof(AssignerAccount),
        typeof(AdminAccount)
    )]
    [JsonDerivedType(typeof(ExternalAccount))]
    [JsonDerivedType(typeof(LocalAnonymousAccount))]
    [JsonDerivedType(typeof(LocalAccount))]
    [JsonDerivedType(typeof(AssignerAccount))]
    [JsonDerivedType(typeof(AdminAccount))]
    public abstract class Account : IId
    {
        public string Id { get; set; }
        public abstract AccountType AccountType { get; }
        public Language PreferedLanguage { get; set; } = Language.en;
    }

    [JsonDerivedType(typeof(ExternalAccount))]
    [JsonDerivedType(typeof(LocalAnonymousAccount))]
    [JsonDerivedType(typeof(LocalAccount))]
    public abstract class PersonAccount : Account
    {
        public string PersonId { get; set; }
    }
}
