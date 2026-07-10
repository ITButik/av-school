namespace AvSchool.Domain.Entities;

/// <summary>Single-row marker used to recognize a genuine AV School backup file and reject
/// corrupt/incompatible files during restore, without ever touching the live database.</summary>
public class AppMetadata
{
    public int Id { get; set; }
    public string SchemaMarker { get; set; } = "AvSchool";
    public int SchemaVersion { get; set; }
}
