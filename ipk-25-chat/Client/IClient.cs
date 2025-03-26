namespace ipk_25_chat.Client;

public interface IClient
{
    void Start();
    void Stop();

    void SendMessage(string message);
}