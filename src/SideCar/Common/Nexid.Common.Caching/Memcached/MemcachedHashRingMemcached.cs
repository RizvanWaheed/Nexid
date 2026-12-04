using System.Security.Cryptography;
using System.Text;

namespace Nexid.Common.Caching.Memcached;

/// <summary>
/// Ketama consistent hashing (160 points per node, MD5), the scheme of libmemcached and most clients: adding or removing a
/// node moves only about 1/n of the keys, and every Nexid service and SDK picks the same node for a key.
/// </summary>
public sealed class MemcachedHashRingMemcached
{
    private readonly uint[] _points;
    private readonly MemcachedNodeMemcached[] _owners;

    public MemcachedHashRingMemcached(IReadOnlyList<MemcachedNodeMemcached> nodes)
    {
        if (nodes.Count == 0) throw new ArgumentException("At least one Memcached node is required.", nameof(nodes));
        var ring = new List<(uint Point, MemcachedNodeMemcached Node)>(nodes.Count * 160);
        foreach (var node in nodes)
            for (var i = 0; i < 40; i++)
            {
                var digest = MD5.HashData(Encoding.ASCII.GetBytes($"{node.Name}-{i}"));
                for (var h = 0; h < 4; h++)
                    ring.Add(((uint)(digest[3 + h * 4] << 24 | digest[2 + h * 4] << 16 | digest[1 + h * 4] << 8 | digest[h * 4]), node));
            }
        ring.Sort((a, b) => a.Point.CompareTo(b.Point));
        _points = ring.Select(r => r.Point).ToArray();
        _owners = ring.Select(r => r.Node).ToArray();
        Nodes = nodes;
    }

    public IReadOnlyList<MemcachedNodeMemcached> Nodes { get; }

    public MemcachedNodeMemcached For(string key)
    {
        var digest = MD5.HashData(Encoding.UTF8.GetBytes(key));
        var hash = (uint)(digest[3] << 24 | digest[2] << 16 | digest[1] << 8 | digest[0]);
        var index = Array.BinarySearch(_points, hash);
        if (index < 0) index = ~index;
        return _owners[index == _points.Length ? 0 : index];
    }
}
