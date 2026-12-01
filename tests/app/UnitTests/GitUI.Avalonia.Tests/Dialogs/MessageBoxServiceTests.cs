using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Headless.NUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using GitCommands.Settings;
using GitExtensions.Extensibility.UI;
using GitUI.Avalonia.Dialogs;
using GitUI.Avalonia.Platform;

namespace GitUI.AvaloniaTests.Dialogs;

[TestFixture]
public sealed class MessageBoxServiceTests
{
    private const string Text = "Delete the branch?";
    private const string Caption = "Git Extensions";

    private static MessageBoxService Create(DesktopEnvironment environment, string? translation = null, Window? activeWindow = null)
        => new(environment, new MessageBoxTexts(translation), () => activeWindow);

    private static List<string> ButtonCaptions(MessageBoxWindow box)
        => [.. box.GetLogicalDescendants().OfType<Button>().Select(button => (string)button.Content!)];

    [AvaloniaTest]
    public async Task ShowAsync_without_any_window_should_open_a_centred_box_and_wait_for_the_answer()
    {
        MessageBoxService service = Create(new DesktopEnvironment(DesktopPlatform.Linux));
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;

        Task<MessageBoxResult> result = service.ShowAsync(owner: null, Text, Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        Dispatcher.UIThread.RunJobs();

        opened.Should().NotBeNull();
        opened!.IsVisible.Should().BeTrue();
        opened.Owner.Should().BeNull();
        opened.WindowStartupLocation.Should().Be(WindowStartupLocation.CenterScreen);
        result.IsCompleted.Should().BeFalse();

        opened.Choose(MessageBoxResult.No);
        Dispatcher.UIThread.RunJobs();

        (await result).Should().Be(MessageBoxResult.No);
    }

    [AvaloniaTest]
    public async Task ShowAsync_with_an_owner_should_be_modal_to_it()
    {
        Window owner = new();
        owner.Show();
        MessageBoxService service = Create(new DesktopEnvironment(DesktopPlatform.Linux));
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;

        Task<MessageBoxResult> result = service.ShowAsync(owner, Text, Caption, MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
        Dispatcher.UIThread.RunJobs();

        opened!.Owner.Should().BeSameAs(owner);
        opened.Choose(MessageBoxResult.OK);
        Dispatcher.UIThread.RunJobs();
        (await result).Should().Be(MessageBoxResult.OK);
        owner.Close();
    }

    [AvaloniaTest]
    public void ShowAsync_should_lay_out_translated_buttons_in_the_platform_order_with_access_keys_on_Linux()
    {
        MessageBoxService service = Create(new DesktopEnvironment(DesktopPlatform.Linux), "Spanish");
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;

        _ = service.ShowAsync(owner: null, Text, Caption, MessageBoxButtons.OKCancel, MessageBoxIcon.None, isDestructive: true);
        Dispatcher.UIThread.RunJobs();

        ButtonCaptions(opened!).Should().Equal("Cancelar", "Aceptar");
        Button cancel = opened!.GetLogicalDescendants().OfType<Button>().First();
        cancel.IsDefault.Should().BeTrue("a destructive action is never the default");
        cancel.IsCancel.Should().BeTrue();
        opened!.Choose(MessageBoxResult.Cancel);
    }

    [AvaloniaTest]
    public void ShowAsync_on_macOS_should_show_no_access_keys()
    {
        MessageBoxService service = Create(new DesktopEnvironment(DesktopPlatform.MacOS), "German");
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;

        _ = service.ShowAsync(owner: null, Text, Caption, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Error);
        Dispatcher.UIThread.RunJobs();

        ButtonCaptions(opened!).Should().OnlyContain(caption => !caption.Contains('_') || caption.Contains("__"));
        opened!.Layout.Leading.Should().Be(MessageBoxResult.No);
        opened.Choose(MessageBoxResult.Cancel);
    }

    [AvaloniaTest]
    public async Task Closing_the_box_without_a_choice_should_return_None()
    {
        MessageBoxService service = Create(new DesktopEnvironment(DesktopPlatform.Linux));
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;

        Task<MessageBoxResult> result = service.ShowAsync(owner: null, Text, Caption, MessageBoxButtons.YesNo, MessageBoxIcon.None);
        Dispatcher.UIThread.RunJobs();
        opened!.Close();
        Dispatcher.UIThread.RunJobs();

        (await result).Should().Be(MessageBoxResult.None);
    }

    [AvaloniaTest]
    public void The_box_should_be_a_dialog_window_so_KWin_offers_no_minimise()
    {
        MessageBoxService service = Create(new DesktopEnvironment(DesktopPlatform.Linux));
        MessageBoxWindow? opened = null;
        service.Opened += (_, box) => opened = box;

        _ = service.ShowAsync(owner: null, Text, Caption, MessageBoxButtons.OK, MessageBoxIcon.None);
        Dispatcher.UIThread.RunJobs();

        X11Properties.GetNetWmWindowType(opened!).Should().Be(X11NetWmWindowType.Dialog);
        opened!.Choose(MessageBoxResult.OK);
    }
}
