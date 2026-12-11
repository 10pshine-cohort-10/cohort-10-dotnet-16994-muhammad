using System.Reflection;
using Serilog.Core;
using Serilog.Events;

namespace TaskManagement.Api.Logging;

public sealed class SensitiveDataDestructuringPolicy : IDestructuringPolicy
{
    private static readonly HashSet<string> SensitiveNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Password",
        "PasswordHash",
        "Token",
        "AccessToken",
        "RefreshToken",
        "Authorization"
    };

    public bool TryDestructure(
        object value,
        ILogEventPropertyValueFactory propertyValueFactory,
        out LogEventPropertyValue result)
    {
        result = null!;

        if (value is string or ValueType)
        {
            return false;
        }

        var type = value.GetType();
        if (type.Namespace?.StartsWith("System", StringComparison.Ordinal) == true)
        {
            return false;
        }

        var properties = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .Where(property => property.CanRead && property.GetIndexParameters().Length == 0)
            .ToArray();

        if (properties.Length == 0 || !properties.Any(property => SensitiveNames.Contains(property.Name)))
        {
            return false;
        }

        var structureProperties = properties.Select(property =>
        {
            var propertyValue = SensitiveNames.Contains(property.Name)
                ? propertyValueFactory.CreatePropertyValue("***")
                : propertyValueFactory.CreatePropertyValue(property.GetValue(value), destructureObjects: true);

            return new LogEventProperty(property.Name, propertyValue);
        });

        result = new StructureValue(structureProperties, type.Name);
        return true;
    }
}
