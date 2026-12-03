using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Services;
using ErasmusCourseManager.WinForms.Styling;

namespace ErasmusCourseManager.WinForms.Forms;

// Reused for academic affiliations and course offerings. One selected link is primary/owning.
public class DepartmentPicker : UserControl
{
    private readonly AppServices _services;
    private readonly CheckedListBox _departments = new() { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false };
    private readonly ComboBox _primary = new() { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
    private bool _loading;
    public List<int> SelectedIds => _departments.CheckedItems.Cast<DepartmentOption>().Select(d => d.Id).ToList();
    public int? PrimaryId => (_primary.SelectedItem as DepartmentOption)?.Id;

    public DepartmentPicker(AppServices services, bool course = false)
    {
        _services = services;
        Height = 300;
        Width = 450;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.Controls.Add(new Label { Text = course ? "Offered To Departments" : "Affiliated Departments", Dock = DockStyle.Fill }, 0, 0);
        layout.Controls.Add(_departments, 0, 1);
        layout.Controls.Add(new Label { Text = course ? "Owning Department" : "Primary Department", Dock = DockStyle.Fill }, 0, 2);
        layout.Controls.Add(_primary, 0, 3);
        var add = FormLayout.CreateButton("Add Department", (_, _) => AddDepartment());
        layout.Controls.Add(add, 0, 4);
        Controls.Add(layout);
        _departments.ItemCheck += (_, e) =>
        {
            if (_loading) return;
            var selected = _departments.Items.Cast<DepartmentOption>().Where((item, index) =>
                index == e.Index ? e.NewValue == CheckState.Checked : _departments.GetItemChecked(index)).ToList();
            UpdatePrimary(selected, PrimaryId);
        };
        SetSelection(Array.Empty<int>(), null);
    }

    public void SetSelection(IEnumerable<int> selectedIds, int? primaryId)
    {
        var ids = selectedIds.ToHashSet();
        _loading = true;
        _departments.Items.Clear();
        foreach (var department in _services.Structure.GetDepartments())
            _departments.Items.Add(department, ids.Contains(department.Id));
        _loading = false;
        UpdatePrimary(_departments.CheckedItems.Cast<DepartmentOption>().ToList(), primaryId);
    }

    private void UpdatePrimary(List<DepartmentOption> items, int? selected)
    {
        _primary.Items.Clear();
        foreach (var item in items) _primary.Items.Add(item);
        if (items.Count > 0) _primary.SelectedIndex = 0;
        for (int i = 0; i < items.Count; i++)
            if (items[i].Id == selected) _primary.SelectedIndex = i;
    }

    private void AddDepartment()
    {
        try
        {
            if (_services.Structure.GetFaculties().Count == 0)
            {
                using var faculty = new AcademicUnitEditorForm(_services, false);
                if (faculty.ShowDialog(this) != DialogResult.OK) return;
            }
            using var dialog = new AcademicUnitEditorForm(_services, true);
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            var ids = SelectedIds;
            if (dialog.SavedId.HasValue) ids.Add(dialog.SavedId.Value);
            SetSelection(ids, PrimaryId ?? dialog.SavedId);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Academic Structure", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
