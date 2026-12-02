namespace GitUI.AskPass;

/// <summary>What the askpass prompt asks for (OpenSSH <c>SSH_ASKPASS_PROMPT</c>, git <c>GIT_ASKPASS</c>).</summary>
public enum AskPassMode
{
    /// <summary>A passphrase, password or code: masked input (<c>SSH_ASKPASS_PROMPT</c> unset).</summary>
    Secret,

    /// <summary>A user name: visible input (git's <c>Username for '…': </c>).</summary>
    Text,

    /// <summary>A Yes/No question (<c>SSH_ASKPASS_PROMPT=confirm</c>, for example <c>ssh-add -c</c>): exit 0 is yes, nothing is printed.</summary>
    Confirm,

    /// <summary>ssh's unknown-host-key question, sent as a text prompt: Yes prints <c>yes</c>.</summary>
    HostKey,

    /// <summary>A notice only (<c>SSH_ASKPASS_PROMPT=none</c>, for example a security-key touch), which ssh ends itself.</summary>
    Notice,
}
