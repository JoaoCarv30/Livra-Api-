namespace Integration.EmailSender
{
    public class EmailOptions
    {
        public const string EmailOptionKey = "EmailOptions";

        public string? From { get; set; }
        public string? Bcc { get; set; }
        public string? Host { get; set; }
        public string? CredencialUser { get; set; }
        public string? CredencialPassword { get; set; }
        public int Port { get; set; }
        public bool UseDefaultCredentials { get; set; }
        public bool EnableSsl { get; set; } = true;
    }
}
