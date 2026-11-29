namespace FreqSweeper.Models;

public enum MessageType
{
    Success, Warning, Error
}

public sealed record Message(MessageType MessageType, string Text);