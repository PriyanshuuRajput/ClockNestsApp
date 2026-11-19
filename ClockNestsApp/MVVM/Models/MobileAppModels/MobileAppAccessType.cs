namespace ClockNestsApp.MVVM.Models.MobileAppModels
{
    public class MobileAppAccessType
    {
        public int Id { get; set; }

        public string Name { get; set; } = null!;

        public string Description { get; set; } = null!;

        public virtual ICollection<UserMobileAppAccess> UserMobileAppAccesses { get; set; } = new List<UserMobileAppAccess>();
    }
}
