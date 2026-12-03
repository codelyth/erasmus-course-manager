using ErasmusCourseManager.WinForms.Models;

namespace ErasmusCourseManager.WinForms.Services;

public class AcademicStructureManager
{
    private readonly AppDataStore _store;
    private readonly UserSession _session;

    public AcademicStructureManager(AppDataStore store, UserSession session)
    {
        _store = store;
        _session = session;
    }

    internal static string Normalize(string value) =>
        string.Join(" ", value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static bool Same(string left, string right) =>
        string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);

    public List<Faculty> GetFaculties()
    {
        _session.RequireUser();
        return _store.Faculties.OrderBy(f => f.Name).ToList();
    }

    public List<DepartmentOption> GetDepartments(int? facultyId = null)
    {
        _session.RequireUser();
        return (from department in _store.Departments
                join faculty in _store.Faculties on department.FacultyId equals faculty.Id
                where !facultyId.HasValue || faculty.Id == facultyId
                orderby faculty.Name, department.Name
                select new DepartmentOption(department.Id, faculty.Id,
                    department.Code, department.Name, faculty.Name)).ToList();
    }

    public Faculty GetFaculty(int id)
    {
        _session.RequireUser();
        return _store.Faculties.FirstOrDefault(f => f.Id == id)
            ?? throw new InvalidOperationException("Faculty not found.");
    }

    public Department GetDepartment(int id)
    {
        _session.RequireUser();
        return _store.Departments.FirstOrDefault(d => d.Id == id)
            ?? throw new InvalidOperationException("Department not found.");
    }

    public int AddFaculty(string code, string name)
    {
        _session.RequireAdministrator();
        int id = _store.Faculties.Select(f => f.Id).DefaultIfEmpty().Max() + 1;
        var faculty = new Faculty(id, Normalize(code), Normalize(name));
        ValidateFaculty(faculty);
        _store.Update(data => data.Faculties.Add(faculty));
        return id;
    }

    public void UpdateFaculty(int id, string code, string name)
    {
        _session.RequireAdministrator();
        GetFaculty(id);
        var faculty = new Faculty(id, Normalize(code), Normalize(name));
        ValidateFaculty(faculty);
        _store.Update(data => data.Faculties[data.Faculties.FindIndex(f => f.Id == id)] = faculty);
    }

    private void ValidateFaculty(Faculty faculty)
    {
        if (_store.Faculties.Any(f => f.Id != faculty.Id
            && (Same(f.Code, faculty.Code) || Same(f.Name, faculty.Name))))
            throw new InvalidOperationException("A faculty with this code or name already exists.");
    }

    public int AddDepartment(int facultyId, string code, string name)
    {
        _session.RequireAdministrator();
        int id = _store.Departments.Select(d => d.Id).DefaultIfEmpty().Max() + 1;
        var department = new Department(id, facultyId, Normalize(code), Normalize(name));
        ValidateDepartment(department);
        _store.Update(data => data.Departments.Add(department));
        return id;
    }

    public void UpdateDepartment(int id, int facultyId, string code, string name)
    {
        _session.RequireAdministrator();
        GetDepartment(id);
        var department = new Department(id, facultyId, Normalize(code), Normalize(name));
        ValidateDepartment(department);
        _store.Update(data => data.Departments[data.Departments.FindIndex(d => d.Id == id)] = department);
    }

    private void ValidateDepartment(Department department)
    {
        GetFaculty(department.FacultyId);
        if (_store.Departments.Any(d => d.Id != department.Id && d.FacultyId == department.FacultyId
            && (Same(d.Code, department.Code) || Same(d.Name, department.Name))))
            throw new InvalidOperationException("This faculty already has a department with this code or name.");
    }

    public void RemoveFaculty(int id)
    {
        _session.RequireAdministrator();
        GetFaculty(id);
        if (_store.Departments.Any(d => d.FacultyId == id))
            throw new InvalidOperationException("Move or remove this faculty's departments first.");
        _store.Update(data => data.Faculties.RemoveAll(f => f.Id == id));
    }

    public void RemoveDepartment(int id)
    {
        _session.RequireAdministrator();
        GetDepartment(id);
        if (_store.AcademicianDepartments.Any(a => a.DepartmentId == id)
            || _store.CourseDepartments.Any(c => c.DepartmentId == id)
            || _store.Courses.Any(c => c.DepartmentId == id))
            throw new InvalidOperationException("This department is linked to academics or courses. Update those links before deletion.");
        _store.Update(data => data.Departments.RemoveAll(d => d.Id == id));
    }

    // Shared by user and course managers; ownership must be among the selected links.
    internal List<int> ValidateSelection(IEnumerable<int> departmentIds, int primaryDepartmentId)
    {
        _session.RequireAdministrator();
        ArgumentNullException.ThrowIfNull(departmentIds);
        var ids = departmentIds.Distinct().ToList();
        if (ids.Count == 0 || !ids.Contains(primaryDepartmentId))
            throw new InvalidOperationException("Select departments and choose a primary/owning department from that selection.");
        if (ids.Any(id => !_store.Departments.Any(d => d.Id == id)))
            throw new InvalidOperationException("One or more selected departments no longer exist.");
        return ids;
    }

    public List<AcademicianDepartment> GetAcademicianAffiliations(int academicianId)
    {
        _session.RequireAdministrator();
        return _store.AcademicianDepartments.Where(a => a.AcademicianId == academicianId).ToList();
    }

    public string GetAcademicianDepartmentLabel(int academicianId)
    {
        _session.RequireAdministrator();
        var links = GetAcademicianAffiliations(academicianId);
        var options = GetDepartments().ToDictionary(d => d.Id);
        return string.Join("; ", links.OrderByDescending(a => a.IsPrimary)
            .Select(a => options[a.DepartmentId].Label + (a.IsPrimary ? " [Primary]" : "")));
    }

    public List<int> GetCourseDepartments(int courseId)
    {
        User user = _session.RequireUser();
        if (user is Academician) _session.RequireCourseAccess(courseId);
        return _store.CourseDepartments.Where(c => c.CourseId == courseId).Select(c => c.DepartmentId).ToList();
    }
}
