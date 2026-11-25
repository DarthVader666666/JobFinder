namespace JobFinders.Api.Models
{
    public class AutoSearchSettingResponse
    {
        public int? DaysSpan { get; set; }
        public string? Speciality { get; set; }
        public string? Location { get; set; }
        public string[]? Sources { get; set; }
        public bool Enabled { get; set; }
    }
}
