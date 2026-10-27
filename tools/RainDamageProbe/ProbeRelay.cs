using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

/// <summary>Opt-in diagnostic transport to a private host; sampling never waits for the network.</summary>
internal sealed class ProbeRelay : IDisposable
{
    private readonly Channel<string> queue = Channel.CreateBounded<string>(new BoundedChannelOptions(1024) { FullMode = BoundedChannelFullMode.DropOldest, SingleReader = true });
    private readonly HttpClient client = new () { Timeout = TimeSpan.FromSeconds(2) };
    private readonly Uri destination;
    private readonly Task worker;
    private int disposed;
    public long SentRecords;

    public ProbeRelay(string address)
    {
        this.destination = new Uri(address, UriKind.Absolute);
        if (this.destination.Scheme != "http" || !IPAddress.TryParse(this.destination.Host, out var ip) || !IsPrivate(ip))
            throw new ArgumentException("Le relais doit etre une adresse HTTP privee ou de bouclage.");
        this.worker = Task.Run(this.Send);
    }

    public void Publish(string record) => this.queue.Writer.TryWrite(record);

    public void Dispose()
    {
        if (Interlocked.Exchange(ref this.disposed, 1) != 0) return;
        this.queue.Writer.TryComplete();
        this.worker.Wait(TimeSpan.FromSeconds(5));
        this.client.Dispose();
    }

    private static bool IsPrivate(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return true;
        var bytes = address.GetAddressBytes();
        return bytes.Length == 4 && (bytes[0] == 10 || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) || (bytes[0] == 192 && bytes[1] == 168));
    }

    private async Task Send()
    {
        long lastWarning = 0;
        while (await this.queue.Reader.WaitToReadAsync())
        {
            var batch = new List<string>();
            while (batch.Count < 20 && this.queue.Reader.TryRead(out var record)) batch.Add(record);
            try
            {
                using var content = new StringContent("[" + string.Join(",", batch) + "]", Encoding.UTF8, "application/json");
                using var response = await this.client.PostAsync(this.destination, content);
                response.EnsureSuccessStatusCode();
                Interlocked.Add(ref this.SentRecords, batch.Count);
            }
            catch (Exception error) when (error is HttpRequestException or TaskCanceledException or ObjectDisposedException)
            {
                long now = Environment.TickCount64;
                if (lastWarning == 0 || now - lastWarning >= 10000)
                {
                    Console.WriteLine("Relais indisponible ; le fichier local continue d'etre enregistre.");
                    lastWarning = now;
                }
            }
            await Task.Delay(100);
        }
    }
}
