namespace Sleeptrack.Services
{
    /// <summary>Réglages des courriels.</summary>
    public class EmailOptions
    {
        public string FromAddress { get; set; } = "";

        public string FromName { get; set; } = "SleepTrack";

        public SmtpOptions Smtp { get; set; } = new();

        public string PickupDirectory { get; set; } = "";
    }

    public class SmtpOptions
    {
        public string Host { get; set; } = "";

        public int Port { get; set; } = 587;

        public string Security { get; set; } = "StartTls";

        public string Username { get; set; } = "";

        public string Password { get; set; } = "";

        public int TimeoutSeconds { get; set; } = 30;
    }
}
