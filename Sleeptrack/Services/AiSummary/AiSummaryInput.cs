namespace Sleeptrack.Services
{
    /// <summary>Données envoyées au résumé IA.</summary>
    public class AiSummaryInput
    {
        public string Language { get; init; } = "fr";
        public Dictionary<string, double> Figures { get; init; } = new();
        public string Trend { get; init; } = "None";
        public List<string> Recommendations { get; init; } = new();
    }
}
