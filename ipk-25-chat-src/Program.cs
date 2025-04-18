
using CommandLine;
using ipk_25_chat.Client;

namespace ipk_25_chat;

class Program
{
    static void Main(string[] args)
    {

        var argOpts = new Options();
        var result = Parser.Default.ParseArguments<Options>(args).WithParsed(parsed => argOpts = parsed);
        if (result.Tag == ParserResultType.NotParsed)
        {
            Console.WriteLine("ERROR: Failed to parse arguments.");
            Environment.Exit(1);
        }
        if (argOpts.Server == null)
        {
            Console.WriteLine("ERROR: Server not specified.");
            Environment.Exit(1);
        }

        var p = argOpts.Protocol;
        if (p == null || (p != "tcp" && p != "udp"))
        {
            Console.WriteLine("ERROR: Not valid protocol.");
            Environment.Exit(1);
        }

        if (argOpts.Logging)
        {
            var date = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            Console.Error.WriteLine("Logging information can be found in \"Logging\" repository\n");
            Console.SetError(new StreamWriter($"Logging/{date}_Logging.Err.txt"));  
        }

        IClient client;
        if (p == "tcp")
        {
            client = new TcpClient(argOpts.Server, argOpts.Port);
        }
        else client = new UdpClient(argOpts.Server, argOpts.Port, argOpts.Timeout, argOpts.RetryCount);

        var t = client.Start();
        Console.Error.WriteLine("Client task started");


        Console.CancelKeyPress += (_, ea) =>
        {
            Console.Error.WriteLine("Received SIGINT (Ctrl+C)");
            client.Stop();
            Console.Error.WriteLine("Gracefully stopped client.");
            Console.Error.Close();
        };

        t.Wait();
        Console.Error.Close();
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

        [Option('l', "logging", HelpText = "Enable logging to a file", Default = false)]
        public bool Logging { get; set; }
    }
}
