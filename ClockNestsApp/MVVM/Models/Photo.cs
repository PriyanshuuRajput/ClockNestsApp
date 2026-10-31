using System;
using System.Collections.Generic;
using System.Text;

namespace ClockNestsApp.MVVM.Models
{
    public class Photo
    {
        public int Id { get; set; }

        public byte[] Photo1 { get; set; } = null!;

        public string? Description { get; set; }

        public virtual ICollection<User> Users { get; set; } = new List<User>();
    }
}
