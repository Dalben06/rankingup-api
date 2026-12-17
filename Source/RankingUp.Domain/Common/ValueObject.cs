namespace RankingUp.Domain.Common
{
    /// <summary>A concept defined only by its values (tech plan decision 2): two value objects with equal components are equal.</summary>
    public abstract class ValueObject
    {
        protected abstract IEnumerable<object?> GetEqualityComponents();

        public override bool Equals(object? obj)
        {
            if (obj is null || obj.GetType() != GetType())
                return false;

            return GetEqualityComponents().SequenceEqual(((ValueObject)obj).GetEqualityComponents());
        }

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (var component in GetEqualityComponents())
                hash.Add(component);
            return hash.ToHashCode();
        }

        public static bool operator ==(ValueObject? a, ValueObject? b) => a is null ? b is null : a.Equals(b);

        public static bool operator !=(ValueObject? a, ValueObject? b) => !(a == b);
    }
}
