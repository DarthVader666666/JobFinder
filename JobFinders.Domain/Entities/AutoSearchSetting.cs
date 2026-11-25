namespace JobFinders.Domain.Entities
{
    public class AutoSearchSetting
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int? DaysSpan { get; set; }
        public string? Speciality { get; set; }
        public string? Location { get; set; }
        public string[]? Sources { get; set; }
        public DateTime? NextSearchDate { get; set; }
        public bool Enabled { get; set; } = false;
        public virtual User? User { get; set; }
    }
}
