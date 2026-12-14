using System;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;
using TypescriptGenerator.Attributes;

namespace Mensch.Id.API.Models.AccessControl;

[BsonIgnoreExtraElements]
public class LocalAnonymousAccount : PersonAccount, IAccountWithPassword
{
    public override AccountType AccountType => AccountType.LocalAnonymous;
    [JsonIgnore]
    [TypescriptIsOptional]
    public string PasswordHash { get; set; }
    [JsonIgnore]
    [TypescriptIsOptional]
    public int FailedLoginAttempts { get; set; }
    [JsonIgnore]
    [TypescriptIsOptional]
    public DateTime? LockoutEnd { get; set; }
}
