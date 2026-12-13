using System.Collections.ObjectModel;
using System.Text.Json.Serialization;

namespace MelonModManagerGui.Classes;

public class Game
{
    public string Name { get; set; } = "";
    public string FolderPath { get; set; } = "";

    [JsonIgnore]
    public ObservableCollection<Mod> Mods { get; set; } = [];
}