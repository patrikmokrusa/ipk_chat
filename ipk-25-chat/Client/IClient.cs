namespace ipk_25_chat.Client;

public interface IClient
{
    void Start();

    void SendMessage(string message);
}