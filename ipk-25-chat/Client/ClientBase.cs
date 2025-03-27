
using ProtocolType = ipk_25_chat.Enums.MessageEnums.ProtocolType;

namespace ipk_25_chat.Client;

public abstract class ClientBase : IClient
{
    
    protected Message.Message LastServerMessage = new(ProtocolType.Tcp);
    protected string DisplayName = "GREGORY";
    protected bool IsRunning;
    protected Automata.Automata Automata = new();
    protected CancellationTokenSource CancelInputTokenSource = new();

    public async Task Start()
    {
        IsRunning = true;
        await Task.Run(Work);

    }

    public void Stop()
    {
        IsRunning = false;
        CancelInputTokenSource.Cancel();
    }

    protected abstract void Work();
    public abstract void SendMessage(string message);

    protected Task StartReader()
    {
        
        var task = Task.Run(ReadMessage);
        Console.Error.WriteLine("Reader thread started");
        return task;
    }

    protected abstract void ReadMessage();

}