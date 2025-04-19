using ipk_25_chat.Enums.Automata;
using ipk_25_chat.Enums.MessageEnums;


namespace ipk_25_chat.Automata;

public class Automata : IAutomata
{
    public States State = States.Auth;
    public MessageTypes ExpectedMessageType = MessageTypes.Auth;

    public MessageTypes NextState(Message.Message inMsg) // checks if the reply is valid and changes state
    {
        var ret = MessageTypes.NoMessage;
        switch (State)
        {
            case States.Start:
                if (IsErrOrBye(inMsg)) State = States.End;
                else if (IsNoMessage(inMsg))
                {
                    State = States.Auth;
                    ret = MessageTypes.Auth;
                }
                else EPrintAndGoToEndState(inMsg, State);
                break;

            case States.Auth:
                if (IsErrOrBye(inMsg)) State = States.End;
                else if (inMsg.Type == MessageTypes.Msg) State = States.End;
                else if (inMsg.Type == MessageTypes.Reply &&
                         inMsg.ReplyValue == false) ret = MessageTypes.Auth;
                else if (inMsg.Type == MessageTypes.Reply &&
                         inMsg.ReplyValue == true) State = States.Open;
                else EPrintAndGoToEndState(inMsg, State);
                break;

            case States.Open:
                if (IsErrOrBye(inMsg)) State = States.End;
                else if (inMsg.Type == MessageTypes.Reply)
                {
                    State = States.End;
                    ret = MessageTypes.Err;
                }
                else if (inMsg.Type == MessageTypes.Msg) State = States.Open;
                else if (inMsg.Type == MessageTypes.Join) State = States.Join;
                else EPrintAndGoToEndState(inMsg, State);
                    // allowed to send messages in open or join state
                ExpectedMessageType = MessageTypes.Join;
                break;

            case States.Join:
                if (IsErrOrBye(inMsg)) State = States.End;
                else if (inMsg.Type == MessageTypes.Msg) State = States.Join;
                else if (inMsg.Type == MessageTypes.Reply) State = States.Open;
                else EPrintAndGoToEndState(inMsg, State);

                ExpectedMessageType = MessageTypes.Join;
                break;

            case States.End:

                break;
        }

        Console.Error.WriteLine("   AUTOMATA: NEW State: " + State);
        return ret;
    }

    private void EPrintAndGoToEndState(Message.Message inMsg, States state)
    {
        var msgEnum = Enum.GetName(typeof(MessageTypes), inMsg.Type);
        var stateEmum = Enum.GetName(typeof(States), state);
        Console.Error.WriteLine("AUTOMATA: Unexpected message type: " + msgEnum + " in state: " + stateEmum);
        State = States.End;
    }

    public bool GoToJoinState() // when user decides to join channel
    {
        if (State == States.Open)
        {
            State = States.Join;
            return true;
        }
        return false;
    }

    private bool IsErrOrBye(Message.Message msg) => msg.Type is MessageTypes.Err or MessageTypes.Bye;

    private bool IsNoMessage(Message.Message msg) => msg.Type == MessageTypes.NoMessage;

}