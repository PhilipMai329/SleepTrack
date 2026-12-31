using System.Globalization;
using System.Text;

namespace Sleeptrack.Services
{
    /// <summary>Choix des rubriques par mots-clés.</summary>
    public static class AssistantKeywordMatcher
    {
        private static readonly Dictionary<string, string[]> Keywords = new()
        {
            ["Scores"] = ["score", "puntuacion", "puntaje", "duree", "duration", "duracion", "qualite", "quality",
                "calidad", "regularite", "regularity", "regularidad", "calcul", "calcula"],
            ["Habits"] = ["habitude", "habit", "habito", "cafe", "coffee", "alcool", "alcohol", "ecran", "screen",
                "pantalla", "exercice", "exercise", "ejercicio", "sport", "stress", "estres"],
            ["Reports"] = ["rapport", "report", "informe", "pdf", "resume", "summary", "resumen", "tendance", "trend",
                "tendencia", "recommandation", "recommendation", "recomendacion"],
            ["Credits"] = ["credit", "acheter", "achat", "buy", "purchase", "comprar", "compra", "payer", "paie", "pay",
                "pago", "stripe", "prix", "price", "precio", "carte", "card", "tarjeta", "commande", "order", "pedido",
                "solde", "balance", "saldo"],
            ["Mascot"] = ["mascotte", "mascot", "mascota", "chat", "cat", "gato", "personnage", "character", "personaje"],
            ["Languages"] = ["langue", "language", "idioma", "francais", "french", "frances", "anglais", "english",
                "ingles", "espagnol", "spanish", "espanol", "tradu", "translat"],
            ["Account"] = ["compte", "account", "cuenta", "inscri", "regist", "connexion", "connecter", "login",
                "iniciar", "sesion", "admin", "confidentialite", "privacy", "privacidad", "profil"],
            ["Security"] = ["authentifi", "authenticat", "autentica", "2fa", "code", "codigo", "passe", "password",
                "contrasena", "oubli", "forgot", "olvid", "reinitialis", "reset", "restablec", "securite", "security",
                "seguridad"],
            ["Data"] = ["supprim", "delete", "deletion", "eliminar", "borrar", "export", "donnee", "data", "datos",
                "rgpd", "gdpr"],
            ["Content"] = ["article", "articulo", "equipement", "equipment", "equipo", "materiel", "produit", "product",
                "producto", "conseil", "advice", "consejo"]
        };

        private static readonly string[] Medical = ["medic", "traitement", "treatment", "tratamiento", "diagnos",
            "maladie", "disease", "enfermedad", "symptom", "sintoma", "docteur", "doctor", "medecin", "pilule", "pill",
            "somnifere", "insomni", "apnee", "apnea"];

        private static readonly char[] Separators = [' ', '\t', '\r', '\n', '.', ',', ';', ':', '!', '?', '¿', '¡',
            '\'', '’', '"', '(', ')', '-', '/'];

        public static List<string> SelectTopics(string question, IEnumerable<string> topicIds)
        {
            var words = Normalize(question).Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            if (words.Any(word => Medical.Any(term => word.StartsWith(term, StringComparison.Ordinal))))
            {
                return [];
            }

            return topicIds
                .Where(Keywords.ContainsKey)
                .Select(id => (Id: id, Hits: Keywords[id].Count(keyword => words.Any(word => word.StartsWith(keyword, StringComparison.Ordinal)))))
                .Where(topic => topic.Hits > 0)
                .OrderByDescending(topic => topic.Hits)
                .Take(3)
                .Select(topic => topic.Id)
                .ToList();
        }

        private static string Normalize(string text)
        {
            var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (var character in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(character);
                }
            }
            return builder.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}
