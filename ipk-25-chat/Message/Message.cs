

using ipk_25_chat.Enums.MessageEnums;
using System.Linq.Expressions;

namespace ipk_25_chat.Message;

public class Message
{
    public MessageTypes Type = MessageTypes.NoMessage;
    public string? DisplayName;
    public bool? ReplyValue;
    public string? Secret;
    public string? MessageContent;
    public string? ChannelId;
    public string? UserName;

    private string _message;

    public Message(ProtocolType protocol, string? message)
    {
        if (message == null) // empty message
        {
            Type = MessageTypes.NoMessage;
            _message = "";
            return;
        }

        _message = protocol == ProtocolType.Udp ? TranslateMsgToString(message) : message;
        //ParseMessage(message);
    }

    private string TranslateMsgToString(string message)
    {
        throw new NotImplementedException();
    }

    public void ParseMessage()
    {
        var parts = _message.Split(" ");
        Type = GetType(parts[0]);

        switch (Type)
        {
            case MessageTypes.Err:
                MessageContent = GetMessageContent((parts[0].Length +
                                                    parts[1].Length +
                                                    parts[2].Length +
                                                    parts[3].Length + 4), _message); // 4 is for spaces
                break;
            
            case MessageTypes.Reply:
                if (parts[1] == "OK")
                {
                    ReplyValue = true;
                    MessageContent = GetMessageContent(12, _message); // 12 is len for "REPLY OK is "
                }
                else if (parts[1] == "NOK")
                {
                    ReplyValue = false;
                    MessageContent = GetMessageContent(13, _message); // 13 is len for "REPLY NOK is "
                }
                else SetToMalformed();
                break;

            case MessageTypes.Auth:
                UserName = parts[1];
                DisplayName = parts[3];
                Secret = TrimBackSlashRN(parts[5]);
                break;

            case MessageTypes.Join:
                ChannelId = parts[1];
                DisplayName = TrimBackSlashRN(parts[3]);
                break;

            case MessageTypes.Msg:
                DisplayName = parts[2];
                MessageContent = GetMessageContent((parts[0].Length +
                                                    parts[1].Length +
                                                    parts[2].Length +
                                                    parts[3].Length + 4), _message); // 4 is for spaces
                break;

            case MessageTypes.Bye:
                DisplayName = TrimBackSlashRN(parts[2]);
                break;

            case MessageTypes.Confirm:
                throw new NotImplementedException("UDP not implemented");

            case MessageTypes.Ping:
                throw new NotImplementedException("UDP not implemented");
            
        }
    }

    public string CreateTcpMessage(string str, string? displayName = "ForgotToSetName")
    {
        var parts = str.Split(" ");
        string ret = "";
        switch (parts[0])
        {
            case "/auth":
                if (parts.Length != 4)
                {
                    Type = MessageTypes.Malformed;
                    Console.WriteLine("Bad AUTH command.");
                }

                // TODO: check if username, display name and  is valid

                UserName = parts[1];
                DisplayName = parts[3];
                Secret = parts[2];
                Type = MessageTypes.Auth;
                ret = "AUTH " + UserName + " AS " + DisplayName + " USING " + Secret;

                // /auth {Username} {Secret} {DisplayName}
                break;

            case "/join":

                // /join {ChannelID}
                break;

            case "/rename":
                Type = MessageTypes.Rename;
                DisplayName = parts[1];

                // /rename {NewDisplayName}
                break;

            case "/help":
                break;

            case "/bye":
                Type = MessageTypes.Bye;
                break;

            default:

                Type = MessageTypes.Msg;
                DisplayName = displayName;
                MessageContent = str;
                ret = "MSG FROM " + DisplayName + " IS " + str + "\r\n";

                // normal message
                break;
        }
        Console.Error.WriteLine("TCP MESSAGE CREATED: " + ret);
        _message = ret;
        return ret;
    }

    private string GetMessageContent(int msgStart, string msg)
    {
        string ret = "";
        for (int i = msgStart; i < msg.Length -2; i++)
        {
            ret += msg[i];
        }

        return ret;
    }
    private static string TrimBackSlashRN(string str) => str.Substring(0, str.Length - 2);
    private MessageTypes GetType(string s)
    {
        switch (s)
        {
            case "ERR":
                return MessageTypes.Err;
            case "REPLY":
                return MessageTypes.Reply;
            case "AUTH":
                return MessageTypes.Auth;
            case "JOIN":
                return MessageTypes.Join;
            case "MSG":
                return MessageTypes.Msg;
            case "BYE":
                return MessageTypes.Bye;
            case "CONFIRM":
                return MessageTypes.Confirm;
            case "PING":
                return MessageTypes.Ping;
            default:
                return MessageTypes.Malformed;
        }
    }

    public string CreateByeMessage(string displayName)
    {
        Type = MessageTypes.Bye;
        DisplayName = displayName;
        _message = "BYE FROM " + displayName + "\r\n";
        return _message;
    }

    public bool ValidateMessage()
    {
        throw new NotImplementedException("Validation not implemented");
    }

    private void SetToMalformed()
    {
        Type = MessageTypes.Malformed;
    }


}