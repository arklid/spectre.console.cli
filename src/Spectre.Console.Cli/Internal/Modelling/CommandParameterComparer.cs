namespace Spectre.Console.Cli;

internal static class CommandParameterComparer
{
    public static readonly ByBackingPropertyComparer ByBackingProperty = new ByBackingPropertyComparer();

    public sealed class ByBackingPropertyComparer : IEqualityComparer<CommandParameter?>
    {
        public bool Equals(CommandParameter? x, CommandParameter? y)
        {
            if (x is null || y is null)
            {
                return false;
            }

            if (ReferenceEquals(x, y))
            {
                return true;
            }

            if (x.Property != null && y.Property != null)
            {
                return x.Property.MetadataToken == y.Property.MetadataToken;
            }

            return x.DeclaringType == y.DeclaringType &&
                x.PropertyName.Equals(y.PropertyName, StringComparison.OrdinalIgnoreCase);
        }

        public int GetHashCode(CommandParameter? obj)
        {
            if (obj == null)
            {
                return 0;
            }

            if (obj.Property != null)
            {
                return obj.Property.MetadataToken.GetHashCode();
            }

            unchecked
            {
                var declaringTypeHash = obj.DeclaringType?.GetHashCode() ?? 0;
                var propertyNameHash = StringComparer.OrdinalIgnoreCase.GetHashCode(obj.PropertyName);
                return (declaringTypeHash * 397) ^ propertyNameHash;
            }
        }
    }
}
