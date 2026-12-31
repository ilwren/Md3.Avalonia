namespace Md3.Avalonia.Controls;

/// <summary>Controls when a password shown by <see cref="MdTextBox"/> is masked again.</summary>
public enum MdPasswordRevealMode
{
    /// <summary>Show until the field loses focus or the user presses outside it.</summary>
    Temporary,

    /// <summary>Keep showing until the reveal action is clicked again or password mode is disabled.</summary>
    Persistent
}
