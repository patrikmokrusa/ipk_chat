using System;
using ipk_25_chat.Enums.MessageEnums;


namespace ipk_25_chat.Message;

public class Message
{
    private bool _linuxEndLine = true;

    public MessageTypes Type = MessageTypes.NoMessage;
    public string? DisplayName;
    public bool? ReplyValue;
    public string? Secret;
    public string? MessageContent;
    public string? ChannelId;
    public string? UserName;

    public ushort? MessageId;
    public ushort? RefMessageId;

    private string? _message;
    private byte[]? _byteMessage;

    public Message(ProtocolType protocol, string? message = null, byte[]? byteMessage = null)
    {
        if (message == null && byteMessage == null)
        {
            _byteMessage = [0x00];
            _message = "";
            Type = MessageTypes.NoMessage;
            return;
        }

        if (protocol == ProtocolType.Tcp) _message = message;
        if (protocol == ProtocolType.Udp) _byteMessage = byteMessage;

    }

    public void ParseByteArray()
    {
        if (_byteMessage == null) throw new NullReferenceException("NO BYTE ARRAY TO PARSE!");
        var message = _byteMessage;
        Type = GetByteType(message[0]);

        // magic numbers in indexes are header byte lengths check docs
        switch (Type)
        {
            case MessageTypes.Err:
                MessageId = BitConverter.ToUInt16([message[2], message[1]], 0);
                DisplayName = GetByteMessageContent(3, message);
                MessageContent = GetByteMessageContent(3, message, 2); 
                break;

            case MessageTypes.Reply:
                MessageId = BitConverter.ToUInt16([message[2], message[1]], 0);
                RefMessageId = BitConverter.ToUInt16([message[5], message[4]], 0);
                if (message[3] == 0x01)
                {
                    ReplyValue = true;
                    MessageContent = GetByteMessageContent(6, message); 
                }
                else if (message[3] == 0x00)
                {
                    ReplyValue = false;
                    MessageContent = GetByteMessageContent(6, message); 
                }
                else SetToMalformed();
                break;

            case MessageTypes.Auth:
                MessageId = BitConverter.ToUInt16([message[2], message[1]], 0);
                UserName = GetByteMessageContent(3, message);
                DisplayName = GetByteMessageContent(3, message, 2);
                Secret = GetByteMessageContent(3, message, 3);
                break;

            case MessageTypes.Join:
                MessageId = BitConverter.ToUInt16([message[2], message[1]], 0);
                ChannelId = GetByteMessageContent(3, message);
                DisplayName = GetByteMessageContent(3, message, 2);
                break;

            case MessageTypes.Msg:
                MessageId = BitConverter.ToUInt16([message[2], message[1]], 0);
                DisplayName = GetByteMessageContent(3, message);
                MessageContent = GetByteMessageContent(3, message, 2);
                break;

            case MessageTypes.Bye:
                MessageId = BitConverter.ToUInt16([message[2], message[1]], 0);
                DisplayName = GetByteMessageContent(3, message);
                break;

            case MessageTypes.Confirm:
                RefMessageId = BitConverter.ToUInt16([message[2], message[1]], 0);
                // nothing to parse in confirm
                break;

            case MessageTypes.Ping:
                MessageId = BitConverter.ToUInt16([message[2], message[1]], 0);
                // nothing to parse in ping
                break;

            default:
                throw new Exception("MESSAGE: TRIED TO PARSE UNKNOWN MESSAGE TYPE");
        }
    }

    public void ParseMessage()
    {
        if (_message == null) throw new NullReferenceException("NO MESSAGE TO PARSE!");

        var parts = _message.Split(" ");
        Type = GetType(parts[0]);

        switch (Type)
        {
            case MessageTypes.Err:
                DisplayName = parts[2];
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
                Secret = TrimBackSlashRn(parts[5]);
                break;

            case MessageTypes.Join:
                ChannelId = parts[1];
                DisplayName = TrimBackSlashRn(parts[3]);
                break;

            case MessageTypes.Msg:
                DisplayName = parts[2];
                MessageContent = GetMessageContent((parts[0].Length +
                                                    parts[1].Length +
                                                    parts[2].Length +
                                                    parts[3].Length + 4), _message); // 4 is for spaces
                break;

            case MessageTypes.Bye:
                DisplayName = TrimBackSlashRn(parts[2]);
                break;

            case MessageTypes.Confirm:
                throw new NotImplementedException("UDP not implemented");

            case MessageTypes.Ping:
                throw new NotImplementedException("UDP not implemented");

            
        }
    }

