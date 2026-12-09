using System;
using System.Collections.Generic;
using System.Linq;

namespace LP.Core.Models.Settings
{
    public class LanguageOption
    {
        public const string RussianCode = "ru-RU";
        public const string EnglishCode = "en-US";

        public static IReadOnlyList<LanguageOption> All { get; } = new[]
        {
            new LanguageOption(RussianCode, "Русский"),
            new LanguageOption(EnglishCode, "English"),
        };

        public string Code { get; }
        public string DisplayName { get; }

        public LanguageOption(string code, string displayName)
        {
            Code = code;
            DisplayName = displayName;
        }

        public static LanguageOption Find(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                return null;

            return All.FirstOrDefault(o => string.Equals(o.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public override string ToString() => DisplayName;
    }
}
