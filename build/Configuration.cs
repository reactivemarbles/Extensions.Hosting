using System.ComponentModel;
using Nuke.Common.Tooling;

namespace Extensions.Hosting.Build;

[TypeConverter(typeof(TypeConverter<Configuration>))]
public class Configuration : Enumeration
{
    public static readonly Configuration Debug = new() { Value = nameof(Debug) };
    public static readonly Configuration Release = new() { Value = nameof(Release) };

    public static implicit operator string(Configuration configuration) =>
        configuration?.Value;

    public static string FromConfiguration(Configuration configuration) =>
        configuration?.Value;
}
