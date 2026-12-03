using ErasmusCourseManager.WinForms.Models;
using ErasmusCourseManager.WinForms.Repositories;

namespace ErasmusCourseManager.WinForms.Services;

public class AppDataStore
{
    private readonly FileRepository _repository;
    private AppData _data;

    public IReadOnlyList<Faculty> Faculties => _data.Faculties.AsReadOnly();
    public IReadOnlyList<Department> Departments => _data.Departments.AsReadOnly();
    public IReadOnlyList<AcademicianDepartment> AcademicianDepartments => _data.AcademicianDepartments.AsReadOnly();
    public IReadOnlyList<CourseDepartment> CourseDepartments => _data.CourseDepartments.AsReadOnly();

    public IReadOnlyList<User> Users => _data.Users.AsReadOnly();

    public IReadOnlyList<Course> Courses => _data.Courses.AsReadOnly();

    public IReadOnlyList<Registration> Registrations =>
        _data.Registrations.AsReadOnly();

    public AppDataStore(FileRepository repository)
    {
        _repository = repository;
        _data = repository.Load();
    }

    internal void Update(Action<AppData> change)
    {
        var candidate = new AppData
        {
            SchemaVersion = AppData.CurrentSchemaVersion,
            Faculties = new List<Faculty>(_data.Faculties),
            Departments = new List<Department>(_data.Departments),
            AcademicianDepartments = new List<AcademicianDepartment>(_data.AcademicianDepartments),
            CourseDepartments = new List<CourseDepartment>(_data.CourseDepartments),
            Users = new List<User>(_data.Users),
            Courses = new List<Course>(_data.Courses),
            Registrations = new List<Registration>(_data.Registrations)
        };

        change(candidate);

        _repository.Save(candidate);

        _data = candidate;
    }
}
