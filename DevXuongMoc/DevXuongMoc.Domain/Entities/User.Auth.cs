using System.Text.Json.Serialization;

namespace DevXuongMoc.Domain.Entities;

public partial class User
{
    public string? FullName { get; set; }
    public string? NormalizedEmail { get; set; }
    public string? RoleName { get; set; }
    [JsonIgnore] public string? PasswordHash { get; set; }
    [JsonIgnore] public string? SecurityStamp { get; set; }
    [JsonIgnore] public string? ConcurrencyStamp { get; set; }
    public int AccessFailedCount { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public bool LockoutEnabled { get; set; }
    public bool MustChangePassword { get; set; }
}
