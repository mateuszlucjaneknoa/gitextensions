using CommunityToolkit.Mvvm.ComponentModel;

namespace GitUI.AskPass;

/// <summary>
///  The askpass prompt (replaces the native <c>GitExtSshAskPass</c> dialog): the prompt from ssh or git, the input
///  when one is needed, and the result once the user answers. The answer is never logged.
/// </summary>
public sealed partial class FormAskPassViewModel : ObservableObject
{
    /// <summary>The window title (English: the native dialog had no translation, D76).</summary>
    public const string Title = "Git Extensions";

    /// <summary>The answer the host-key question's Yes prints: ssh wants it typed.</summary>
    public const string HostKeyYes = "yes";

    /// <summary>Initializes a new instance of the <see cref="FormAskPassViewModel"/> class.</summary>
    public FormAskPassViewModel(AskPassRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        Prompt = request.Prompt;
        Mode = request.Mode;
    }

    /// <summary>Raised when the prompt is answered and the window should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>Gets the prompt text.</summary>
    public string Prompt { get; }

    /// <summary>Gets what the prompt asks for.</summary>
    public AskPassMode Mode { get; }

    /// <summary>Gets a value indicating whether the prompt has an input box.</summary>
    public bool HasInput => Mode is AskPassMode.Secret or AskPassMode.Text;

    /// <summary>Gets a value indicating whether the input is masked (everything but a user name).</summary>
    public bool IsMasked => Mode == AskPassMode.Secret;

    /// <summary>Gets a value indicating whether the prompt asks Yes or No (otherwise OK, with Cancel when there is an input).</summary>
    public bool IsQuestion => Mode is AskPassMode.Confirm or AskPassMode.HostKey;

    /// <summary>Gets or sets the typed answer.</summary>
    [ObservableProperty]
    public partial string Answer { get; set; } = string.Empty;

    /// <summary>Gets the result: <see cref="AskPassResult.Cancelled"/> until the user accepts.</summary>
    public AskPassResult Result { get; private set; } = AskPassResult.Cancelled;

    /// <summary>OK or Yes: the answer for an input, <c>yes</c> for the host-key question, nothing otherwise.</summary>
    public void Accept()
    {
        Result = AskPassResult.Accepted(Mode switch
        {
            AskPassMode.Secret or AskPassMode.Text => Answer,
            AskPassMode.HostKey => HostKeyYes,
            _ => null,
        });
        Answer = string.Empty;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Cancel or No: ssh and git give up.</summary>
    public void Cancel()
    {
        Result = AskPassResult.Cancelled;
        Answer = string.Empty;
        CloseRequested?.Invoke(this, EventArgs.Empty);
    }
}
