
using CommandLine;
using System.Runtime.InteropServices;
using ipk_25_chat.Client;

namespace ipk_25_chat;

class Program
{
    static void Main(string[] args)
    {

        var opts = new Options();
        var result = Parser.Default.ParseArguments<Options>(args).WithParsed(parsed => opts = parsed);
        if (result.Tag == ParserResultType.NotParsed)
        {
            Console.Error.WriteLine("ERROR: Failed to parse arguments.");
            Environment.Exit(1);
        }
        if (opts.Server == null)
        {
            Console.Error.WriteLine("ERROR: Server not specified.");
            Environment.Exit(1);
        }

        var p = opts.Protocol;
        if (p == null || (p != "tcp" && p != "udp"))
        {
            Console.Error.WriteLine("ERROR: Not valid protocol.");
            Environment.Exit(1);
        }

        IClient client;
        if (p == "tcp")
        {
            client = new TcpClient(opts.Server, opts.Port);
        }
        else client = new UdpClient(opts.Server, opts.Port, opts.Timeout, opts.RetryCount);

        var t = client.Start();
        Console.Error.WriteLine("Client task started");


        Console.CancelKeyPress += (_, ea) =>
        {
            Console.WriteLine("Received SIGINT (Ctrl+C)");
            client.Stop();
            Console.WriteLine("Gracefully stopping client.");
        };

        t.Wait();
    }

    public class Options
    {
        [Option('t', "protocol", HelpText = "Name of a protocol to use while talking to the server. (tcp/udp)", Default = null)]
        public string? Protocol { get; set; }

        [Option('s', "server", HelpText = "Chat server Hostname or ip.")]
        public string? Server { get; set; }

        [Option('p', "port", HelpText = "Server port.")]
        public int Port { get; set; }

        [Option('d', "delay", HelpText = "Udp confirmation timeout in ms.", Default = 250)]
        public int Timeout { get; set; }

        [Option('r', "retransmissions", HelpText = "Maximum number of Udp retransmissions.", Default = 3)]
        public int RetryCount { get; set; }
    }
}
