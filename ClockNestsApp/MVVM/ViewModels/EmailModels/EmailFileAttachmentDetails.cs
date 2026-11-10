using System;
using System.Collections.Generic;
using System.Text;

namespace ClockNestsApp.MVVM.ViewModels.EmailModels
{
    public class EmailFileAttachmentDetails
    {
        public string FileName { get; set; }

        public byte[] FileBytes { get; set; }
    }
}
