namespace SmashArena.BusinessLogic.Dtos.Email
{
    public class EmailMessageDto
    {
        public List<string> To { get; set; } = [];

        public List<string> Cc { get; set; } = [];

        public List<string> Bcc { get; set; } = [];

        public string Subject { get; set; } = string.Empty;

        public string HtmlBody { get; set; } = string.Empty;

        public List<EmailAttachmentDto> Attachments { get; set; } = [];
    }

    public class EmailAttachmentDto
    {
        public string FileName { get; set; } = string.Empty;

        public string ContentType { get; set; } = "application/octet-stream";

        public byte[] Content { get; set; } = [];
    }
}
