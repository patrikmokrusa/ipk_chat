using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace ipk_25_chat;

class Program
{
    static void Main(string[] args)
    {

        var client = new Client.UdpClient("anton5.fit.vutbr.cz", 4567, 250, 3);
        //var client = new Client.TcpClient("anton5.fit.vutbr.cz", 4567);

        var t = client.Start();
        Console.Error.WriteLine("Client task started");

        var sigintReceived = false;


        Console.CancelKeyPress += (_, ea) =>
        {
            Console.WriteLine("Received SIGINT (Ctrl+C)");
            client.Stop();

            // Tell .NET to not terminate the process
            ea.Cancel = true;

            sigintReceived = true;
            Console.Error.WriteLine("Gracefully stopping client.");

        };

        t.Wait();
        

    }
}
