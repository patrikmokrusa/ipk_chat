using System.Diagnostics;
using System.Net;
using System.Text;
using ipk_25_chat.Enums.Automata;
using ipk_25_chat.Enums.MessageEnums;
using ProtocolType = ipk_25_chat.Enums.MessageEnums.ProtocolType;

namespace ipk_25_chat.Client;

public class UdpClient(string serverIp, int serverPort, int timeout, int retryCount) : ClientBase
{
    private ushort _messageIdCounter;
    private readonly System.Net.Sockets.UdpClient _client = new(0);
    private IPEndPoint? _endPoint;
    private readonly IPAddress _hostIp = Dns.GetHostEntry(serverIp).AddressList[0];
    private ushort? _confirmedMessageId;
    
    protected override void Work()
    {
        PrintClientInfo();

        _endPoint = new IPEndPoint(_hostIp, serverPort);
        Console.Error.WriteLine("Connected to server.");
        
        StartReader();
        Console.Error.WriteLine("Starting to read.");
        while (IsRunning)
        {
            if (Automata.State == States.End)
            {
                Console.Error.WriteLine("WORK: End state detected.");
                IsRunning = false;
                break;
            }

            
            Console.Error.WriteLine("Waiting for input.");
            
            var msg = Console.ReadLine();

            Console.Error.WriteLine("Read input got: " + msg);
            if (msg == null) Console.Error.WriteLine("READ ASYNC got result: null");


            if (msg == null)
            {
                Stop();
                Console.Error.WriteLine("CTRL + D");
                continue;
            }

            try
            {
                SendMessage(msg);
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("Error while sending message to server: " + e.Message);
            }
        }

        if (!ByeSentFlag)
        {
            HandleLastBye();
            ByeSentFlag = true;
        }

        Console.Error.WriteLine("CLOSING CLIENT");
        _client.Close();
        _client.Dispose();
    }

    public void PrintClientInfo()
    {
        Console.Error.WriteLine("UDP client Started Work.");
        Console.Error.WriteLine("Target: " + serverIp);
        Console.Error.WriteLine("Target Dns entry: " + _hostIp);
        Console.Error.WriteLine("Target port: " + serverPort);
        Console.Error.WriteLine("Timeout: " + timeout);
        Console.Error.WriteLine("Retry count: " + retryCount + '\n');
    }

    public override void SendMessage(string message)
    {
        var msg = new Message.Message(ProtocolType.Udp);
        byte[] toSend;
        try
        {
            toSend = msg.CreateUdpMessage(message, _messageIdCounter, DisplayName);
        }
        catch (Exception e)
        {
            Console.WriteLine("ERROR: Message could not be parsed. " + e.Message);
            return;
        }
        
        if (msg.Type == MessageTypes.Auth) DisplayName = msg.DisplayName!;
        if (msg.Type == MessageTypes.NoMessage)
        {
            Console.WriteLine("ERROR: Inputted msg not expected");
            return;
        }
        if (msg.Type == MessageTypes.Malformed)
        {
            Console.WriteLine("ERROR: Malformed msg inputted");
            return;
        }
        if (msg.Type == MessageTypes.Command) return;
        if (msg.Type == MessageTypes.Bye)
        {
            IsRunning = false;
            ByeSentFlag = true;
            if (_messageIdCounter == 0)
            {
                Console.Error.WriteLine("NOT SENDING BYE, BECAUSE IT IS THE FIRST MESSAGE");
                return;
            }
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
            Console.WriteLine("ERROR: Unexpected message type: " + msg.Type + ", Expected: " + Automata.ExpectedMessageType + ".");
            return;
        }
        if (Automata.State == States.End) return;
        if (msg.Type == MessageTypes.Join) Automata.GoToJoinState();


        var sw = new Stopwatch();
        
        int retryCnt = 0;
        while (_confirmedMessageId != _messageIdCounter)
        {
            Console.Error.WriteLine("SEND: Trying to send.");
            _client.Send(toSend, toSend.Length, _endPoint);

            sw.Reset();
            sw.Start();
            retryCnt++;

            if (retryCnt >= retryCount)
            {
                IsRunning = false;
                Console.WriteLine("ERROR: Confirmation of a sent UDP message timed out");
                Environment.ExitCode = -2;
                break;
            }

            while (sw.ElapsedMilliseconds <= timeout &&
                   _confirmedMessageId != _messageIdCounter)
            {
                Thread.Sleep(1);
                /* wait for confirm */
            }

        }
        _messageIdCounter++;
        WaitForReply(msg);
    }

    private void WaitForReply(Message.Message msg)
    {
        if (msg.Type == MessageTypes.Auth || msg.Type == MessageTypes.Join)
        {
            Console.Error.WriteLine("WAITING FOR REPLY FOR: " + msg.Type);
            var sw = new Stopwatch();
            sw.Reset();
            sw.Start();

            while (LastServerMessage.Type != MessageTypes.Reply)
            {
                Thread.Sleep(1);
                if (sw.ElapsedMilliseconds >= timeout * retryCount)
                {
                    Console.WriteLine("ERROR: Reply timeout.");
                    Stop();
                    break;
                }
            }
            Console.Error.WriteLine("REPLY RECEIVED: " + LastServerMessage.Type);
        }
    }


    protected override void ReadMessage()
    {
        var universalPortEndPoint = new IPEndPoint(_hostIp, 0);
        while (IsRunning || !ByeSentFlag)
        {
            byte[] response;
            try
            {
                response = _client.Receive(ref universalPortEndPoint);
                Console.Error.WriteLine("READING FROM PORT: " + universalPortEndPoint.Port);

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

            if (universalPortEndPoint.Port != _endPoint!.Port)
            {
                var newEndpoint = new IPEndPoint(_hostIp, universalPortEndPoint.Port);
                _endPoint = newEndpoint;
            }

            var toParse = new Message.Message(ProtocolType.Udp, null , response);

            try
            {
                toParse.ParseByteArray();
            }
            catch (Exception e)
            {
                Console.Error.WriteLine("FAILED TO PARSE MSG: " + e.Message);
                if (_endPoint.Port != 0)
                {
                    Console.WriteLine("ERROR: Malformed message received");
                }
                SendErr(_messageIdCounter, "Failed to parse message.");
                Environment.ExitCode = -1;
                IsRunning = false; 
                toParse.SetToMalformed();
                SendConfirm(toParse.MessageId);

                break;
            }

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

            OutputMessageToUser(LastServerMessage);

            if (Automata.State == States.End)
            {
                IsRunning = false;

                Console.Error.WriteLine("READER: End state detected.");
                if (LastServerMessage.Type == MessageTypes.Bye)
                {
                    Console.WriteLine("ERROR: Received bye message from server.");
                    Environment.Exit(2);
                }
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

    private void SendErr(ushort messageId, string errMsg)
    {
        var msg = new Message.Message(ProtocolType.Udp);
        var toSend = msg.CreateUdpErrMessage(messageId, errMsg, DisplayName);
        _client.Send(toSend, _endPoint);
    }

    protected override void HandleLastBye()
    {
        SendMessage("/bye");
    }

}