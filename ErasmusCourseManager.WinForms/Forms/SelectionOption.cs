namespace ErasmusCourseManager.WinForms.Forms;

internal sealed record SelectionOption(int? Id, string Label)
{
    public override string ToString() => Label;
}
