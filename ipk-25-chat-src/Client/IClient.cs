namespace ipk_25_chat.Client;

public interface IClient
{
    Task Start();
    void Stop();

    void SendMessage(string message);
}