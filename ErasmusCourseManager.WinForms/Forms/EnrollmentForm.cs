using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;
using ErasmusCourseManager.WinForms.Styling;

namespace ErasmusCourseManager.WinForms.Forms;

public class EnrollmentForm : Form
{
    private readonly AppServices _services;
    private readonly ComboBox _student = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _course = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _capacity = new() { AutoSize = true };

    public EnrollmentForm(AppServices services, int? courseId = null)
    {
        services.Session.RequireAdministrator();
        _services = services;
        AppTheme.Apply(this);
        Text = "Register Student";
        ClientSize = new Size(600, 360);
        MinimumSize = new Size(520, 380);
        var fields = FormLayout.CreateFields();
        FormLayout.AddField(fields, "Student", _student);
        FormLayout.AddField(fields, "Course", _course);
        FormLayout.AddField(fields, "Availability", _capacity);
        foreach (var student in services.Users.SearchUsers().OfType<Student>().Where(s => s.IsActive))
            _student.Items.Add(new SelectionOption(student.Id, $"{student.FullName} ({student.StudentNumber})"));
        foreach (var course in services.Courses.SearchCourses())
            _course.Items.Add(new SelectionOption(course.Id, $"{course.Code} - {course.Name}"));
        if (_student.Items.Count > 0) _student.SelectedIndex = 0;
        if (_course.Items.Count > 0) _course.SelectedIndex = 0;
        for (int i = 0; i < _course.Items.Count; i++)
            if (((SelectionOption)_course.Items[i]!).Id == courseId)
                _course.SelectedIndex = i;
        if (courseId.HasValue) _course.Enabled = false;
        _course.SelectedIndexChanged += (_, _) => RefreshCapacity();
        RefreshCapacity();
        var actions = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 72, Padding = new Padding(24, 12, 24, 12) };
        var register = FormLayout.CreateButton("Register Student", RegisterStudent);
        register.Enabled = _student.Items.Count > 0 && _course.Items.Count > 0;
        var cancel = FormLayout.CreateButton("Cancel", (_, _) => Close());
        cancel.DialogResult = DialogResult.Cancel;
        actions.Controls.Add(register);
        actions.Controls.Add(cancel);
        Controls.Add(fields);
        Controls.Add(actions);
        AcceptButton = register;
        CancelButton = cancel;
    }

    private void RefreshCapacity()
    {
        if (_course.SelectedItem is SelectionOption option && option.Id is int id)
            _capacity.Text = $"{_services.Registrations.GetAvailableCapacity(id)} available place(s)";
        else
            _capacity.Text = "Create a course before registering a student.";
        if (_student.Items.Count == 0)
            _capacity.Text = "Create an active student account first.";
    }

    private void RegisterStudent(object? sender, EventArgs e)
    {
        try
        {
            if (_student.SelectedItem is not SelectionOption { Id: int studentId }
                || _course.SelectedItem is not SelectionOption { Id: int courseId })
                throw new InvalidOperationException("Select a student and a course.");
            _services.Registrations.RegisterStudent(studentId, courseId);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Could Not Register Student", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
