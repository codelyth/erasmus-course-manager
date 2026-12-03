using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;
using ErasmusCourseManager.WinForms.Styling;

namespace ErasmusCourseManager.WinForms.Forms;

public class RegistrationsForm : Form
{
    private readonly AppServices _services;
    private readonly int? _fixedCourseId;
    private readonly DataGridView _grid = new();
    private readonly TextBox _search = new();
    private readonly ComboBox _courseFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Label _status = new();
    private bool _ready;

    public RegistrationsForm(AppServices services, int? courseId = null)
    {
        User user = services.Session.RequireUser();
        if (courseId.HasValue && user is not Student)
            services.Session.RequireCourseAccess(courseId.Value);
        if (user is Academician && !courseId.HasValue)
            throw new UnauthorizedAccessException("Select an assigned course first.");
        _services = services;
        _fixedCourseId = courseId;
        AppTheme.Apply(this);
        Text = user is Student ? "My Registrations" : courseId.HasValue ? "Course Students" : "Registration Management";
        ClientSize = new Size(1180, 670);
        MinimumSize = new Size(940, 540);
        var root = FormLayout.CreateListLayout();
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
        if (user is Administrator)
            actions.Controls.Add(FormLayout.CreateButton("Register Student", (_, _) => RunAction(() =>
            {
                using var dialog = new EnrollmentForm(_services, _fixedCourseId);
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    _status.Text = "Student registered successfully.";
            })));
        if (user is not Academician)
            actions.Controls.Add(FormLayout.CreateButton("Cancel Registration", (_, _) => RunAction(CancelRegistration)));
        actions.Controls.Add(FormLayout.CreateButton("Refresh", (_, _) => RefreshRegistrations()));
        root.Controls.Add(actions, 0, 0);
        var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        _search.Dock = DockStyle.Top;
        _search.PlaceholderText = "Search by student, number, email or course...";
        _courseFilter.Dock = DockStyle.Top;
        _courseFilter.Items.Add(new SelectionOption(null, "All Courses"));
        foreach (var course in services.Courses.SearchCourses())
            _courseFilter.Items.Add(new SelectionOption(course.Id, $"{course.Code} - {course.Name}"));
        _courseFilter.SelectedIndex = 0;
        if (courseId.HasValue)
        {
            for (int i = 0; i < _courseFilter.Items.Count; i++)
                if (((SelectionOption)_courseFilter.Items[i]!).Id == courseId)
                    _courseFilter.SelectedIndex = i;
            _courseFilter.Enabled = false;
        }
        _search.TextChanged += (_, _) => { if (_ready) RefreshRegistrations(); };
        _courseFilter.SelectedIndexChanged += (_, _) => { if (_ready) RefreshRegistrations(); };
        filters.Controls.Add(_search, 0, 0);
        filters.Controls.Add(_courseFilter, 1, 0);
        root.Controls.Add(filters, 0, 1);
        FormLayout.ConfigureGrid(_grid);
        if (user is not Student)
        {
            FormLayout.AddColumn(_grid, "StudentName", "Student Name", 100);
            FormLayout.AddColumn(_grid, "StudentNumber", "Student Number", 75);
            FormLayout.AddColumn(_grid, "Email", "Email", 110);
            FormLayout.AddColumn(_grid, "HomeUniversity", "Home University", 110);
        }
        FormLayout.AddColumn(_grid, "CourseCode", "Course Code", 65);
        FormLayout.AddColumn(_grid, "CourseName", "Course Name", 120);
        FormLayout.AddColumn(_grid, "Ects", "ECTS", 40);
        FormLayout.AddColumn(_grid, "RegisteredAt", "Registered At", 100, "g");
        root.Controls.Add(_grid, 0, 2);
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = AppTheme.MutedText;
        root.Controls.Add(_status, 0, 3);
        Controls.Add(root);
        _services.Registrations.RegistrationCreated += RegistrationsChanged;
        _services.Registrations.RegistrationCancelled += RegistrationsChanged;
        Shown += (_, _) => { _ready = true; RefreshRegistrations(); };
    }

    private void RegistrationsChanged(object? sender, RegistrationEventArgs e)
    {
        if (_ready && !IsDisposed) RefreshRegistrations();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _services.Registrations.RegistrationCreated -= RegistrationsChanged;
        _services.Registrations.RegistrationCancelled -= RegistrationsChanged;
        base.OnFormClosed(e);
    }

    private void RefreshRegistrations()
    {
        try
        {
            int? courseId = _fixedCourseId ?? (_courseFilter.SelectedItem as SelectionOption)?.Id;
            string query = _search.Text.Trim();
            var rows = _services.Registrations.GetRegistrationSummaries(courseId)
                .Where(row => row.StudentName.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || row.StudentNumber.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || row.Email.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || row.CourseCode.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || row.CourseName.Contains(query, StringComparison.OrdinalIgnoreCase))
                .ToList();
            _grid.DataSource = rows;
            _status.Text = $"{rows.Count} Registration(s)";
            if (_services.Session.RequireUser() is Student)
                _status.Text += $" | Displayed ECTS: {rows.Sum(row => row.Ects)}";
        }
        catch (Exception ex)
        {
            _grid.DataSource = null;
            _status.Text = ex.Message;
        }
    }

    private void CancelRegistration()
    {
        if (_grid.CurrentRow?.DataBoundItem is not RegistrationSummary row)
            throw new InvalidOperationException("Select a registration first.");
        if (MessageBox.Show(this, $"Cancel {row.StudentName}'s registration for {row.CourseCode}?",
                "Cancel Registration", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        _services.Registrations.CancelRegistration(row.StudentId, row.CourseId);
        _status.Text = "Registration cancelled successfully.";
    }

    private void RunAction(Action action)
    {
        try { action(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Registrations", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
