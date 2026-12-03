using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using ErasmusCourseManager.WinForms.Configuration;
using ErasmusCourseManager.WinForms.Models;

namespace ErasmusCourseManager.WinForms.Repositories;

public class FileRepository
{
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly string _dataFilePath;
    private bool _legacyBackupRequired;

    public FileRepository(string? dataFilePath = null)
    {
        _dataFilePath = Path.GetFullPath(dataFilePath ?? AppSettings.DataFilePath);
        var resolver = new DefaultJsonTypeInfoResolver();

        resolver.Modifiers.Add(typeInfo =>
        {
            if (typeInfo.Type != typeof(User))
                return;

            typeInfo.PolymorphismOptions = new JsonPolymorphismOptions
            {
                TypeDiscriminatorPropertyName = "$type",
                DerivedTypes =
                {
                    new JsonDerivedType(typeof(Student), "student"),
                    new JsonDerivedType(typeof(Academician), "academician"),
                    new JsonDerivedType(typeof(Administrator), "administrator")
                }
            };
        });

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            TypeInfoResolver = resolver
        };
    }

    public AppData Load()
    {
        if (!File.Exists(_dataFilePath))
            return new AppData();

        string json = File.ReadAllText(_dataFilePath);

        using var document = JsonDocument.Parse(json);
        int version = document.RootElement.TryGetProperty("SchemaVersion", out var schema)
            ? schema.GetInt32() : 1;
        if (version < 1 || version > AppData.CurrentSchemaVersion)
            throw new InvalidDataException("Unsupported application data version.");
        var data = JsonSerializer.Deserialize<AppData>(json, _jsonOptions)
            ?? throw new InvalidDataException("The application data file is invalid.");
        if (version == 1)
        {
            AcademicDataMigration.UpgradeLegacy(data, document.RootElement);
            _legacyBackupRequired = true;
        }
        AcademicDataMigration.Validate(data);
        // Missing SchemaVersion in legacy input uses AppData's current default.
        if (data.SchemaVersion != AppData.CurrentSchemaVersion)
        {
            data = new AppData
            {
                Users = data.Users, Courses = data.Courses, Registrations = data.Registrations,
                Faculties = data.Faculties, Departments = data.Departments,
                AcademicianDepartments = data.AcademicianDepartments,
                CourseDepartments = data.CourseDepartments
            };
        }
        return data;
    }

    public void Save(AppData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        AcademicDataMigration.Validate(data);
        Directory.CreateDirectory(Path.GetDirectoryName(_dataFilePath)!);
        if (_legacyBackupRequired && File.Exists(_dataFilePath))
        {
            string backup = _dataFilePath + ".pre-structure-v1.bak";
            if (!File.Exists(backup)) File.Copy(_dataFilePath, backup);
        }

        string json = JsonSerializer.Serialize(data, _jsonOptions);
        string temporaryPath = _dataFilePath + ".tmp";

        try
        {
            File.WriteAllText(temporaryPath, json);

            if (File.Exists(_dataFilePath))
            {
                File.Replace(
                    temporaryPath,
                    _dataFilePath,
                    destinationBackupFileName: null);
            }
            else
            {
                File.Move(temporaryPath, _dataFilePath);
            }
            _legacyBackupRequired = false;
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }
    }
}