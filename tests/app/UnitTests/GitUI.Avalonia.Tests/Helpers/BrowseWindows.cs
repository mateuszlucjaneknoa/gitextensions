using Avalonia.Controls;
using Avalonia.Threading;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.CommandsDialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Translation;
using GitUI.CommandsDialogs;
using GitUI.CommandsDialogs.BrowseDialog;
using GitUI.Services;
using NSubstitute;

namespace GitUI.AvaloniaTests.Helpers;

/// <summary>Opens the main window bound to a view model, as <c>AppStartup</c> does: translate, then bind.</summary>
public sealed class BrowseWindows
{
    /// <summary>A sample repository (invented).</summary>
    public static readonly BrowseRepository SampleRepository = new("/tmp/sample-repo", "sample-repo (main) - Git Extensions");

    private const int DispatcherPasses = 5;

    /// <summary>Gets the message boxes the window's view model uses.</summary>
    public IMessageBoxService MessageBoxes { get; } = Substitute.For<IMessageBoxService>();

    /// <summary>Gets the file manager the window's view model uses (fake; opening a folder succeeds unless a test says otherwise).</summary>
    public IFileManager FileManager { get; } = CreateFileManager();

    /// <summary>Gets the dialogs the window's view model uses.</summary>
    public IDialogService Dialogs { get; } = Substitute.For<IDialogService>();

    /// <summary>Gets the settings of the frame.</summary>
    public FakeBrowseSettings Settings { get; } = new();

    /// <summary>Gets the opened window.</summary>
    public FormBrowse? Window { get; private set; }

    /// <summary>Gets the view model of the opened window.</summary>
    public FormBrowseViewModel? ViewModel { get; private set; }

    private static IFileManager CreateFileManager()
    {
        IFileManager fileManager = Substitute.For<IFileManager>();
        fileManager.OpenFolderAsync(Arg.Any<string>()).Returns(Task.FromResult(true));
        return fileManager;
    }

    /// <summary>Pumps the dispatcher a fixed number of passes (no clock).</summary>
    public static void Pump()
    {
        for (int i = 0; i < DispatcherPasses; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    /// <summary>Creates, translates, binds and shows the main window.</summary>
    public FormBrowse Open(DesktopEnvironment environment, BrowseRepository? repository, string? translation = null, bool show = true)
    {
        FormBrowse window = new(environment);
        FormBrowseViewModel viewModel = new(Dialogs, () => throw new InvalidOperationException("No About box here."), MessageBoxes, Settings, repository, FileManager);
        FormBrowse.Localize(window, viewModel, new ViewLocalizer(environment, () => translation));
        window.DataContext = viewModel;
        if (show)
        {
            window.Show();
            Pump();
        }

        Window = window;
        ViewModel = viewModel;
        return window;
    }

    /// <summary>Closes the window, if open.</summary>
    public void Close()
    {
        Window?.Close();
        Window = null;
    }
}
