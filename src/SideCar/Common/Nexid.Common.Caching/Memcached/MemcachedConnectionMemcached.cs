using System.Buffers;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Nexid.Common.Caching.Memcached;

/// <summary>One TCP (optionally TLS) connection to a Memcached node, speaking the text protocol.</summary>
public sealed class MemcachedConnectionMemcached : IAsyncDisposable
{
    private readonly TcpClient _tcp;
    private readonly Stream _stream;
    private readonly byte[] _buffer = new byte[16 * 1024];
    private int _start;
    private int _end;

    private MemcachedConnectionMemcached(TcpClient tcp, Stream stream)
    {
        _tcp = tcp;
        _stream = stream;
    }

    public static async Task<MemcachedConnectionMemcached> OpenAsync(string host, int port, MemcachedTlsMemcached? tls, CancellationToken ct)
    {
        var tcp = new TcpClient { NoDelay = true };
        try
        {
            await tcp.ConnectAsync(host, port, ct).ConfigureAwait(false);
            Stream stream = tcp.GetStream();
            if (tls is not null)
            {
                var ssl = new SslStream(stream, leaveInnerStreamOpen: false, tls.Validate);
                await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
                {
                    TargetHost = tls.ServerName ?? host,
                    EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13,
                    CertificateRevocationCheckMode = X509RevocationMode.NoCheck,
                }, ct).ConfigureAwait(false);
                stream = ssl;
            }
            return new MemcachedConnectionMemcached(tcp, stream);
        }
        catch
        {
            tcp.Dispose();
            throw;
        }
    }

    public async Task WriteAsync(string command, ReadOnlyMemory<byte> data, CancellationToken ct)
    {
        var head = Encoding.ASCII.GetBytes(command + "\r\n");
        await _stream.WriteAsync(head, ct).ConfigureAwait(false);
        if (!data.IsEmpty)
        {
            await _stream.WriteAsync(data, ct).ConfigureAwait(false);
            await _stream.WriteAsync("\r\n"u8.ToArray(), ct).ConfigureAwait(false);
        }
        await _stream.FlushAsync(ct).ConfigureAwait(false);
    }

    /// <summary>Reads one CRLF-terminated line (without the CRLF).</summary>
    public async Task<string> ReadLineAsync(CancellationToken ct)
    {
        var line = new ArrayBufferWriter<byte>(128);
        while (true)
        {
            for (var i = _start; i < _end; i++)
            {
                if (_buffer[i] != (byte)'\n') continue;
                var length = i - _start;
                line.Write(_buffer.AsSpan(_start, length));
                _start = i + 1;
                var span = line.WrittenSpan;
                if (span.Length > 0 && span[^1] == (byte)'\r') span = span[..^1];
                return Encoding.ASCII.GetString(span);
            }
            line.Write(_buffer.AsSpan(_start, _end - _start));
            if (line.WrittenCount > 64 * 1024) throw new IOException("Memcached response line too long.");
            await FillAsync(ct).ConfigureAwait(false);
        }
    }

    /// <summary>Reads exactly <paramref name="count"/> bytes followed by CRLF.</summary>
    public async Task<byte[]> ReadBlockAsync(int count, CancellationToken ct)
    {
        var result = new byte[count];
        var copied = 0;
        while (copied < count)
        {
            if (_start == _end) await FillAsync(ct).ConfigureAwait(false);
            var n = Math.Min(count - copied, _end - _start);
            Buffer.BlockCopy(_buffer, _start, result, copied, n);
            _start += n;
            copied += n;
        }
        var crlf = await ReadLineAsync(ct).ConfigureAwait(false);
        if (crlf.Length != 0) throw new IOException("Malformed Memcached data block.");
        return result;
    }

    private async Task FillAsync(CancellationToken ct)
    {
        _start = 0;
        _end = await _stream.ReadAsync(_buffer, ct).ConfigureAwait(false);
        if (_end == 0) throw new IOException("Memcached closed the connection.");
    }

    public ValueTask DisposeAsync()
    {
        _stream.Dispose();
        _tcp.Dispose();
        return ValueTask.CompletedTask;
    }
}
