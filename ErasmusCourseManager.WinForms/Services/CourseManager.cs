using ErasmusCourseManager.WinForms.Models;

namespace ErasmusCourseManager.WinForms.Services;

public class CourseManager
{
    private readonly AppDataStore _store;
    private readonly UserSession _session;
    private readonly AcademicStructureManager _structure;

    public CourseManager(AppDataStore store, UserSession session, AcademicStructureManager structure)
    {
        _store = store;
        _session = session;
        _structure = structure;
    }

    public List<Course> SearchCourses(string searchText = "")
    {
        User currentUser = _session.RequireUser();

        string query = (searchText ?? string.Empty).Trim();

        return _store.Courses
            .Where(course =>
                currentUser is not Academician
                || course.AcademicianId == currentUser.Id)
            .Where(course =>
                course.Code.Contains(
                    query, StringComparison.OrdinalIgnoreCase)
                || course.Name.Contains(
                    query, StringComparison.OrdinalIgnoreCase))
            .OrderBy(course => course.Code)
            .ToList();
    }

    public List<Course> GetCoursesByAcademician(int academicianId)
    {
        User currentUser = _session.RequireUser();

        if (currentUser is not Administrator
            && !(currentUser is Academician
                && currentUser.Id == academicianId))
        {
            throw new UnauthorizedAccessException(
                "You can only view your own assigned courses.");
        }

        return _store.Courses
            .Where(course => course.AcademicianId == academicianId)
            .OrderBy(course => course.Code)
            .ToList();
    }

    public void AddCourse(
        string code,
        string name,
        int capacity,
        int ects,
        int? academicianId,
        IEnumerable<int> departmentIds, int owningDepartmentId)
    {
        _session.RequireAdministrator();

        var ids = _structure.ValidateSelection(departmentIds, owningDepartmentId);

        int nextId = _store.Courses
            .Select(course => course.Id)
            .DefaultIfEmpty(0)
            .Max() + 1;

        var course = new Course(
            nextId, code, name, capacity, ects, academicianId, owningDepartmentId);

        ValidateCourse(course);

        _store.Update(data =>
        {
            data.Courses.Add(course);
            data.CourseDepartments.AddRange(ids.Select(id => new CourseDepartment(course.Id, id)));
        });
    }

    public void UpdateCourse(Course updatedCourse, IEnumerable<int>? departmentIds = null)
    {
        _session.RequireAdministrator();

        ArgumentNullException.ThrowIfNull(updatedCourse);

        GetRequiredCourse(updatedCourse.Id);

        ValidateCourse(updatedCourse);
        var ids = departmentIds is not null
            ? _structure.ValidateSelection(departmentIds, updatedCourse.DepartmentId
                ?? throw new InvalidOperationException("Select an owning department."))
            : _store.CourseDepartments.Where(c => c.CourseId == updatedCourse.Id).Select(c => c.DepartmentId).ToList();
        if (departmentIds is null && updatedCourse.DepartmentId != GetRequiredCourse(updatedCourse.Id).DepartmentId)
            throw new InvalidOperationException("Supply the offered departments when changing the owning department.");

        int registrationCount = _store.Registrations
            .Count(registration =>
                registration.CourseId == updatedCourse.Id);

        if (updatedCourse.Capacity < registrationCount)
        {
            throw new InvalidOperationException(
                $"Capacity cannot be lower than the current " +
                $"enrollment count ({registrationCount}).");
        }

        _store.Update(data =>
        {
            int index = data.Courses.FindIndex(
                course => course.Id == updatedCourse.Id);

            data.Courses[index] = updatedCourse;
            data.CourseDepartments.RemoveAll(c => c.CourseId == updatedCourse.Id);
            data.CourseDepartments.AddRange(ids.Select(id => new CourseDepartment(updatedCourse.Id, id)));
        });
    }

    public void AssignAcademician(int courseId, int? academicianId)
    {
        _session.RequireAdministrator();

        Course course = GetRequiredCourse(courseId);

        var updatedCourse = new Course(
            course.Id,
            course.Code,
            course.Name,
            course.Capacity,
            course.Ects,
            academicianId, course.DepartmentId);

        UpdateCourse(updatedCourse);
    }

    public void RemoveCourse(int courseId)
    {
        _session.RequireAdministrator();

        GetRequiredCourse(courseId);

        bool hasRegistrations = _store.Registrations
            .Any(registration => registration.CourseId == courseId);

        if (hasRegistrations)
        {
            throw new InvalidOperationException(
                "Cancel the course registrations before deleting this course.");
        }

        _store.Update(data =>
        {
            data.Courses.RemoveAll(course => course.Id == courseId);
            data.CourseDepartments.RemoveAll(link => link.CourseId == courseId);
        });
    }

    public Course GetCourseById(int courseId)
    {
        User user = _session.RequireUser();
        if (user is Academician)
            _session.RequireCourseAccess(courseId);

        return GetRequiredCourse(courseId);
    }

    public List<CourseSummary> SearchCourseSummaries(string searchText = "")
    {
        User currentUser = _session.RequireUser();
        return SearchCourses(searchText).Select(course =>
        {
            int enrolled = _store.Registrations.Count(
                registration => registration.CourseId == course.Id);
            string academician = _store.Users
                .OfType<Academician>()
                .FirstOrDefault(user => user.Id == course.AcademicianId)
                ?.FullName ?? "Not Assigned";

            return new CourseSummary(course.Id, course.Code, course.Name,
                course.Ects, course.Capacity, enrolled,
                course.Capacity - enrolled, academician,
                currentUser is Student && _store.Registrations.Any(registration =>
                    registration.CourseId == course.Id && registration.StudentId == currentUser.Id),
                GetDepartmentLabels(course.Id),
                _store.CourseDepartments.Where(link => link.CourseId == course.Id).Select(link => link.DepartmentId).ToList(),
                (from link in _store.CourseDepartments
                 join department in _store.Departments on link.DepartmentId equals department.Id
                 where link.CourseId == course.Id
                 select department.FacultyId).Distinct().ToList());
        }).ToList();
    }

    private string GetDepartmentLabels(int courseId)
    {
        string labels = string.Join("; ", from link in _store.CourseDepartments
            join department in _store.Departments on link.DepartmentId equals department.Id
            join faculty in _store.Faculties on department.FacultyId equals faculty.Id
            where link.CourseId == courseId
            orderby faculty.Name, department.Name
            select $"{faculty.Name} / {department.Name}");
        return string.IsNullOrEmpty(labels) ? "Not Classified" : labels;
    }

    private Course GetRequiredCourse(int courseId)
    {
        return _store.Courses.FirstOrDefault(
            course => course.Id == courseId)
            ?? throw new InvalidOperationException("Course not found.");
    }

    private void ValidateCourse(Course course)
    {
        bool duplicateCode = _store.Courses.Any(existing =>
            existing.Id != course.Id
            && string.Equals(
                existing.Code,
                course.Code,
                StringComparison.OrdinalIgnoreCase));

        if (duplicateCode)
        {
            throw new InvalidOperationException(
                "A course with this code already exists.");
        }

        if (course.AcademicianId is int academicianId)
        {
            bool validAcademician = _store.Users.Any(user =>
                user.Id == academicianId
                && user is Academician
                && user.IsActive);

            if (!validAcademician)
            {
                throw new InvalidOperationException(
                    "Select an existing, active academician.");
            }
        }
    }
}
