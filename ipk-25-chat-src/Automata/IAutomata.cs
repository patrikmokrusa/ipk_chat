using ipk_25_chat.Enums.MessageEnums;

namespace ipk_25_chat.Automata;

public interface IAutomata
{
    MessageTypes NextState(Message.Message inMsg) // checks if the reply is valid and changes state
        ;
}