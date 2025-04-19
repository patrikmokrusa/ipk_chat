using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using ipk_25_chat.Enums.Automata;
using ipk_25_chat.Enums.MessageEnums;
using ProtocolType = ipk_25_chat.Enums.MessageEnums.ProtocolType;

namespace ipk_25_chat.Client;

public class TcpClient(string serverIp, int serverPort) : ClientBase
{
    private NetworkStream? _stream;
    protected override void Work()
    {
        Console.Error.WriteLine("TCP client Started Work.");
        var hostIp = Dns.GetHostEntry(serverIp).AddressList[0];
        Console.Error.WriteLine("Target: " + serverIp);
        Console.Error.WriteLine("Target Dns entry: " + hostIp);
        Console.Error.WriteLine("Target port: " + serverPort + '\n');

        var client = new System.Net.Sockets.TcpClient(hostIp.ToString(), serverPort);

        Console.Error.WriteLine("Connected to server.");
        _stream = client.GetStream();
        StartReader();

        while (IsRunning)
        {
            if (Automata.State == States.End)
            {
                Console.Error.WriteLine("WORK: End state detected.");
                IsRunning = false;
                break;
            }

            var msg = Console.ReadLine();

            try
            {
                if (msg != null) SendMessage(msg);
                else
                {
                    Console.Error.WriteLine("CTRL + D");
                    Stop();
                }
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("Error while writing to server: " + e.Message);
            }
        }

        if (!ByeSentFlag)
        {
            HandleLastBye();
        }

        Console.Error.WriteLine("CLOSING CLIENT");
        //client.Close();
        client.Dispose();
    }

    public override void SendMessage(string message)
    {
        var writer = new StreamWriter(_stream!, Encoding.ASCII);
        writer.AutoFlush = true;
        var msg = new Message.Message(ProtocolType.Tcp);
        string strToSend;

        try
        {
            strToSend = msg.CreateTcpMessage(message, DisplayName);
        }
        catch (Exception e)
        {
            Console.WriteLine("ERROR: Message could not be parsed. " + e.Message);
            return;
        }
        
        if (msg.Type == MessageTypes.NoMessage)
        {
            Console.WriteLine("ERROR: Inputted msg not recognized");
            return;
        }
        if (msg.Type == MessageTypes.Malformed)
        {
             Console.WriteLine("ERROR: Malformed msg inputted");
             return;
        }
        if (msg.Type == MessageTypes.Command) return;
        if (msg.Type == MessageTypes.Auth) DisplayName = msg.DisplayName!;
        if (msg.Type == MessageTypes.Bye)
        {
            IsRunning = false;
            ByeSentFlag = true;
        }
        if (msg.Type == MessageTypes.Rename)
        {
            DisplayName = msg.DisplayName!;
            Console.WriteLine("SUCCESS: Name successfully changed to: " + DisplayName);

            return;
        }

        if (msg.Type != Automata.ExpectedMessageType 
            &&
            !(Automata.State == States.Open && msg.Type == MessageTypes.Msg)
            &&
            msg.Type != MessageTypes.Bye)
        {
            Console.Error.WriteLine("SEND MESSAGE: Unexpected message type: " + msg.Type);
            Console.WriteLine("ERROR: Unexpected message type: " + msg.Type);
            return;
        }
        if (Automata.State == States.End) return;
        if (msg.Type == MessageTypes.Join) Automata.GoToJoinState();
        writer.WriteLine(strToSend);

    }


    protected override void ReadMessage()
    {
        while (IsRunning)
        {
            var reader = new StreamReader(_stream!, Encoding.ASCII);
            string response;

            try
            {
                response = reader.ReadLine() ?? throw new InvalidOperationException("READER: read null");
                
            }
            catch (Exception e)
            {
                if (IsRunning)
                {
                    Console.Error.WriteLine("Error reading from server: " + e.Message);
                    IsRunning = false;

                }
                break;
            }

            Console.Error.WriteLine("READER RECEIVED: " + response);

            var toParse = new Message.Message(ProtocolType.Tcp, response);
            try
            {
                toParse.ParseMessage();
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("FAILED TO PARSE MSG: " + e.Message);
                Console.WriteLine("ERROR: Malformed message received");
                try
                {
                    SendError("Malformed message received.");
                }
                catch (Exception ex)
                {
                    Console.Error.WriteLine("Failed to send error message: " + ex.Message);
                }

                Environment.ExitCode = -1;
                IsRunning = false;

                toParse.SetToMalformed();
            }

            
            
            LastServerMessage = toParse;
            Automata.NextState(LastServerMessage);

            OutputMessageToUser(LastServerMessage);

            if (Automata.State == States.End)
            {
                Console.Error.WriteLine("READER: End state detected.");
                if (toParse.Type == MessageTypes.Malformed)
                {
                    Console.WriteLine("ERROR: Malformed message recieved.");
                    SendError("Malformed message recieved.");
                }
                Stop();
                break;
            }
            
        }
    }

    protected override void HandleLastBye()
    {
        SendMessage("/bye");
        ByeSentFlag = true;
        Environment.ExitCode = 0;
    }

    private void SendError(string message)
    {
        var writer = new StreamWriter(_stream!, Encoding.ASCII);
        writer.AutoFlush = true;
        var msg = new Message.Message(ProtocolType.Tcp);

        var toSend = msg.CreateTcpErrorMessage(message, DisplayName);

        writer.WriteLine(toSend);

    }



}