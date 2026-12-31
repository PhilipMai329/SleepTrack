namespace Sleeptrack.Services
{
    /// <summary>Réglages de Groq.</summary>
    public class GroqOptions
    {
        public bool Enabled { get; set; }
        public string ApiKey { get; set; } = "";
        public string Model { get; set; } = "openai/gpt-oss-120b";
        public int TimeoutSeconds { get; set; } = 15;
    }
}
