using System;
using System.Text.Json.Serialization;
using TypescriptGenerator.Attributes;

namespace Mensch.Id.API.Models.AccessControl
{
    [JsonDerivedType(typeof(AssignerAccount))]
    [JsonDerivedType(typeof(AdminAccount))]
    public abstract class ProfessionalAccount : Account, IAccountWithPassword
    {
        public string Username { get; set; }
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
}
