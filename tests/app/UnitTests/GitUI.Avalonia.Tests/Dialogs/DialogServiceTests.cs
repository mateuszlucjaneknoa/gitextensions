using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.NUnit;
using Avalonia.Input;
using Avalonia.Threading;
using GitCommands.Settings;
using GitExtensions.Extensibility.Translations;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;
using GitUI.Avalonia.Translation;

namespace GitUI.AvaloniaTests.Dialogs;

[TestFixture]
public sealed class DialogServiceTests
{
    private const int DispatcherPasses = 5;
    private static readonly DesktopEnvironment _linux = new(DesktopPlatform.Linux);

    private readonly List<Window> _windows = [];

    [TearDown]
    public void TearDown()
    {
        foreach (Window window in Enumerable.Reverse(_windows))
        {
            window.Close();
        }

        _windows.Clear();
        Translator.GetTranslation(null);
    }

    private static void Pump()
    {
        for (int i = 0; i < DispatcherPasses; i++)
        {
            Dispatcher.UIThread.RunJobs();
        }
    }

    private DialogService Create(string? translation = null)
    {
        DialogService service = new DialogService(new ViewLocalizer(_linux, () => translation), findOwner: () => null, openWindows: () => _windows)
            .Register<SampleViewModel>(() => new SampleDialog());
        service.Opened += (_, window) => _windows.Add(window);
        return service;
    }

    [AvaloniaTest]
    public void CreateView_should_translate_the_view_before_binding_its_view_model()
    {
        SampleViewModel viewModel = new();

        Window view = Create("Spanish").CreateView(viewModel);

        view.DataContext.Should().BeSameAs(viewModel);

        // FormBrowse's "$this.Text" in Spanish.xlf: the view's category decides which entries apply.
        view.Title.Should().Be("Git Extensiones");
    }

    [AvaloniaTest]
    public void CreateView_should_fail_for_a_view_model_without_a_registered_view()
    {
        Action create = () => Create().CreateView(new object());

        create.Should().Throw<InvalidOperationException>().WithMessage("*Object*");
    }

    [AvaloniaTest]
    public void ShowDialog_should_be_modal_to_the_window_of_the_owning_view_model()
    {
        DialogService service = Create();
        SampleViewModel ownerViewModel = new();
        Window owner = new() { DataContext = ownerViewModel };
        owner.Show();
        _windows.Add(owner);

        Task shown = service.ShowDialogAsync(new SampleViewModel(), ownerViewModel);
        Pump();

        Window dialog = _windows.OfType<SampleDialog>().Single();
        dialog.Owner.Should().BeSameAs(owner);
        dialog.WindowStartupLocation.Should().Be(WindowStartupLocation.CenterOwner);
        shown.IsCompleted.Should().BeFalse();

        dialog.Close();
        Pump();
        shown.IsCompleted.Should().BeTrue();
    }

    [AvaloniaTest]
    public void ShowDialog_without_any_window_should_centre_the_dialog_on_the_screen()
    {
        DialogService service = Create();

        Task shown = service.ShowDialogAsync(new SampleViewModel());
        Pump();

        Window dialog = _windows.OfType<SampleDialog>().Single();
        dialog.Owner.Should().BeNull();
        dialog.WindowStartupLocation.Should().Be(WindowStartupLocation.CenterScreen);
        dialog.Close();
        Pump();
        shown.IsCompleted.Should().BeTrue();
    }

    [AvaloniaTest]
    public void Esc_should_close_a_dialog_window()
    {
        DialogService service = Create();
        _ = service.ShowDialogAsync(new SampleViewModel());
        Pump();
        Window dialog = _windows.OfType<SampleDialog>().Single();

        dialog.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Pump();

        dialog.IsVisible.Should().BeFalse();
    }

    [TranslationCategory("FormBrowse")]
    private sealed class SampleViewModel
    {
    }

    [TranslationCategory("FormBrowse")]
    private sealed class SampleDialog : DialogWindow
    {
        public const string EnglishTitle = "Git Extensions";

        public SampleDialog()
            : base(_linux)
        {
            Title = EnglishTitle;
        }
    }
}
