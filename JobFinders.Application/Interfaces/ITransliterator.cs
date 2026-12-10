using JobFinders.Domain.Models;

namespace JobFinders.Application.Interfaces
{
    public interface ITransliterator
    {
        public string Transliterate(string? word, JobFinderSetting? setting);
    }
}
