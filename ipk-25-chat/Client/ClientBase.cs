
using ipk_25_chat.Enums.MessageEnums;
using ProtocolType = ipk_25_chat.Enums.MessageEnums.ProtocolType;

namespace ipk_25_chat.Client;

public abstract class ClientBase : IClient
{
    
    protected Message.Message LastServerMessage = new(ProtocolType.Tcp);
    protected string DisplayName = "GREGORY";
    protected bool IsRunning;
    protected Automata.Automata Automata = new();
    protected bool ByeSentFlag;

    public async Task Start()
    {
        IsRunning = true;
        await Task.Run(Work);

    }

    public void Stop()
    {
        IsRunning = false;
        HandleLastBye();
        ByeSentFlag = true;
    }

    protected abstract void HandleLastBye();



    protected abstract void Work();
    public abstract void SendMessage(string message);

    protected Task StartReader()
    {
        
        var task = Task.Run(ReadMessage);
        Console.Error.WriteLine("Reader thread started");
        return task;
    }

    protected abstract void ReadMessage();

    protected void OutputMessageToUser(Message.Message msg)
    {
        if (msg.Type == MessageTypes.Msg)
        {
            Console.WriteLine(msg.DisplayName + ": " + msg.MessageContent);
        }
        else if (msg.Type == MessageTypes.Reply)
        {
            if ((bool)msg.ReplyValue!)
            {
                Console.WriteLine("Action Success: " + msg.MessageContent);
            }
            else
            {
                Console.WriteLine("Action Failure: " + msg.MessageContent);
            }
        }
        else if (msg.Type == MessageTypes.Err)
        {
            Console.WriteLine("ERROR FROM " + msg.DisplayName + ": " + msg.MessageContent);
        }
        
    }

}