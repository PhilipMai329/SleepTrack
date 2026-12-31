namespace Sleeptrack.Dtos
{
    /// <summary>DTO de la mascotte.</summary>
    public class MascotDto
    {
        public string Id { get; set; } = "";
        public string Key { get; set; } = "";
        public string Label { get; set; } = "";
        public string Message { get; set; } = "";
        public MascotDrawingDto Drawing { get; set; } = new();
    }

    public class MascotDrawingDto
    {
        public double EyeHeight { get; set; }
        public double BagsOpacity { get; set; }
        public double CheekOpacity { get; set; }
        public string MouthPath { get; set; } = "";
        public string MouthFill { get; set; } = "none";
        public double HeadOffset { get; set; }
        public double HatX { get; set; }
        public double HatY { get; set; }
        public double HatAngle { get; set; }
        public double SmallZOpacity { get; set; }
        public double BigZOpacity { get; set; }
        public double SparkOpacity { get; set; }
    }
}
