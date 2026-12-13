using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;

namespace MelonModManagerGui.Classes;

public abstract class SaveManager
{
    public static readonly string DataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData) + @"\MelonModManager\";
    // private const string DataFileName = "save.json";
    private const string GamesFileName = "games.json";
    
    // private static readonly string FinalDataPath = Path.Combine(DataPath, DataFileName);

    public static void SaveGames(ObservableCollection<Game> games)
    {
        if (!Directory.Exists(DataPath))
            Directory.CreateDirectory(DataPath);
        
        var dataFile = Path.Combine(DataPath, GamesFileName);
        var json = JsonSerializer.Serialize(games, 
            new JsonSerializerOptions { WriteIndented = true });
        
        File.WriteAllText(dataFile, json);
    }

    public static List<Game> LoadGames()
    {
        if (!Directory.Exists(DataPath))
            return [];
        
        var dataFile = Path.Combine(DataPath, GamesFileName);
        if (!File.Exists(dataFile))
            return [];
        
        var json = File.ReadAllText(dataFile);

        return JsonSerializer.Deserialize<List<Game>>(json) ?? [];
    }
}