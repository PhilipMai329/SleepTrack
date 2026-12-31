using System.Globalization;
using Microsoft.Extensions.Localization;
using Sleeptrack.Resources;

namespace Sleeptrack.Services
{
    /// <summary>Textes traduits de l'interface.</summary>
    public class TextService : ITextService
    {
        private readonly IStringLocalizer<SharedResource> _localizer;

        public TextService(IStringLocalizer<SharedResource> localizer) => _localizer = localizer;

        public TextsDto GetTexts()
        {
            var texts = _localizer.GetAllStrings(includeParentCultures: true)
                .GroupBy(text => text.Name)
                .ToDictionary(group => group.Key, group => group.First().Value);

            return new TextsDto
            {
                Language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
                Texts = texts
            };
        }
    }
}
