using CommunityToolkit.Mvvm.ComponentModel;

namespace MelonModManagerGui.Classes;

public partial class Mod : ObservableObject
{
    public string Name { get; set; } = "";
    public string FilePath { get; set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ModState))]
    [NotifyPropertyChangedFor(nameof(ModColor))]
    public partial bool ModEnabled { get; set; } = true;

    public string ModState => ModEnabled ? "Disable" : "Enable";
    public string ModColor => ModEnabled ? "#B685F6" : "#277A50";
}