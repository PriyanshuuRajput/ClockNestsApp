using System.Net.Mail;
using System.Text.Json.Serialization;

namespace ClockNestsApp.MVVM.ViewModels.EmailModels
{
    public class EmailDetails
    {
        public enum EmailToOptions
        {
            AsSpecified = 1,
            Support,
            Sales,
            SupportAndSender
        }

        public string From { get; set; }

        public string To { get; set; }

        public string? Subject { get; set; }

        public string Body { get; set; }

        public bool IsBodyHtml { get; set; }

        public EmailToOptions EmailToOption { get; set; }

        public List<string> ImageCollection { get; set; }

        public string ImagePath { get; set; }
        [JsonIgnore] // for System.Text.Json
        public List<Attachment> Attachments { get; set; }

        public List<byte[]> AttachmentBytes { get; set; }

        public List<EmailFileAttachmentDetails> EmailFileAttachmentDetails { get; set; }

        public EmailDetails()
        {
            ImageCollection = new List<string>();
            Attachments = new List<Attachment>();
            AttachmentBytes = new List<byte[]>();
            EmailFileAttachmentDetails = new List<EmailFileAttachmentDetails>();
        }
    }
}
