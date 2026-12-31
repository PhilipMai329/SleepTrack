namespace Sleeptrack.Services
{
    /// <summary>Contrat des textes de l'interface.</summary>
    public interface ITextService
    {
        TextsDto GetTexts();
    }

    public class TextsDto
    {
        public string Language { get; set; } = "";
        public Dictionary<string, string> Texts { get; set; } = new();
    }
}
