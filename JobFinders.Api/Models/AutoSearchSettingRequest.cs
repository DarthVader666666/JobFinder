using System.ComponentModel.DataAnnotations;

namespace JobFinders.Api.Models
{
    public class AutoSearchSettingRequest
    {
        public int? DaysSpan { get; set; }
        [Required(AllowEmptyStrings = false)]
        public string? Speciality { get; set; }
        public string? Location { get; set; }
        [MinLength(1)]
        public string[]? Sources { get; set; }
        public bool Enabled { get; set; }
    }
}
