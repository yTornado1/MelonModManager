using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MelonModManagerGui.Classes;

namespace MelonModManagerGui.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    public ObservableCollection<Game> Games { get; set; } = new();

    [ObservableProperty]
    public partial Game? SelectedGame { get; set; }
}