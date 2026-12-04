using TownCrier.SBCompat.Transport;

if (args.Contains("--version", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine($"{TcrpClient.PluginName} v{TcrpClient.PluginVersion} (ABI v{TcrpFraming.ABIMajor}.{TcrpFraming.ABIMinHostMinor})");
    return 0;
}

var addr = Environment.GetEnvironmentVariable(TcrpFraming.EnvIPCAddr);
var token = Environment.GetEnvironmentVariable(TcrpFraming.EnvIPCToken);
if (string.IsNullOrWhiteSpace(addr) || string.IsNullOrWhiteSpace(token))
{
    Console.Error.WriteLine($"TownCrier.SBCompat must be launched by TownCrier with {TcrpFraming.EnvIPCAddr} and {TcrpFraming.EnvIPCToken} set.");
    return 1;
}

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

await using var client = new TcrpClient(addr, token);
await client.RunAsync(cts.Token);
return 0;
