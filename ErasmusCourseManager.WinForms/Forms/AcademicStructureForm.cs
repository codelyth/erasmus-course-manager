using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;
using ErasmusCourseManager.WinForms.Styling;

namespace ErasmusCourseManager.WinForms.Forms;

public class AcademicStructureForm : Form
{
    private readonly AppServices _services;
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _faculties = new();
    private readonly DataGridView _departments = new();
    private readonly TextBox _search = new();
    private readonly Label _status = new();

    public AcademicStructureForm(AppServices services)
    {
        services.Session.RequireAdministrator();
        _services = services;
        AppTheme.Apply(this);
        Text = "Academic Structure";
        ClientSize = new Size(1100, 660);
        MinimumSize = new Size(940, 540);
        var root = FormLayout.CreateListLayout();
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true };
        actions.Controls.Add(FormLayout.CreateButton("Add Faculty", (_, _) => RunAction(() => Edit(false, null))));
        actions.Controls.Add(FormLayout.CreateButton("Add Department", (_, _) => RunAction(() => Edit(true, null))));
        actions.Controls.Add(FormLayout.CreateButton("Edit Selected", (_, _) => RunAction(() => Edit(_tabs.SelectedIndex == 1, SelectedId()))));
        actions.Controls.Add(FormLayout.CreateButton("Delete Selected", (_, _) => RunAction(DeleteSelected)));
        root.Controls.Add(actions, 0, 0);
        _search.Dock = DockStyle.Top;
        _search.PlaceholderText = "Search by code, name or faculty...";
        _search.TextChanged += (_, _) => RefreshUnits();
        root.Controls.Add(_search, 0, 1);
        FormLayout.ConfigureGrid(_faculties);
        FormLayout.ConfigureGrid(_departments);
        FormLayout.AddColumn(_faculties, "Code", "Faculty Code", 80);
        FormLayout.AddColumn(_faculties, "Name", "Faculty Name", 180);
        FormLayout.AddColumn(_departments, "Faculty", "Faculty", 120);
        FormLayout.AddColumn(_departments, "Code", "Department Code", 80);
        FormLayout.AddColumn(_departments, "Name", "Department Name", 160);
        var facultiesTab = new TabPage("Faculties");
        var departmentsTab = new TabPage("Departments");
        facultiesTab.Controls.Add(_faculties);
        departmentsTab.Controls.Add(_departments);
        _tabs.TabPages.Add(facultiesTab);
        _tabs.TabPages.Add(departmentsTab);
        root.Controls.Add(_tabs, 0, 2);
        _status.Dock = DockStyle.Fill;
        _status.TextAlign = ContentAlignment.MiddleLeft;
        root.Controls.Add(_status, 0, 3);
        Controls.Add(root);
        Shown += (_, _) => RefreshUnits();
    }

    private int SelectedId()
    {
        object? row = (_tabs.SelectedIndex == 0 ? _faculties : _departments).CurrentRow?.DataBoundItem;
        return row switch
        {
            Faculty faculty => faculty.Id,
            DepartmentOption department => department.Id,
            _ => throw new InvalidOperationException("Select a row first.")
        };
    }

    private void Edit(bool department, int? id)
    {
        using var editor = new AcademicUnitEditorForm(_services, department, id);
        if (editor.ShowDialog(this) == DialogResult.OK)
        {
            _tabs.SelectedIndex = department ? 1 : 0;
            RefreshUnits();
        }
    }

    private void DeleteSelected()
    {
        int id = SelectedId();
        if (MessageBox.Show(this, "Delete the selected unit? Linked units cannot be deleted.",
                "Delete Academic Unit", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        if (_tabs.SelectedIndex == 0) _services.Structure.RemoveFaculty(id);
        else _services.Structure.RemoveDepartment(id);
        RefreshUnits();
    }

    private void RefreshUnits()
    {
        try
        {
            string query = _search.Text.Trim();
            bool Match(string text) => text.Contains(query, StringComparison.OrdinalIgnoreCase);
            var faculties = _services.Structure.GetFaculties().Where(f => Match(f.Code) || Match(f.Name)).ToList();
            var departments = _services.Structure.GetDepartments().Where(d => Match(d.Code) || Match(d.Name) || Match(d.Faculty)).ToList();
            _faculties.DataSource = faculties;
            _departments.DataSource = departments;
            _status.Text = $"{faculties.Count} Faculty/Faculties | {departments.Count} Department(s)";
        }
        catch (Exception ex) { _status.Text = ex.Message; }
    }

    private void RunAction(Action action)
    {
        try { _services.Session.RequireAdministrator(); action(); }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Academic Structure", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
