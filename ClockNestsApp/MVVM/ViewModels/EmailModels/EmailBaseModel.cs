using System.ComponentModel.DataAnnotations;

namespace ClockNestsApp.MVVM.ViewModels.EmailModels
{
    public class EmailBaseModel
    {
        [Required]
        [EmailAddress]
        public string To { get; set; }

        [Required]
        [EmailAddress]
        public string From { get; set; }
        public string Subject { get; set; }
    }
}
