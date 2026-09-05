using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;

namespace ShindenScraper;

public record AppState
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AnimeType
    {
        TV,
        Movie,
        OVA,
        ONA,
        Special,
    };
    
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum Column
    {
        AnimeType,
        Title,
        Status,
        EmmisionDate,
        Genres,
        TargetGroups,
        ShindenUrl,
        OgladajAnimeUrl,
    };

    public Dictionary<AnimeType, bool>? TypeStates { get; init; }
    public Dictionary<Column, bool>? ColumnStates { get; init; }
    public Dictionary<Column, int>? ColumnDisplayIndices { get; init; }

    private static string GetAppFilePath()
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ShindenScraper");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "appstate.json");
    }

    public void Save()
    {
        try
        {
            var path = GetAppFilePath();
            var options = new JsonSerializerOptions
            { 
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            };
            var bytes = JsonSerializer.SerializeToUtf8Bytes(this, options);
            File.WriteAllBytes(path, bytes);
        }
        catch (Exception e)
        {
            File.AppendAllText("log.txt", e.Message);
        }
    }

    public static AppState? Load()
    {
        var path = GetAppFilePath();
        if (!File.Exists(path))
            return null;

        try
        {
            var bytes = File.ReadAllBytes(path);
            var state = JsonSerializer.Deserialize<AppState>(bytes);
            return state;
        }
        catch (Exception e)
        {
            File.AppendAllText("log.txt", e.Message);
            return null;
        }
    }
}
