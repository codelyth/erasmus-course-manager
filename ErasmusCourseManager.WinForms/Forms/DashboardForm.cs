using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;
using ErasmusCourseManager.WinForms.Styling;

namespace ErasmusCourseManager.WinForms.Forms;

public class DashboardForm : Form
{
    private readonly AppServices _services;
    private readonly Label _welcome = new();
    private readonly TextBox _search = new();
    private readonly CheckBox _availableOnly = new() { Text = "Available Places Only", AutoSize = true };
    private readonly DataGridView _courses = new();
    private readonly Label _status = new();
    private bool _ready;
    private readonly AcademicFilters _academicFilters;

    public DashboardForm(AppServices services)
    {
        _services = services;
        _academicFilters = new AcademicFilters(services) { Dock = DockStyle.Fill };
        User user = services.Session.RequireUser();
        AppTheme.Apply(this);
        Text = $"Erasmus Course Manager - {user.GetType().Name}";
        ClientSize = new Size(1180, 730);
        MinimumSize = new Size(960, 600);
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(24),
            ColumnCount = 1, RowCount = 7
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        _welcome.Dock = DockStyle.Fill;
        _welcome.TextAlign = ContentAlignment.MiddleLeft;
        header.Controls.Add(_welcome, 0, 0);
        var logout = FormLayout.CreateButton("Sign Out", (_, _) => ReturnToLogin());
        logout.Dock = DockStyle.Top;
        logout.Margin = new Padding(0, 12, 0, 0);
        header.Controls.Add(logout, 1, 0);
        root.Controls.Add(header, 0, 0);
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
        if (user is Administrator)
        {
            actions.Controls.Add(FormLayout.CreateButton("Academic Structure", (_, _) => RunAction(() =>
            {
                using var dialog = new AcademicStructureForm(_services);
                dialog.ShowDialog(this);
                _academicFilters.Reload();
            })));
            actions.Controls.Add(FormLayout.CreateButton("Manage Users", (_, _) => RunAction(() =>
            {
                using var dialog = new UserManagementForm(_services);
                dialog.ShowDialog(this);
            })));
            actions.Controls.Add(FormLayout.CreateButton("Manage Courses", (_, _) => RunAction(() =>
            {
                using var dialog = new CourseManagementForm(_services);
                dialog.ShowDialog(this);
            })));
            actions.Controls.Add(FormLayout.CreateButton("Manage Registrations", (_, _) => RunAction(() =>
            {
                using var dialog = new RegistrationsForm(_services);
                dialog.ShowDialog(this);
            })));
        }
        if (user is Student)
        {
            actions.Controls.Add(FormLayout.CreateButton("Enroll In Course", (_, _) => RunAction(Enroll)));
            actions.Controls.Add(FormLayout.CreateButton("My Registrations", (_, _) => RunAction(() =>
            {
                using var dialog = new RegistrationsForm(_services);
                dialog.ShowDialog(this);
            })));
        }
        if (user is Administrator or Academician)
            actions.Controls.Add(FormLayout.CreateButton("View Students", (_, _) => RunAction(() =>
            {
                using var dialog = new RegistrationsForm(_services, SelectedCourse().Id);
                dialog.ShowDialog(this);
            })));
        root.Controls.Add(actions, 0, 1);
        root.Controls.Add(new Label
        {
            Text = user is Academician ? "My Assigned Courses" : "Course Catalogue",
            Font = new Font(Font.FontFamily, 16F, FontStyle.Bold),
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft
        }, 0, 2);
        var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        _search.Dock = DockStyle.Top;
        _search.PlaceholderText = "Search by course code or name...";
        _search.TextChanged += (_, _) => { if (_ready) RefreshCourses(); };
        _availableOnly.CheckedChanged += (_, _) => { if (_ready) RefreshCourses(); };
        filters.Controls.Add(_search, 0, 0);
        filters.Controls.Add(_availableOnly, 1, 0);
        root.Controls.Add(filters, 0, 3);
        _academicFilters.SelectionChanged += (_, _) => { if (_ready) RefreshCourses(); };
        root.Controls.Add(_academicFilters, 0, 4);
        FormLayout.ConfigureGrid(_courses);
        FormLayout.AddColumn(_courses, "Code", "Code", 60);
        FormLayout.AddColumn(_courses, "Name", "Course Name", 150);
        FormLayout.AddColumn(_courses, "Academician", "Academician", 110);
        FormLayout.AddColumn(_courses, "Departments", "Offered To Departments", 150);
        FormLayout.AddColumn(_courses, "Ects", "ECTS", 40);
        FormLayout.AddColumn(_courses, "Capacity", "Capacity", 55);
        FormLayout.AddColumn(_courses, "Available", "Available Places", 75);
        if (user is Student)
            FormLayout.AddColumn(_courses, "RegistrationStatus", "Registration Status", 100);
        root.Controls.Add(_courses, 0, 5);
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = AppTheme.MutedText;
        root.Controls.Add(_status, 0, 6);
        Controls.Add(root);
        _services.Registrations.RegistrationCreated += RegistrationsChanged;
        _services.Registrations.RegistrationCancelled += RegistrationsChanged;
        Shown += (_, _) => { _ready = true; RefreshCourses(); };
    }

    private CourseSummary SelectedCourse()
    {
        return _courses.CurrentRow?.DataBoundItem as CourseSummary
            ?? throw new InvalidOperationException("Select a course first.");
    }

    private void Enroll()
    {
        CourseSummary course = SelectedCourse();
        User student = _services.Session.RequireUser();
        if (MessageBox.Show(this, $"Enroll in {course.Code} - {course.Name}?",
                "Enroll In Course", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        _services.Registrations.RegisterStudent(student.Id, course.Id);
        MessageBox.Show(this, "You have been registered successfully.",
            "Registration Successful", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ReturnToLogin()
    {
        _services.Auth.Logout();
        DialogResult = DialogResult.Retry;
        Close();
    }

    private void RunAction(Action action)
    {
        try
        {
            action();
            if (!_services.Session.IsLoggedIn) { ReturnToLogin(); return; }
            RefreshCourses();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Erasmus Course Manager",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void RegistrationsChanged(object? sender, RegistrationEventArgs e)
    {
        if (_ready && !IsDisposed) RefreshCourses();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _services.Registrations.RegistrationCreated -= RegistrationsChanged;
        _services.Registrations.RegistrationCancelled -= RegistrationsChanged;
        base.OnFormClosed(e);
    }

    private void RefreshCourses()
    {
        try
        {
            User user = _services.Session.RequireUser();
            _welcome.Text = $"Welcome, {user.FullName}\n{user.GetType().Name} · {user.Email}";
            int? selectedId = (_courses.CurrentRow?.DataBoundItem as CourseSummary)?.Id;
            var rows = _services.Courses.SearchCourseSummaries(_search.Text)
                .Where(row => _academicFilters.Matches(row) && (!_availableOnly.Checked || row.Available > 0)).ToList();
            _courses.DataSource = rows;
            if (selectedId.HasValue)
            {
                foreach (DataGridViewRow row in _courses.Rows)
                {
                    if (row.DataBoundItem is CourseSummary item && item.Id == selectedId)
                    {
                        _courses.CurrentCell = row.Cells[0];
                        break;
                    }
                }
            }
            _status.Text = rows.Count == 0 ? "No courses found." : $"{rows.Count} Course(s)";
        }
        catch (Exception ex)
        {
            _courses.DataSource = null;
            _status.Text = ex.Message;
        }
    }
}
