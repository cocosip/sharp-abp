using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace SharpAbp.Abp.OpenTelemetry.Exporter.Otlp;

internal sealed class TestOtlpHttpCollector : IDisposable
{
    private readonly TcpListener _listener;

    public TestOtlpHttpCollector()
    {
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        RequestLineTask = AcceptRequestAsync();
    }

    public int Port { get; }

    public Task<string?> RequestLineTask { get; }

    private async Task<string?> AcceptRequestAsync()
    {
        using var client = await _listener.AcceptTcpClientAsync();
        using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII, false, 1024, leaveOpen: true);

        var requestLine = await reader.ReadLineAsync();
        while (!string.IsNullOrEmpty(await reader.ReadLineAsync()))
        {
        }

        var response = Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
        await stream.WriteAsync(response);
        await stream.FlushAsync();

        return requestLine;
    }

    public void Dispose()
    {
        _listener.Stop();
    }
}
