namespace ErasmusCourseManager.WinForms.Models;

public record Faculty
{
    public int Id { get; }
    public string Code { get; }
    public string Name { get; }

    public Faculty(int id, string code, string name)
    {
        if (id <= 0) throw new ArgumentException("Faculty ID must be positive.");
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Faculty code and name are required.");
        Id = id;
        Code = code.Trim();
        Name = name.Trim();
    }
}
