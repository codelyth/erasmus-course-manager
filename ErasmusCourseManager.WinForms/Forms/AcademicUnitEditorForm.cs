using ErasmusCourseManager.WinForms.Services;
using ErasmusCourseManager.WinForms.Styling;

namespace ErasmusCourseManager.WinForms.Forms;

public class AcademicUnitEditorForm : Form
{
    private readonly AppServices _services;
    private readonly bool _department;
    private readonly int? _id;
    private readonly TextBox _code = new();
    private readonly TextBox _name = new();
    private readonly ComboBox _faculty = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    public int? SavedId { get; private set; }

    public AcademicUnitEditorForm(AppServices services, bool department, int? id = null)
    {
        services.Session.RequireAdministrator();
        _services = services;
        _department = department;
        _id = id;
        AppTheme.Apply(this);
        Text = $"{(id.HasValue ? "Edit" : "Add")} {(department ? "Department" : "Faculty")}";
        ClientSize = new Size(560, department ? 430 : 300);
        MinimumSize = new Size(500, department ? 460 : 330);
        var fields = FormLayout.CreateFields();
        if (department)
        {
            FormLayout.AddField(fields, "Faculty", _faculty);
            var addFaculty = FormLayout.CreateButton("Add Faculty", (_, _) =>
            {
                using var dialog = new AcademicUnitEditorForm(_services, false);
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadFaculties(dialog.SavedId);
            });
            fields.Controls.Add(addFaculty);
            LoadFaculties(null);
        }
        FormLayout.AddField(fields, "Code", _code);
        FormLayout.AddField(fields, "Name", _name);
        if (id.HasValue)
        {
            if (department)
            {
                var unit = services.Structure.GetDepartment(id.Value);
                _code.Text = unit.Code;
                _name.Text = unit.Name;
                LoadFaculties(unit.FacultyId);
            }
            else
            {
                var unit = services.Structure.GetFaculty(id.Value);
                _code.Text = unit.Code;
                _name.Text = unit.Name;
            }
        }
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 72, Padding = new Padding(24, 12, 24, 12) };
        var save = FormLayout.CreateButton("Save", SaveUnit);
        var cancel = FormLayout.CreateButton("Cancel", (_, _) => Close());
        cancel.DialogResult = DialogResult.Cancel;
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        Controls.Add(fields);
        Controls.Add(actions);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private void LoadFaculties(int? selected)
    {
        _faculty.Items.Clear();
        foreach (var faculty in _services.Structure.GetFaculties())
            _faculty.Items.Add(new SelectionOption(faculty.Id, $"{faculty.Name} ({faculty.Code})"));
        if (_faculty.Items.Count > 0) _faculty.SelectedIndex = 0;
        for (int i = 0; i < _faculty.Items.Count; i++)
            if (((SelectionOption)_faculty.Items[i]!).Id == selected) _faculty.SelectedIndex = i;
    }

    private void SaveUnit(object? sender, EventArgs e)
    {
        try
        {
            if (_department)
            {
                if (_faculty.SelectedItem is not SelectionOption { Id: int facultyId })
                    throw new InvalidOperationException("Select or add a faculty first.");
                if (_id.HasValue)
                {
                    _services.Structure.UpdateDepartment(_id.Value, facultyId, _code.Text, _name.Text);
                    SavedId = _id;
                }
                else SavedId = _services.Structure.AddDepartment(facultyId, _code.Text, _name.Text);
            }
            else if (_id.HasValue)
            {
                _services.Structure.UpdateFaculty(_id.Value, _code.Text, _name.Text);
                SavedId = _id;
            }
            else SavedId = _services.Structure.AddFaculty(_code.Text, _name.Text);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
