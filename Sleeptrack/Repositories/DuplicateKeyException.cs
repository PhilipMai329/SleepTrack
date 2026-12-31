namespace Sleeptrack.Repositories
{
    /// <summary>Doublon refusé par un index unique.</summary>
    public class DuplicateKeyException : Exception
    {
        public DuplicateKeyException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
        }
    }
}
