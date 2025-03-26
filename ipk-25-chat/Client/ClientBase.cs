using System.Net.Sockets;
using ProtocolType = ipk_25_chat.Enums.MessageEnums.ProtocolType;

namespace ipk_25_chat.Client;

public abstract class ClientBase : IClient
{
    private Thread? _clientThread;
    private Thread? _readerThread;
    protected Message.Message LastServerMessage = new(ProtocolType.Tcp, null);
    protected string DisplayName = "GREGORY";
    protected bool IsRunning;
    protected Automata.Automata Automata = new();

    public void Start()
    {
        _clientThread = new Thread(new ThreadStart(Work));
        _clientThread.Start();
        IsRunning = true;

    }

    public void Stop()
    {
        IsRunning = false;
    }

    protected abstract void Work();
    public abstract void SendMessage(string message);

    protected void StartReader()
    {
        _readerThread = new Thread(new ThreadStart(ReadMessage));
        _readerThread.Start();
        Console.Error.WriteLine("Reader thread started");
    }

    protected abstract void ReadMessage();
    //(string serverIp, int serverPort)
}