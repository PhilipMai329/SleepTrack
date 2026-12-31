namespace Sleeptrack.Services
{
    public class MascotState
    {
        public string Id { get; init; } = "";
        public string Key { get; init; } = "";
        public double EyeHeight { get; init; }
        public double BagsOpacity { get; init; }
        public double CheekOpacity { get; init; }
        public string MouthPath { get; init; } = "";
        public string MouthFill { get; init; } = "none";
        public double HeadOffset { get; init; }
        public double HatX { get; init; }
        public double HatY { get; init; }
        public double HatAngle { get; init; }
        public double SmallZOpacity { get; init; }
        public double BigZOpacity { get; init; }
        public double SparkOpacity { get; init; }
    }

    /// <summary>État de la mascotte.</summary>
    public class MascotService
    {
        public MascotState GetState(int? totalScore)
        {
            if (totalScore == null) return Accueil();
            if (totalScore >= 90) return Radieuse();
            if (totalScore >= 75) return EnForme();
            if (totalScore >= 60) return Correcte();
            if (totalScore >= 40) return Fatiguee();
            return Epuisee();
        }

        private static MascotState Radieuse() => new()
        {
            Id = "radieuse",
            Key = "Radieuse",
            EyeHeight = 9,
            BagsOpacity = 0,
            CheekOpacity = 0.8,
            MouthPath = "M84 126 Q100 144 116 126",
            SparkOpacity = 1
        };

        private static MascotState EnForme() => new()
        {
            Id = "forme",
            Key = "Forme",
            EyeHeight = 8,
            BagsOpacity = 0,
            CheekOpacity = 0.5,
            MouthPath = "M88 128 Q100 138 112 128",
            HatAngle = 4
        };

        private static MascotState Correcte() => new()
        {
            Id = "correcte",
            Key = "Correcte",
            EyeHeight = 6.5,
            BagsOpacity = 0.45,
            CheekOpacity = 0.1,
            MouthPath = "M91 130 L109 130",
            HeadOffset = 1,
            HatAngle = 12
        };

        private static MascotState Fatiguee() => new()
        {
            Id = "fatiguee",
            Key = "Fatiguee",
            EyeHeight = 3.5,
            BagsOpacity = 0.85,
            MouthPath = "M92 128 Q100 146 108 128 Z",
            MouthFill = "#8A5A6A",
            HeadOffset = 4,
            HatX = 2,
            HatY = 2,
            HatAngle = 30,
            SmallZOpacity = 0.9
        };

        private static MascotState Epuisee() => new()
        {
            Id = "epuisee",
            Key = "Epuisee",
            EyeHeight = 1.6,
            BagsOpacity = 1,
            MouthPath = "M92 133 Q100 128 108 133",
            HeadOffset = 8,
            HatX = 5,
            HatY = 8,
            HatAngle = 52,
            SmallZOpacity = 1,
            BigZOpacity = 1
        };

        private static MascotState Accueil() => new()
        {
            Id = "accueil",
            Key = "Accueil",
            EyeHeight = 7,
            BagsOpacity = 0,
            CheekOpacity = 0.2,
            MouthPath = "M90 128 Q100 135 110 128",
            HatAngle = 6
        };
    }
}
