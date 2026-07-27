using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using AutoIME.Models;

namespace AutoIME.Services;

public sealed class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public string ConfigDirectory { get; }
    public string ConfigPath { get; }

    public ConfigStore()
    {
        ConfigDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "AutoIME");
        ConfigPath = Path.Combine(ConfigDirectory, "config.json");
    }

    public AppConfig Load()
    {
        try
        {
            if (!File.Exists(ConfigPath))
                return CreateDefault();

            var json = File.ReadAllText(ConfigPath);
            var config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions);
            if (config is null)
                return CreateDefault();

            Normalize(config);
            return config;
        }
        catch
        {
            return CreateDefault();
        }
    }

    public void Save(AppConfig config)
    {
        Directory.CreateDirectory(ConfigDirectory);
        Normalize(config);
        var json = JsonSerializer.Serialize(config, JsonOptions);
        File.WriteAllText(ConfigPath, json);
    }

    private static AppConfig CreateDefault()
    {
        return new AppConfig
        {
            FallbackMode = FallbackMode.DoNothing,
            Rules = []
        };
    }

    private static void Normalize(AppConfig config)
    {
        config.Rules ??= [];
        if (string.IsNullOrWhiteSpace(config.AccentColor))
            config.AccentColor = AccentService.DefaultAccentName;
        foreach (var rule in config.Rules)
        {
            if (rule.Id == Guid.Empty)
                rule.Id = Guid.NewGuid();
            if (string.IsNullOrWhiteSpace(rule.Name))
                rule.Name = "Unnamed Rule";
            rule.Match ??= new RuleMatch();
            rule.Ime ??= new ImeTarget();
        }

        // Keep priorities unique-ish by list order if all zero.
        if (config.Rules.Count > 0 && config.Rules.All(r => r.Priority == 0))
        {
            for (var i = 0; i < config.Rules.Count; i++)
                config.Rules[i].Priority = (config.Rules.Count - i) * 10;
        }
    }
}
