using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;

namespace ErasmusCourseManager.WinForms.Forms;

public class AcademicFilters : UserControl
{
    private readonly AppServices _services;
    private readonly ComboBox _faculty = new() { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _department = new() { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
    private bool _loading;
    public event EventHandler? SelectionChanged;

    public AcademicFilters(AppServices services)
    {
        _services = services;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        layout.Controls.Add(_faculty, 0, 0);
        layout.Controls.Add(_department, 1, 0);
        Controls.Add(layout);
        Reload();
        _faculty.SelectedIndexChanged += (_, _) =>
        {
            if (_loading) return;
            LoadDepartments(null);
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        };
        _department.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading) SelectionChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    public void Reload()
    {
        int? facultyId = (_faculty.SelectedItem as SelectionOption)?.Id;
        int? departmentId = (_department.SelectedItem as SelectionOption)?.Id;
        _loading = true;
        _faculty.Items.Clear();
        _faculty.Items.Add(new SelectionOption(null, "All Faculties"));
        foreach (var faculty in _services.Structure.GetFaculties())
            _faculty.Items.Add(new SelectionOption(faculty.Id, faculty.Name));
        _faculty.SelectedIndex = 0;
        for (int i = 0; i < _faculty.Items.Count; i++)
            if (((SelectionOption)_faculty.Items[i]!).Id == facultyId) _faculty.SelectedIndex = i;
        _loading = false;
        LoadDepartments(departmentId);
    }

    private void LoadDepartments(int? departmentId)
    {
        _loading = true;
        _department.Items.Clear();
        _department.Items.Add(new SelectionOption(null, "All Departments"));
        int? facultyId = (_faculty.SelectedItem as SelectionOption)?.Id;
        foreach (var department in _services.Structure.GetDepartments(facultyId))
            _department.Items.Add(new SelectionOption(department.Id, department.Label));
        _department.SelectedIndex = 0;
        for (int i = 0; i < _department.Items.Count; i++)
            if (((SelectionOption)_department.Items[i]!).Id == departmentId) _department.SelectedIndex = i;
        _loading = false;
    }

    public bool Matches(CourseSummary course)
    {
        int? facultyId = (_faculty.SelectedItem as SelectionOption)?.Id;
        int? departmentId = (_department.SelectedItem as SelectionOption)?.Id;
        return (!facultyId.HasValue || (course.FacultyIds?.Contains(facultyId.Value) ?? false))
            && (!departmentId.HasValue || (course.DepartmentIds?.Contains(departmentId.Value) ?? false));
    }
}
