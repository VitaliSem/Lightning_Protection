using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using LP.Core.Enums;
using LP.Core.Models.Calculation;
using LP.Core.Models.LightningProtectors.Block;
using LP.UI.Localization;
using LP.UI.Resources;

namespace LP.UI.Tests.Localization;

public class ResourcesTests
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    private static Dictionary<string, string> ReadStrings(CultureInfo culture)
    {
        ResourceSet set = Strings.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!;

        return set.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
    }

    private static HashSet<string> Placeholders(string text) =>
        Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).ToHashSet();

    [Fact]
    public void EveryText_HasARussianTranslation()
    {
        var english = ReadStrings(CultureInfo.InvariantCulture);
        var russian = ReadStrings(Russian);

        Assert.NotEmpty(english);
        Assert.Empty(english.Keys.Except(russian.Keys));
        Assert.Empty(russian.Keys.Except(english.Keys));
        Assert.All(russian, e => Assert.False(string.IsNullOrWhiteSpace(e.Value), e.Key));
    }

    [Fact]
    public void FormatTexts_HaveTheSamePlaceholdersInBothLanguages()
    {
        var english = ReadStrings(CultureInfo.InvariantCulture);
        var russian = ReadStrings(Russian);

        Assert.All(english, e => Assert.True(Placeholders(e.Value).SetEquals(Placeholders(russian[e.Key])), e.Key));
    }

    [Fact]
    public void DisplayTexts_OfLpCoreHaveResources()
    {
        foreach (ProtectionAreaKind kind in Enum.GetValues<ProtectionAreaKind>())
            Assert.NotNull(Strings.ResourceManager.GetString("AreaKind_" + kind, Russian));

        foreach (CalculationMethodOption method in CalculationMethodOption.All)
        {
            Assert.NotNull(Strings.ResourceManager.GetString("Method_" + method.Method + "_Code", Russian));
            Assert.NotNull(Strings.ResourceManager.GetString("Method_" + method.Method + "_Name", Russian));
            Assert.NotNull(Strings.ResourceManager.GetString("Method_" + method.Method + "_Description", Russian));
        }

        foreach (ProtectionZoneType zone in new[] { ProtectionZoneType.A, ProtectionZoneType.B })
            Assert.NotNull(Strings.ResourceManager.GetString("Zone_" + zone, Russian));

        foreach (LightningProtectorTypeOption type in LightningProtectorTypeOption.All)
        {
            Assert.NotNull(Strings.ResourceManager.GetString("ProtectorType_" + type.Name.Replace(" ", ""), Russian));
            Assert.NotNull(Strings.ResourceManager.GetString("ProtectorType_" + type.Name.Replace(" ", "") + "_Description", Russian));
        }
    }

    [Fact]
    public void Localizer_ReadsTheTextOfTheCurrentLanguage()
    {
        Assert.Equal("en-US", Localizer.Instance.Language);
        Assert.Equal("Settings", Localizer.Instance["Settings_Title"]);
        Assert.Equal("Настройки", Strings.ResourceManager.GetString("Settings_Title", Russian));
    }

    [Fact]
    public void Localizer_UnknownKey_ReturnsTheKey()
    {
        Assert.Equal("No_Such_Key", Localizer.Instance["No_Such_Key"]);
    }

    [Fact]
    public void DisplayTexts_KnownProtectorType_IsTranslatedIgnoringCase()
    {
        Assert.Equal("Air rod", DisplayTexts.ProtectorType(" air ROD "));
        Assert.Equal("Молниеприёмный стержень", Strings.ResourceManager.GetString("ProtectorType_Airrod", Russian));
    }

    [Fact]
    public void DisplayTexts_UnknownProtectorType_KeepsTheStoredText()
    {
        Assert.Equal("Custom tower", DisplayTexts.ProtectorType(" Custom tower "));
        Assert.Equal("", DisplayTexts.ProtectorType(null));
    }

    [Fact]
    public void DisplayTexts_Method_HasTheCodeAndName()
    {
        var method = CalculationMethodOption.All[0];

        Assert.Equal("SN 4.04.03", DisplayTexts.MethodCode(method));
        Assert.Equal("SN 4.04.03-2020", DisplayTexts.MethodName(method));
        Assert.Equal("СН 4.04.03", Strings.ResourceManager.GetString("Method_SN_4_04_03_Code", Russian));
    }

    [Fact]
    public void DisplayTexts_SoMethod_HasTheCodeAndName()
    {
        var method = CalculationMethodOption.All.First(o => o.Method == CalculationMethod.SO_153_34_21_122);

        Assert.Equal("SO 153-34.21.122", DisplayTexts.MethodCode(method));
        Assert.Equal("SO 153-34.21.122-2003", DisplayTexts.MethodName(method));
        Assert.Equal("СО 153-34.21.122", Strings.ResourceManager.GetString("Method_SO_153_34_21_122_Code", Russian));
        Assert.Equal("СО 153-34.21.122-2003", Strings.ResourceManager.GetString("Method_SO_153_34_21_122_Name", Russian));
    }

    [Fact]
    public void DisplayTexts_RdMethod_HasTheCodeNameAndZones()
    {
        var method = CalculationMethodOption.All.First(o => o.Method == CalculationMethod.RD_34_21_122);

        Assert.Equal("RD 34.21.122", DisplayTexts.MethodCode(method));
        Assert.Equal("RD 34.21.122-87", DisplayTexts.MethodName(method));
        Assert.Equal("РД 34.21.122-87", Strings.ResourceManager.GetString("Method_RD_34_21_122_Name", Russian));
        Assert.Equal("Zone A", DisplayTexts.ProtectionZone(ProtectionZoneType.A));
        Assert.Equal("Зона Б", Strings.ResourceManager.GetString("Zone_B", Russian));
        Assert.Equal("Тип зоны защиты", Strings.ResourceManager.GetString("Method_Zone", Russian));
    }
}
