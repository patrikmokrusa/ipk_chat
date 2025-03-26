using System.Net;

namespace ipk_25_chat;

class Program
{
    static void Main(string[] args)
    {

        //Dns.GetHostAddresses("anton5.fit.vutbr.cz");
        //var client = new Client.TcpClient("anton5.fit.vutbr.cz", 4567);
        var client = new Client.UdpClient("anton5.fit.vutbr.cz", 4567, 250, 3);

        client.Start();

        //Console.WriteLine("input started.");
        //while (true)
        //{
        //    var msg = Console.ReadLine();
        //    Console.WriteLine("\n\n\ninput: " + msg);
        //    //msg = msg.Trim('\n');
        //    client.SendMessage(msg);
        //}

    }
}
