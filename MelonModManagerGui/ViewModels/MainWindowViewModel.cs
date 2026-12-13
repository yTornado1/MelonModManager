using System.Collections.ObjectModel;
using MelonModManagerGui.Classes;

namespace MelonModManagerGui;

public class MainWindowViewModel
{
    public ObservableCollection<Game> Games { get; } = new()
    {
        new Game { Name = "Minecraft" },
        new Game { Name = "Terraria" },
        new Game { Name = "Stardew Valley" }
    };
}