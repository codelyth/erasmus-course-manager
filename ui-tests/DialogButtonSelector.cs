namespace Ecm.UiChecks;

// Native message boxes may expose their single OK button under a different
// control ID. Never relax the response mapping for Yes/No confirmations.
internal sealed record DialogButton(IntPtr Handle, int Id, string Caption);

internal static class DialogButtonSelector
{
    public static DialogButton? Resolve(IReadOnlyList<DialogButton> buttons, int response)
    {
        var exact = buttons.FirstOrDefault(button => button.Id == response);
        if (exact is not null) return exact;

        // For an already title/body-matched OK-only dialog, the only actionable
        // button is unambiguous. Captions can be localized, so do not depend on OK/Tamam.
        if (response == NativeDialogsIds.Ok && buttons.Count == 1
            && buttons[0].Id != NativeDialogsIds.Yes && buttons[0].Id != NativeDialogsIds.No)
            return buttons[0];

        return null;
    }
}

// Shared constants keep the portable selector independent of Windows Forms/PInvoke.
internal static class NativeDialogsIds
{
    public const int Ok = 1, Cancel = 2, Yes = 6, No = 7;
}