    public byte[] CreateUdpMessage(string str, ushort messageId, string? displayName = "ForgotToSetName")
    {
        if (str == null) throw new NullReferenceException("NO MESSAGE TO PARSE! GOT EMPTY MESSAGE");
        var parts = str.Split(" ");
        byte[] ret = new byte[1];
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

                ret = CreateUdpAuthMessage(messageId);

                CheckLenght(20, UserName);
                if (!CheckAlphaDigit(UserName))
                {
                    Console.WriteLine("ERROR: Username can only contain alphanumeric characters, _ and -");
                    Type = MessageTypes.Command;
                }
                CheckLenght(20, DisplayName);
                CheckLenght(128, Secret);
                if (!CheckAlphaDigit(Secret))
                {
                    Console.WriteLine("ERROR: Secret can only contain alphanumeric characters, _ and -");
                    Type = MessageTypes.Command;
                }
                // /auth {Username} {Secret} {DisplayName}
                break;

            case "/join":

                ChannelId = parts[1];
                DisplayName = displayName;
                Type = MessageTypes.Join;
                ret = CreateUdpJoinMessage(messageId);

                CheckLenght(20, ChannelId);
                if (!CheckAlphaDigit(ChannelId))
                {
                    Console.WriteLine("ERROR: ChannelID can only contain alphanumeric characters, _ and -");
                    Type = MessageTypes.Command;
                }
                CheckLenght(20, DisplayName);
                // /join {ChannelID}
                break;

            case "/rename":
                Type = MessageTypes.Rename;
                DisplayName = parts[1];

                CheckLenght(20, DisplayName);

                // /rename {NewDisplayName}
                break;

            case "/help":
                Console.WriteLine("HELP: available user commands");
                Console.WriteLine(" /auth {Username} {Secret} {DisplayName}");
                Console.WriteLine(" /join {ChannelID}");
                Console.WriteLine(" /rename {NewDisplayName}");
                Console.WriteLine(" /bye");
                Type = MessageTypes.Command;
                break;

            case "/bye":
                Type = MessageTypes.Bye;
                DisplayName ??= displayName;

                ret = CreateUdpByeMessage(messageId);
                break;

            default:
                Type = MessageTypes.Msg;
                DisplayName = displayName;
                MessageContent = str;

                if (str == "")
                {
                    Type = MessageTypes.Malformed;
                    //return "MALFORMED";
                }
                if (MessageContent[0] == '/')
                {
                    Type = MessageTypes.Malformed;
                    Console.WriteLine("ERROR: Unrecognized command.");
                }


                ret = CreateUdpMsgMessage(messageId);

                CheckLenght(600000, MessageContent);
                // normal message
                break;
        }
        Console.Error.WriteLine("UDP MESSAGE CREATED: " + BitConverter.ToString(ret, 0));
        _byteMessage= ret;
        return ret;
    }

    private byte[] CreateUdpMsgMessage(ushort messageId)
    {
        var len = 3 + DisplayName!.Length + 1 + MessageContent!.Length + 1;
        var ret = new byte[len];
        ret[0] = 0x04;
        var msgId = BitConverter.GetBytes(messageId);
        ret[1] = msgId[1];
        ret[2] = msgId[0];
        var i = 3;
        foreach (var b in GetVarLenMsgBytes(DisplayName))
        {
            ret[i] = b;
            i++;
        }
        foreach (var b in GetVarLenMsgBytes(MessageContent))
        {
            ret[i] = b;
            i++;
        }
        return ret;
    }

    private byte[] CreateUdpAuthMessage(ushort messageId)
    {
        var len = 3 + UserName!.Length + 1 + DisplayName!.Length + 1 + Secret!.Length + 1;
        var ret = new byte[len];
        ret[0] = 0x02;
        var msgId = BitConverter.GetBytes(messageId);
        ret[1] = msgId[1];
        ret[2] = msgId[0];

        var i = 3;
        foreach (var b in GetVarLenMsgBytes(UserName))
        {
            ret[i] = b;
            i++;
        }

        foreach (var b in GetVarLenMsgBytes(DisplayName))
        {
            ret[i] = b;
            i++;
        }

        foreach (var b in GetVarLenMsgBytes(Secret))
        {
            ret[i] = b;
            i++;
        }

        return ret;
    }

    private byte[] CreateUdpByeMessage(ushort messageId)
    {
        var len = 3 + DisplayName!.Length + 1;
        var ret = new byte[len];
        ret[0] = 0xFF;
        var msgId = BitConverter.GetBytes(messageId);
        ret[1] = msgId[1];
        ret[2] = msgId[0];
        var i = 3;
        foreach (var b in GetVarLenMsgBytes(DisplayName))
        {
            ret[i] = b;
            i++;
        }
        return ret;
    }

    private byte[] CreateUdpJoinMessage(ushort messageId)
    {
        var len = 3 + ChannelId!.Length + 1 + DisplayName!.Length + 1;
        var ret = new byte[len];
        ret[0] = 0x03;
        var msgId = BitConverter.GetBytes(messageId);
        ret[1] = msgId[1];
        ret[2] = msgId[0];
        var i = 3;
        foreach (var b in GetVarLenMsgBytes(ChannelId))
        {
            ret[i] = b;
            i++;
        }
        foreach (var b in GetVarLenMsgBytes(DisplayName))
        {
            ret[i] = b;
            i++;
        }
        return ret;
    }

    public byte[] CreateUdpConfirmMessage(ushort refMsgId)
    {
        RefMessageId = refMsgId;

        var ret = new byte[3];
        ret[0] = 0x00;
        var msgId = BitConverter.GetBytes(refMsgId);
        ret[1] = msgId[1];
        ret[2] = msgId[0];

        _byteMessage = ret;

        return ret;
    }

    public byte[] CreateUdpErrMessage(ushort refMsgId, string errStr, string displayName)
    {
        var len = 3 + displayName.Length + 1 + errStr.Length + 1;
        MessageContent = errStr;
        DisplayName = displayName;
        var ret = new byte[len];
        ret[0] = 0xFE;
        var msgId = BitConverter.GetBytes(refMsgId);
        ret[1] = msgId[1];
        ret[2] = msgId[0];

        var i = 3;
        foreach (var b in GetVarLenMsgBytes(displayName))
        {
            ret[i] = b;
            i++;
        }
        foreach (var b in GetVarLenMsgBytes(errStr))
        {
            ret[i] = b;
            i++;
        }
        _byteMessage = ret;

        return ret;
    }


    private byte[] GetVarLenMsgBytes(string str)
    {
        var ret = new byte[str.Length + 1];
        int i = 0;
        foreach (var c in str)
        {
            ret[i] = (byte)c;
            i++;
        }

        ret[i] = 0x00;
        return ret;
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

                UserName = parts[1];
                DisplayName = parts[3];
                Secret = parts[2];
                Type = MessageTypes.Auth;
                ret = "AUTH " + UserName + " AS " + DisplayName + " USING " + Secret;

                CheckLenght(20, UserName);
                if (!CheckAlphaDigit(UserName))
                {
                    Console.WriteLine("ERROR: Username can only contain alphanumeric characters, _ and -");
                    Type = MessageTypes.Command;
                }
                CheckLenght(20, DisplayName);
                CheckLenght(128, Secret);
                if (!CheckAlphaDigit(Secret))
                {
                    Console.WriteLine("ERROR: Secret can only contain alphanumeric characters, _ and -");
                    Type = MessageTypes.Command;
                }

                // /auth {Username} {Secret} {DisplayName}
                break;

            case "/join":

                ChannelId = parts[1];
                DisplayName = displayName;
                Type = MessageTypes.Join;
                ret = "JOIN " + ChannelId + " AS " + DisplayName;

                CheckLenght(20, ChannelId);
                if (!CheckAlphaDigit(ChannelId))
                {
                    Console.WriteLine("ERROR: ChannelID can only contain alphanumeric characters, _ and -");
                    Type = MessageTypes.Command;
                }
                CheckLenght(20, DisplayName);

                // /join {ChannelID}
                break;

            case "/rename":
                Type = MessageTypes.Rename;
                DisplayName = parts[1];

                CheckLenght(20, DisplayName);

                // /rename {NewDisplayName}
                break;

            case "/help":
                Console.WriteLine("HELP: available user commands");
                Console.WriteLine(" /auth {Username} {Secret} {DisplayName}");
                Console.WriteLine(" /join {ChannelID}");
                Console.WriteLine(" /rename {NewDisplayName}");
                Console.WriteLine(" /bye");
                Type = MessageTypes.Command;
                break;

            case "/bye":
                Type = MessageTypes.Bye;
                ret = "BYE FROM " + displayName;
                break;

            default:

                if (str == "")
                {
                    Type = MessageTypes.Malformed;
                    return "MALFORMED";
                }
                if (str[0] == '/')
                {
                    Type = MessageTypes.Malformed;
                    Console.WriteLine("ERROR: Unrecognized command.");
                    return "MALFORMED";
                }

                Type = MessageTypes.Msg;
                DisplayName = displayName;
                MessageContent = str;
                ret = "MSG FROM " + DisplayName + " IS " + str;

                CheckLenght(600000, MessageContent);

                // normal message
                break;
        }

        if (_linuxEndLine) ret += "\r";
        Console.Error.WriteLine("TCP MESSAGE CREATED: " + ret);
        _message = ret;
        return ret;
    }

    public string CreateTcpErrorMessage(string msgContent, string displayName)
    {
        var ret = "ERR FROM " + displayName + " IS " + msgContent;
        if (_linuxEndLine) ret += "\r";
        Type = MessageTypes.Err;
        DisplayName = displayName;
        MessageContent = msgContent;
        _message = ret;
        return ret;
    }

    private string GetMessageContent(int msgStart, string msg)
    {
        string ret = "";
        for (int i = msgStart; i < msg.Length; i++)
        {
            ret += msg[i];
        }

        return ret;
    }

    private string GetByteMessageContent(int startIndex, byte[] msg, int indexOfData = 1)
    {
        string ret = "";
        int numberOfZeroBytes = 0;
        for (int i = startIndex; i < msg.Length; i++)
        {
            if (msg[i] == 0x00)
            {
                numberOfZeroBytes++;
                if (numberOfZeroBytes == indexOfData) break;
                ret = "";
                continue;
            }

            ret += (char) msg[i];
        }
        return ret;
    }
    private static string TrimBackSlashRn(string str) => str.Substring(0, str.Length - 2);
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

    private MessageTypes GetByteType(byte code)
    {
        switch (code)
        {
            case 0x00:
                return MessageTypes.Confirm;
            case 0x01:
                return MessageTypes.Reply;
            case 0x02:
                return MessageTypes.Auth;
            case 0x03:
                return MessageTypes.Join;
            case 0x04:
                return MessageTypes.Msg;
            case 0xFD:
                return MessageTypes.Ping;
            case 0xFE:
                return MessageTypes.Err;
            case 0xFF:
                return MessageTypes.Bye;
            default:
                return MessageTypes.Malformed;
        }
    }

    public void SetToMalformed()
    {
        Type = MessageTypes.Malformed;
        
    }

    private bool CheckAlphaDigit(string str)
    {
        foreach (var chr in str)
        {
            if (chr >= 48 && chr <= 57) continue;
            if (chr >= 65 && chr <= 90) continue;
            if (chr >= 97 && chr <= 122) continue;
            if (chr == 95) continue; // _
            if (chr == 45) continue; // -
            return false;
        }

        return true;
    }
    private void CheckLenght(int maxLen, string? str)
    {
        if (str == null)
        {
            SetToMalformed();
            return;
        }
        if (str.Length > maxLen)
        {
            Console.WriteLine($"ERROR: \"{str}\" is too long. It needs to be max {maxLen} characters.");
            Type = MessageTypes.Command;
        }
    }

}