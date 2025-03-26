using System.Net;
using System.Text;
using ipk_25_chat.Enums.Automata;
using ipk_25_chat.Enums.MessageEnums;
using ProtocolType = ipk_25_chat.Enums.MessageEnums.ProtocolType;

namespace ipk_25_chat.Client;

public class UdpClient(string serverIp, int serverPort, int timeout, int retryCount) : ClientBase
{
    private ushort _messageIdCounter;
    private System.Net.Sockets.UdpClient? _client;
    private IPEndPoint? _endPoint;
    private IPAddress? _hostIp;
    private ushort? _confirmedMessageId;
    private bool _byeSentFlag;
    protected override void Work()
    {
        _hostIp = Dns.GetHostEntry(serverIp).AddressList[0];
        Console.Error.WriteLine(_hostIp.ToString());
        Console.Error.WriteLine(serverIp);
        _client = new System.Net.Sockets.UdpClient(6969);
        //_client.Client.ReceiveTimeout = timeout;
        //_client.Connect(hostIp.ToString(), serverPort);
        _endPoint = new IPEndPoint(_hostIp, serverPort);
        Console.Error.WriteLine("Connected to server.");
        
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
            if (msg == null) continue;

            try
            {
                SendMessage(msg);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("Error while writing to server: " + e.Message);
            }
        }

        // TODO: HANDLE SEND BYE

        Console.Error.WriteLine("CLOSING CLIENT");
        _client.Close();
    }

    public override void SendMessage(string message)
    {
        var msg = new Message.Message(ProtocolType.Udp);

        var ToSend = msg.CreateUdpMessage(message, _messageIdCounter, DisplayName);
        if (msg.Type == MessageTypes.Auth) DisplayName = msg.DisplayName!;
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

        if (msg.Type == MessageTypes.Bye)
        {
            IsRunning = false;
            _byeSentFlag = true;
        }
        if (msg.Type == MessageTypes.Rename)
        {
            DisplayName = msg.DisplayName!;
            Console.WriteLine("Name successfully changed to: " + DisplayName);

            return;
        }

        if (msg.Type != Automata.ExpectedMessageType
            &&
            !(Automata.State == States.Open && msg.Type == MessageTypes.Msg)
            &&
            msg.Type != MessageTypes.Bye)
        {
            Console.Error.WriteLine("SEND MESSAGE: Unexpected message type: " + msg.Type);
            return;
        }
        if (Automata.State == States.End) return;
        if (msg.Type == MessageTypes.Join) Automata.GoToJoinState();



        int retryCnt = 0;
        do
        {
            _client.Send(ToSend, ToSend.Length, _endPoint);
            Thread.Sleep(timeout);


            if (retryCnt > retryCount)
            {
                IsRunning = false;
                break;    
            }
            retryCnt++;

            //while (Timer < timeout || _confirmedMessageId != _messageIdCounter){} // wait for confirm


        } while (_confirmedMessageId != _messageIdCounter);
        
        _messageIdCounter++;
    }


    protected override void ReadMessage()
    {
        var universalPortEndPoint = new IPEndPoint(_hostIp, 0);
        while (IsRunning)
        {
            byte[] response;
            try
            {
                response = _client.Receive(ref universalPortEndPoint);
                Console.WriteLine("READING FROM PORT: " + universalPortEndPoint.Port);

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

            if (universalPortEndPoint.Port != _endPoint.Port)
            {
                _endPoint = universalPortEndPoint;
            }

            var toParse = new Message.Message(ProtocolType.Udp, null , response);
            toParse.ParseByteArray();
            LastServerMessage = toParse;

            if (toParse.Type == MessageTypes.Confirm)
            {
                Console.Error.WriteLine("READER: Confirm received.");
                _confirmedMessageId = toParse.RefMessageId;
                continue; // don't change state when receiving confirm
            }

            Console.Error.WriteLine("READER RECEIVED: " + Encoding.ASCII.GetString(response));
            SendConfirm(toParse.MessageId);
            Console.Error.WriteLine("READER: Confirm sent.");
            if (toParse.Type == MessageTypes.Ping) continue; // don't change state on ping


            Automata.NextState(LastServerMessage);

            if (Automata.State == States.End)
            {
                IsRunning = false;
                Console.Error.WriteLine("READER: End state detected.");
                break;
            }
        }
    }

    private void SendConfirm(ushort? refMessageId)
    {
        ushort tmp;
        if (refMessageId == null)
        {
            Console.Error.WriteLine("SEND CONFIRM: NULL IN MSG ID.");
            tmp = 0;
        }
        else tmp = (ushort)refMessageId;


            var msg = new Message.Message(ProtocolType.Udp);
        var toSend = msg.CreateUdpConfirmMessage(tmp);
        _client.Send(toSend, _endPoint);

    }

}