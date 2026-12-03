using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;
using ErasmusCourseManager.WinForms.Styling;

namespace ErasmusCourseManager.WinForms.Forms;

public class CourseEditorForm : Form
{
    private readonly AppServices _services;
    private readonly Course? _existing;
    private readonly DepartmentPicker _departments;
    private readonly TextBox _code = new();
    private readonly TextBox _name = new();
    private readonly NumericUpDown _capacity = new() { Minimum = 1, Maximum = int.MaxValue, Value = 20 };
    private readonly NumericUpDown _ects = new() { Minimum = 1, Maximum = int.MaxValue, Value = 5 };
    private readonly ComboBox _academician = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    public CourseEditorForm(AppServices services, Course? existing = null)
    {
        services.Session.RequireAdministrator();
        _services = services;
        _existing = existing;
        _departments = new DepartmentPicker(services, course: true);
        AppTheme.Apply(this);
        Text = existing is null ? "Add Course" : "Edit Course";
        ClientSize = new Size(640, 740);
        MinimumSize = new Size(500, 480);

        var fields = FormLayout.CreateFields();
        FormLayout.AddField(fields, "Course Code", _code);
        FormLayout.AddField(fields, "Course Name", _name);
        FormLayout.AddField(fields, "Capacity", _capacity);
        FormLayout.AddField(fields, "ECTS", _ects);
        FormLayout.AddField(fields, "Academician", _academician);
        _academician.Items.Add(new SelectionOption(null, "Not Assigned"));
        foreach (var user in services.Users.SearchUsers().OfType<Academician>().Where(a => a.IsActive))
            _academician.Items.Add(new SelectionOption(user.Id, $"{user.FullName} ({user.Email})"));
        _academician.SelectedIndex = 0;
        fields.Controls.Add(_departments);
        fields.SizeChanged += (_, _) => _departments.Width = Math.Max(200,
            fields.ClientSize.Width - fields.Padding.Horizontal - 24);

        if (existing is not null)
        {
            _departments.SetSelection(services.Structure.GetCourseDepartments(existing.Id), existing.DepartmentId);
            _code.Text = existing.Code;
            _name.Text = existing.Name;
            _capacity.Value = existing.Capacity;
            _ects.Value = existing.Ects;
            for (int i = 0; i < _academician.Items.Count; i++)
                if (((SelectionOption)_academician.Items[i]!).Id == existing.AcademicianId)
                    _academician.SelectedIndex = i;
        }

        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 72, Padding = new Padding(24, 12, 24, 12) };
        var save = FormLayout.CreateButton("Save", SaveCourse);
        var cancel = FormLayout.CreateButton("Cancel", (_, _) => Close());
        cancel.DialogResult = DialogResult.Cancel;
        actions.Controls.Add(save);
        actions.Controls.Add(cancel);
        Controls.Add(fields);
        Controls.Add(actions);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private void SaveCourse(object? sender, EventArgs e)
    {
        try
        {
            int? academicianId = (_academician.SelectedItem as SelectionOption)?.Id;
            int owningDepartmentId = _departments.PrimaryId
                ?? throw new InvalidOperationException("Select an owning department.");
            if (_existing is null)
                _services.Courses.AddCourse(_code.Text, _name.Text, (int)_capacity.Value, (int)_ects.Value, academicianId, _departments.SelectedIds, owningDepartmentId);
            else
                _services.Courses.UpdateCourse(new Course(_existing.Id, _code.Text, _name.Text,
                    (int)_capacity.Value, (int)_ects.Value, academicianId, owningDepartmentId), _departments.SelectedIds);

            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could Not Save Course", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
