using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Mensch.Id.API.Models;
using NUnit.Framework;

namespace Mensch.Id.API.Tools
{
    public class LocalizationStringSearcher
    {
        private static readonly JsonSerializerOptions TranslationFileSerializerOptions = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        private readonly string FrontendDirectory = Path.Combine(Constants.GetRepositoryPath(), "mensch-id-frontend");

        [Test]
        public void CreateLocalizationIdDictionary()
        {
            
            var localizationOutputFile = Path.Combine(FrontendDirectory, "src", "localComponents", "resources", "translation.en.json");
            var tsFiles = Directory.GetFiles(Path.Combine(FrontendDirectory, "src"), "*.ts?", SearchOption.AllDirectories);
            var existingLocalizations = ReadJsonObject(localizationOutputFile);
            var existingResourceIds = existingLocalizations.Select(x => x.Key);
            var enumResources = GetEnumResourceIds();
            var resourceIds = new List<string>(existingResourceIds.Concat(enumResources.Keys));
            foreach (var tsFile in tsFiles)
            {
                var fileContent = File.ReadAllLines(tsFile);
                foreach (var line in fileContent)
                {
                    var matches = Regex.Matches(line, "resolveText\\([\"'](?<ResourceID>[^\"']+)[\"'](,.+)?\\)");
                    foreach (Match match in matches)
                    {
                        if(!match.Groups["ResourceID"].Success)
                            continue;
                        var resourceId = match.Groups["ResourceID"].Value;
                        resourceIds.Add(resourceId);
                    }
                }
            }

            var resourceDictionary = new JsonObject();
            foreach (var resourceId in resourceIds.Distinct().OrderBy(x => x))
            {
                var existingValue = existingLocalizations[resourceId]?.GetValue<string>();
                if(!string.IsNullOrEmpty(existingValue))
                    resourceDictionary[resourceId] = existingValue;
                else if (enumResources.ContainsKey(resourceId))
                    resourceDictionary[resourceId] = enumResources[resourceId];
                else
                    resourceDictionary[resourceId] = string.Empty;
                Console.WriteLine($"{resourceId}: {resourceDictionary[resourceId]}");
            }

            resourceDictionary = SortDictionary(resourceDictionary);
            File.WriteAllText(localizationOutputFile, resourceDictionary.ToJsonString(TranslationFileSerializerOptions));
        }

        [Test]
        [TestCase("de")]
        public void CreateLocalizationsIdsInSecondaryDictionaries(string language)
        {
            var primaryLanguage = "en";
            var primaryDictionaryFile = Path.Combine(
                FrontendDirectory,
                "src", "localComponents", "resources",
                $"translation.{primaryLanguage}.json");
            var secondaryDictionaryFile = Path.Combine(
                FrontendDirectory,
                "src", "localComponents", "resources",
                $"translation.{language}.json");
            var primaryJsonObject = ReadJsonObject(primaryDictionaryFile);
            var secondaryJsonObject = ReadJsonObject(secondaryDictionaryFile);
            foreach (var resourceId in primaryJsonObject.Select(x => x.Key))
            {
                if(secondaryJsonObject.ContainsKey(resourceId))
                    continue;
                secondaryJsonObject[resourceId] = "";
            }

            secondaryJsonObject = SortDictionary(secondaryJsonObject);
            File.WriteAllText(secondaryDictionaryFile, secondaryJsonObject.ToJsonString(TranslationFileSerializerOptions));
        }

        private static Dictionary<string,string> GetEnumResourceIds()
        {
            var enumResources = Assembly.GetAssembly(typeof(Person)).GetExportedTypes()
                .Where(t => t.Namespace.StartsWith(typeof(Person).Namespace) && t.IsEnum)
                .SelectMany(t => Enum.GetNames(t).Select(x => new
                {
                    ResourceId = $"{t.Name}_{x}",
                    Value = x
                }))
                .ToDictionary(kvp => kvp.ResourceId, kvp => kvp.Value);
            return enumResources;
        }

        private static JsonObject ReadJsonObject(string filePath)
        {
            var json = File.ReadAllText(filePath);
            return JsonNode.Parse(json)!.AsObject();
        }

        private static JsonObject SortDictionary(
            JsonObject jsonObject)
        {
            var sortedProperties = jsonObject
                .OrderBy(x => x.Key)
                .Select(x => KeyValuePair.Create(x.Key, x.Value?.DeepClone()));
            return new JsonObject(sortedProperties);
        }
    }
}