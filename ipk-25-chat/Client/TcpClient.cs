using System.Net;
using System.Net.Sockets;
using System.Text;
using ipk_25_chat.Enums.Automata;
using ipk_25_chat.Enums.MessageEnums;
using ProtocolType = ipk_25_chat.Enums.MessageEnums.ProtocolType;

namespace ipk_25_chat.Client;

public class TcpClient(string serverIp, int serverPort) : IClient
{
    private Thread? _clientThread;
    private Thread? _readerThread;
    private NetworkStream? _stream;
    private Message.Message _lastServerMessage = new Message.Message(ProtocolType.Tcp, null);
    private string _displayName = "GREGORY";

    private bool _isRunning;
    private Automata.Automata _automata = new Automata.Automata();
    
    public void Start()
    {
        _clientThread = new Thread(new ThreadStart(Work));
        _clientThread.Start();
        _isRunning = true;

    }
    private void Work()
    {
        var hostIp = Dns.GetHostEntry(serverIp).AddressList[0];
        Console.Error.WriteLine(hostIp.ToString());
        Console.Error.WriteLine(serverIp);
        var client = new System.Net.Sockets.TcpClient(hostIp.ToString(), serverPort);
        Console.Error.WriteLine("Connected to server.");
        _stream = client.GetStream();
        StartReader();

        while (_isRunning)
        {
            if (_automata.State == States.End) break;
            var msg = Console.ReadLine();
            Console.Error.WriteLine("\n\n\ninput: " + msg);

            try
            {
                SendMessage(msg);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("Error while writing to server: " + e.Message);
            }
        }

        //SendByeMessage();
        client.Close();
    }

    public void SendMessage(string message)
    {
        using var writer = new StreamWriter(_stream!, Encoding.ASCII);
        //writer.AutoFlush = true;
        var msg = new Message.Message(ProtocolType.Tcp, null);

        var strToSend = msg.CreateTcpMessage(message, _displayName);
        if (msg.Type == MessageTypes.NoMessage)
        {
            Console.WriteLine("Inputted msg not expected");
            return;
        }
        if (msg.Type == MessageTypes.Malformed)
        {
             Console.WriteLine("Malformed msg inputted");
             return;
        }
        if (msg.Type == MessageTypes.Bye) _isRunning = false;
        if (msg.Type == MessageTypes.Rename)
        {
            _displayName = msg.DisplayName;
            return;
        }

        if (msg.Type != _automata.ExpectedMessageType 
            &&
            !(_automata.State == States.Open && msg.Type == MessageTypes.Msg))
        {
            Console.Error.WriteLine("SEND MESSAGE: Unexpected message type: " + msg.Type);
            return;
        }
        if (_automata.State == States.End) return;

        writer.WriteLine(strToSend);

        

        // TODO: if msg rename -> set display name + set initially
    }

    private void SendByeMessage()
    {
        using var writer = new StreamWriter(_stream!, Encoding.ASCII);
        //writer.AutoFlush = true;
        var msg = new Message.Message(ProtocolType.Tcp, null);
        var msgStr = msg.CreateByeMessage(_displayName);

        writer.WriteLine(msgStr);
    }

    private void StartReader()
    {
        _readerThread = new Thread(new ThreadStart(ReadMessage));
        _readerThread.Start();
        Console.Error.WriteLine("Reader thread started");
    }

    private void SetDisplayName(string name)
    {
        _displayName = name;
    }

    private void ReadMessage()
    {
        while (_isRunning)
        {
            using var reader = new StreamReader(_stream!, Encoding.ASCII);
            string response = "";

            try
            {
                response = ReadLoop(reader);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("Error reading from server: " + e.Message);
                _isRunning = false;
                break;
            }

            Console.Error.WriteLine("RECIEVED MSG: " + response);

            var toParse = new Message.Message(ProtocolType.Tcp, response);
            toParse.ParseMessage();
            _lastServerMessage = toParse;
            _automata.NextState(_lastServerMessage);
            Thread.Sleep(1000);
        }
    }

    private string ReadLoop(StreamReader reader)
    {
        string response = "";
        while (reader.Peek() != -1)
        {
            var line = reader.ReadLine();
            if (line == " ") continue;
            response += line;
        }
        return response;
    }

}