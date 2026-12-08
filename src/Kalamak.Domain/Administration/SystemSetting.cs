using Kalamak.Domain.Common;

namespace Kalamak.Domain.Administration;

public sealed class SystemSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public bool IsPublic { get; set; }
}
