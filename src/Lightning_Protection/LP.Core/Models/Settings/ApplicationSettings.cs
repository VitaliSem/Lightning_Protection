namespace LP.Core.Models.Settings
{
    public class ApplicationSettings
    {
        public string Language { get; set; }

        public static ApplicationSettings CreateDefault()
        {
            return new ApplicationSettings
            {
                Language = LanguageOption.RussianCode,
            };
        }

        public ApplicationSettings Clone()
        {
            return (ApplicationSettings)MemberwiseClone();
        }

        public override bool Equals(object obj)
        {
            return obj is ApplicationSettings other && string.Equals(Language, other.Language);
        }

        public override int GetHashCode()
        {
            return Language == null ? 0 : Language.GetHashCode();
        }
    }
}
