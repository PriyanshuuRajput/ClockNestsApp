namespace ClockNestsApp.MVVM.Models.MobileAppModels
{
    public class UserMobileAppAccess
    {
        public int UserId { get; set; }

        public int MobileAppAccessTypeId { get; set; }

        public bool? ReadOnly { get; set; }

        public int UpdatedByUserId { get; set; }

        public DateTime UpdatedDate { get; set; }

        public virtual MobileAppAccessType MobileAppAccessType { get; set; } = null!;

        public virtual User UpdatedByUser { get; set; } = null!;

        public virtual User User { get; set; } = null!;
    }
}
