namespace Chatbot;

public class ChatTurn
{
    public string Role { get; }      // "system", "user" veya "assistant"
    public string Content { get; }
    public DateTime Time { get; } = DateTime.Now;

    public ChatTurn(string role, string content)
    {
        Role = role;
        Content = content;
    }
}