using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using MelonModManagerGui.Classes;
using MelonModManagerGui.ViewModels;
using MsBox.Avalonia;
using MsBox.Avalonia.Dto;
using MsBox.Avalonia.Enums;

namespace MelonModManagerGui;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private static readonly List<string> FilterFolders = ["Mods", "Plugins", "UserData", "UserLibs"];
    private List<Mod> _allMods = [];
    
    public MainWindow()
    {
        Console.WriteLine("Initializing MelonModManagerGui - Console");
        Console.WriteLine($"Data Path : {SaveManager.DataPath}");
        InitializeComponent();

        _viewModel = new MainWindowViewModel();
        DataContext = _viewModel;

        AppSetup();
    }

    private async void addGameButton_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var topLevel = GetTopLevel(this);

            if (topLevel == null) return;

            var files = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Select Game Folder",
                AllowMultiple = false
            });

            if (files.Count < 1) return;

            if (_viewModel.Games.Any(game => game.Name == files[0].Name))
            {
                Console.WriteLine("Failed to add game : Already added");
                await SendMessageBox("Failed to add game", $"Game \"{files[0].Name}\" already added.", ButtonEnum.Ok);
                return;
            }

            _viewModel.Games.Add(new Game
            {
                Name = $"{files[0].Name}",
                FolderPath = files[0].Path.LocalPath
            });
            SaveManager.SaveGames(_viewModel.Games);
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
        }
    }

    private void gameButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: Game game }) return;
        
        var mlPath = Path.Combine(game.FolderPath, "MelonLoader");
        if (!Path.Exists(mlPath))
        {
            _ = SendMessageBox("Loader warning",
                $"{game.Name} does not have MelonLoader installed, mods will not load.",
                ButtonEnum.Ok);
            return;
        }

        ModLoadingProcedure(game);
    }

    private void addModButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedGame != null)
            AddModProcedure(_viewModel.SelectedGame);
    }

    private async void deleteGameButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedGame == null) return;
        var gameName = _viewModel.SelectedGame.Name;
        
        _viewModel.Games.Remove(_viewModel.SelectedGame);
        ModLoadingProcedure(new Game());
        SaveManager.SaveGames(_viewModel.Games);
        await SendMessageBox("Removed Game", $"{gameName} has been removed.", ButtonEnum.Ok);
    }

    private void SearchMod(string key)
    {
        var selectedGame = _viewModel.SelectedGame;

        if (selectedGame == null) return;
        selectedGame.Mods.Clear();
        foreach (var mod in _allMods)
        {
            if (mod.Name.Contains(key, StringComparison.OrdinalIgnoreCase))
            {
                selectedGame.Mods.Add(mod);
            }
        }
    }

    private async void AddModProcedure(Game game)
    {
        try
        {
            // Get top level from the current control. Alternatively, you can use Window reference instead.
            var topLevel = GetTopLevel(this);

            // Start async operation to open the dialog.
            if (topLevel == null) return;

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Select Mod FIle",
                AllowMultiple = false,
                FileTypeFilter =
                [
                    new FilePickerFileType("Mod Files")
                    {
                        Patterns = ["*.dll", "*.zip"]
                    }
                ]
            });

            if (files.Count < 1) return;

            var file = files[0];

            var extension = Path.GetExtension(file.Name).ToLowerInvariant();

            switch (extension)
            {
                case ".zip":
                    InstallMod(game, file.Path.LocalPath);
                    break;
                case ".dll":
                    var modsPath = Path.Combine(game.FolderPath, "Mods");

                    string dllFName = Path.GetFileName(file.Path.LocalPath);
                    string dirPath = Path.Combine(modsPath, dllFName);

                    File.Move(file.Path.LocalPath, dirPath, overwrite: true);

                    if (File.Exists(dirPath))
                    {
                        Console.WriteLine($"Successfully installed {dllFName}!");
                        await SendMessageBox("Successfully installed mod", $"Installed {dllFName}!", ButtonEnum.Ok);
                    }
                    break;
                default:
                    _ = SendMessageBox("Invalid File", $"\"{extension}\" is not supported.", ButtonEnum.Ok);
                    break;
            }
        }
        catch (Exception e)
        {
            Console.WriteLine(e.ToString());
        }
    }

    private void InstallMod(Game game, string modPath)
    {
        if (!File.Exists(modPath))
        {
            _ = SendMessageBox("Failed to install mod",
                $"\"{modPath}\" could not be found.", ButtonEnum.Ok);
            return;
        }

        try
        {
            Directory.CreateDirectory(game.FolderPath);
            using var archive = ZipFile.OpenRead(modPath);

            foreach (var entry in archive.Entries)
            {
                var parts = entry.FullName.Split(
                    '/',
                    StringSplitOptions.RemoveEmptyEntries
                );
                if (parts.Length == 0)
                    continue;

                string folderName = parts[0];

                if (!FilterFolders.Contains(folderName))
                    continue;

                var destination = Path.GetFullPath(
                    Path.Combine(game.FolderPath, entry.FullName)
                );

                var root = Path.GetFullPath(game.FolderPath)
                               .TrimEnd(Path.DirectorySeparatorChar)
                           + Path.DirectorySeparatorChar;

                if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (entry.FullName.EndsWith('/'))
                {
                    Directory.CreateDirectory(destination);
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    entry.ExtractToFile(destination, overwrite: true);
                }
            }

            _ = SendMessageBox("Successfully installed mod", $"Installed {Path.GetFileNameWithoutExtension(modPath)}!",
                ButtonEnum.Ok);
            ModLoadingProcedure(game);
        }
        catch (Exception e)
        {
            _ = SendMessageBox("Failed to install mod", $"Error: {e.Message}", ButtonEnum.Ok);
        }
    }

    private async void removeModButton_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is not Button { DataContext: Mod mod }) return;
            if (!File.Exists(mod.FilePath)) return;
            var modName = mod.Name;

            var choice = await SendMessageBox("Delete mod", $"Are you sure you want to delete {modName}?",
                ButtonEnum.YesNo);
            if (choice != ButtonResult.Yes)
                return;

            File.Delete(mod.FilePath);

            if (_viewModel.SelectedGame != null)
                ModLoadingProcedure(_viewModel.SelectedGame);
        }
        catch (Exception ex)
        {
            await SendMessageBox("Failed to delete mod", $"Error: {ex.Message}", ButtonEnum.Ok);
        }
    }

    private void toggleModButton_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (sender is not Button { DataContext: Mod mod }) return;
            if (!File.Exists(mod.FilePath)) return;

            var modFilePath = mod.FilePath;
            string newModPath;

            switch (mod.ModEnabled)
            {
                case true:
                    newModPath = modFilePath + ".disabled";
                    File.Move(modFilePath, newModPath);
                    mod.FilePath = newModPath;
                    mod.ModEnabled = false;
                    break;
                case false:
                    newModPath = modFilePath.Replace(".disabled", "");
                    File.Move(modFilePath, newModPath);
                    mod.FilePath = newModPath;
                    mod.ModEnabled = true;
                    break;
            }

            // if (_viewModel.SelectedGame != null) 
            //     ModLoadingProcedure(_viewModel.SelectedGame);
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception);
        }
    }

    private void ModLoadingProcedure(Game game)
    {
        _viewModel.SelectedGame = game;
        _viewModel.SelectedGame.Mods.Clear();

        var modsPath = Path.Combine(game.FolderPath, "Mods");
        if (!Directory.Exists(modsPath))
        {
            Console.WriteLine("Failed to find mods folder");
            _ = SendMessageBox("Failed to load game",
                $"Mods folder for {game.Name} could not be found.", ButtonEnum.Ok);
            _viewModel.Games.Remove(game);
            SaveManager.SaveGames(_viewModel.Games);
            return;
        }

        var modFiles = Directory.GetFiles(modsPath)
            .Where(file =>
                file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ||
                file.EndsWith(".dll.disabled", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        foreach (var mod in modFiles)
        {
            _viewModel.SelectedGame.Mods.Add(new Mod
            {
                Name = Path.GetFileName(mod)
                    .Replace(".dll.disabled", "")
                    .Replace(".dll", ""),
                FilePath = mod,
                ModEnabled = !mod.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase)
            });
        }

        _allMods = _viewModel.SelectedGame.Mods.ToList();
    }

    private void AppSetup()
    {
        var loadedGames = SaveManager.LoadGames();

        foreach (var game in loadedGames)
        {
            _viewModel.Games.Add(game);
        }
    }

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        if (e.DataTransfer.Formats.Contains(DataFormat.File))
        {
            e.DragEffects = DragDropEffects.Copy;
        }
        else
        {
            e.DragEffects = DragDropEffects.None;
        }
    }
    
    private void OnDrop(object? sender, DragEventArgs e)
    {
        if (!e.DataTransfer.Formats.Contains(DataFormat.File)) return;
        
        var files = e.DataTransfer.TryGetFiles();
        if (files == null) return;
            
        var file = files[0];

        var extension = Path.GetExtension(file.Name).ToLowerInvariant();

        switch (extension)
        {
            case ".zip":
                if (_viewModel.SelectedGame != null) 
                    InstallMod(_viewModel.SelectedGame, file.Path.LocalPath);
                break;
            case ".dll":
                if (_viewModel.SelectedGame != null)
                {
                    var modsPath = Path.Combine(_viewModel.SelectedGame.FolderPath, "Mods");

                    var dllFName = Path.GetFileName(file.Path.LocalPath);
                    var dirPath = Path.Combine(modsPath, dllFName);

                    File.Move(file.Path.LocalPath, dirPath, overwrite: true);

                    if (File.Exists(dirPath))
                    {
                        Console.WriteLine($"Successfully installed {dllFName}!");
                        _ = SendMessageBox("Successfully installed mod", $"Installed {dllFName}!", ButtonEnum.Ok);
                    }
                }
                break;
        }
    }

    private static async Task<ButtonResult> SendMessageBox(string title, string message, ButtonEnum buttonEnum)
    {
        try
        {
            var box = MessageBoxManager
                .GetMessageBoxStandard(new MessageBoxStandardParams
                {
                    ContentTitle = title,
                    ContentMessage = message,
                    ButtonDefinitions = buttonEnum,
                    
                    Background = new SolidColorBrush(Colors.SeaGreen),
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    CanResize = false,
                    ShowInCenter = true,
                    Topmost = true
                });

            var result = await box.ShowAsync();
            return result;
        }
        catch (Exception e)
        {
            Console.WriteLine(e.ToString());
        }

        return ButtonResult.None;
    }

    private void LaunchGameButton_OnClickGameButton_OnClick(object? sender, RoutedEventArgs e)
    {
        var selectedGame = _viewModel.SelectedGame;
        if (selectedGame == null) return;

        try
        {
            var exeName = "";
            foreach (var filePath in Directory.GetFiles(selectedGame.FolderPath))
            {
                if (Path.GetFileName(filePath).Contains(selectedGame.Name, StringComparison.OrdinalIgnoreCase))
                {
                    exeName = Path.GetFileName(filePath);
                }
            }
            
            var exePath = Path.Combine(selectedGame.FolderPath, exeName);
            Console.WriteLine($"Launching {exePath}");
            Console.WriteLine(exeName);

            if (!File.Exists(exePath))
            {
                _ = SendMessageBox(
                    "Failed to launch game",
                    $"Failed to find executable for {selectedGame.Name}.",
                    ButtonEnum.Ok
                );
                return;
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                WorkingDirectory = selectedGame.FolderPath,
                UseShellExecute = true
            };
            Process.Start(startInfo);
        }
        catch (Exception ex)
        {
            _ = SendMessageBox(
                "Failed to launch game",
                ex.Message,
                ButtonEnum.Ok
            );
        }
    }

    private void OpenGameButton_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            if (_viewModel.SelectedGame == null) return;
            var startInfo = new ProcessStartInfo
            {
                FileName = _viewModel.SelectedGame.FolderPath,
                UseShellExecute = true
            };
            Process.Start(startInfo);
        }
        catch (Exception exception)
        {
            _ = SendMessageBox(
                "Failed to launch game folder",
                exception.Message,
                ButtonEnum.Ok
            );
        }
    }

    private void ModSearchBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (_viewModel.SelectedGame == null) return;


        if (ModSearchBox.Text == null) return;
        
        if (string.IsNullOrWhiteSpace((ModSearchBox.Text)))
            ModLoadingProcedure(_viewModel.SelectedGame);
        else 
            SearchMod(ModSearchBox.Text);
    }

    private void openMelonLog_OnClick(object? sender, RoutedEventArgs e)
    {
        if (_viewModel.SelectedGame == null) return;
        
        var melonLoaderPath = Path.Combine(_viewModel.SelectedGame.FolderPath, "MelonLoader/Latest.log");
        
        var startInfo = new ProcessStartInfo
        {
            FileName = melonLoaderPath,
            UseShellExecute = true
        };
        Process.Start(startInfo);
    }
}