namespace Nexid.Bio.Domain;

/// <summary>Keeps at most N templates per position: the oldest are evicted when a new one is enrolled.</summary>
public static class TemplateRetention
{
    public static IReadOnlyList<BiometricTemplate> SelectEvictions(IEnumerable<BiometricTemplate> existing, BiometricPositionDomain position, int maxTemplatesPerPosition)
    {
        ArgumentNullException.ThrowIfNull(existing);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTemplatesPerPosition, 1);
        var samePosition = existing.Where(t => t.Position == position).OrderBy(t => t.CreatedAt).ToList();
        var overflow = samePosition.Count - (maxTemplatesPerPosition - 1);
        return overflow > 0 ? samePosition.Take(overflow).ToArray() : [];
    }
}
