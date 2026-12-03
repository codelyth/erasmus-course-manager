using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;
using ErasmusCourseManager.WinForms.Styling;

namespace ErasmusCourseManager.WinForms.Forms;

public class CourseManagementForm : Form
{
    private readonly AppServices _services;
    private readonly DataGridView _grid = new();
    private readonly TextBox _search = new();
    private readonly Label _status = new();
    private readonly AcademicFilters _academicFilters;

    public CourseManagementForm(AppServices services)
    {
        services.Session.RequireAdministrator();
        _services = services;
        _academicFilters = new AcademicFilters(services) { Dock = DockStyle.Fill };
        AppTheme.Apply(this);
        Text = "Course Management";
        ClientSize = new Size(1120, 660);
        MinimumSize = new Size(930, 540);
        var root = FormLayout.CreateListLayout();
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
        actions.Controls.Add(FormLayout.CreateButton("Add Course", (_, _) => RunAction(() => EditCourse(null))));
        actions.Controls.Add(FormLayout.CreateButton("Edit Course", (_, _) => RunAction(() => EditCourse(SelectedCourse()))));
        actions.Controls.Add(FormLayout.CreateButton("Delete Course", (_, _) => RunAction(DeleteCourse)));
        actions.Controls.Add(FormLayout.CreateButton("View Students", (_, _) => RunAction(() =>
        {
            using var roster = new RegistrationsForm(_services, SelectedCourse().Id);
            roster.ShowDialog(this);
            RefreshCourses();
        })));
        root.Controls.Add(actions, 0, 0);
        _search.Dock = DockStyle.Top;
        _search.PlaceholderText = "Search by course code or name...";
        _search.TextChanged += (_, _) => RefreshCourses();
        var filters = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65));
        filters.Controls.Add(_search, 0, 0);
        filters.Controls.Add(_academicFilters, 1, 0);
        _academicFilters.SelectionChanged += (_, _) => RefreshCourses();
        root.Controls.Add(filters, 0, 1);
        FormLayout.ConfigureGrid(_grid);
        FormLayout.AddColumn(_grid, "Code", "Code", 60);
        FormLayout.AddColumn(_grid, "Name", "Course Name", 150);
        FormLayout.AddColumn(_grid, "Academician", "Academician", 110);
        FormLayout.AddColumn(_grid, "Departments", "Offered To Departments", 150);
        FormLayout.AddColumn(_grid, "Ects", "ECTS", 40);
        FormLayout.AddColumn(_grid, "Capacity", "Capacity", 55);
        FormLayout.AddColumn(_grid, "Enrolled", "Enrolled", 55);
        FormLayout.AddColumn(_grid, "Available", "Available Places", 75);
        root.Controls.Add(_grid, 0, 2);
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        _status.ForeColor = AppTheme.MutedText;
        root.Controls.Add(_status, 0, 3);
        Controls.Add(root);
        Shown += (_, _) => RefreshCourses();
    }

    private Course SelectedCourse()
    {
        if (_grid.CurrentRow?.DataBoundItem is not CourseSummary row)
            throw new InvalidOperationException("Select a course first.");
        return _services.Courses.GetCourseById(row.Id);
    }

    private void EditCourse(Course? course)
    {
        using var editor = new CourseEditorForm(_services, course);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            _academicFilters.Reload();
            RefreshCourses();
            _status.Text = "Course saved successfully.";
        }
    }

    private void DeleteCourse()
    {
        Course course = SelectedCourse();
        if (MessageBox.Show(this, $"Delete {course.Code} - {course.Name}?",
                "Delete Course", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
            return;
        _services.Courses.RemoveCourse(course.Id);
        RefreshCourses();
        _status.Text = "Course deleted successfully.";
    }

    private void RefreshCourses()
    {
        try
        {
            var rows = _services.Courses.SearchCourseSummaries(_search.Text)
                .Where(_academicFilters.Matches).ToList();
            _grid.DataSource = rows;
            _status.Text = $"{rows.Count} Course(s)";
        }
        catch (Exception ex)
        {
            _grid.DataSource = null;
            _status.Text = ex.Message;
        }
    }

    private void RunAction(Action action)
    {
        try { _services.Session.RequireAdministrator(); action(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Course Management", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
