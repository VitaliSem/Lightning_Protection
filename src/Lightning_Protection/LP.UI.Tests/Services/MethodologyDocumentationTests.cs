using System.IO;
using System.IO.Compression;
using LP.Core.Enums;
using LP.UI.Services;

namespace LP.UI.Tests.Services;

public class MethodologyDocumentationTests
{
    [Fact]
    public void SN_4_04_03_HasDocumentationNamedAfterItsFolder()
    {
        Assert.True(MethodologyDocumentation.IsAvailable(CalculationMethod.SN_4_04_03));
        Assert.Equal("SN_4.04.03-2020.zip", MethodologyDocumentation.ArchiveFileName(CalculationMethod.SN_4_04_03));
    }

    [Fact]
    public void Save_WritesTheDocumentsWithTheirFolders()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");

        try
        {
            var saved = MethodologyDocumentation.Save(CalculationMethod.SN_4_04_03, path);

            Assert.True(saved.IsSuccess, saved.Message);
            Assert.Equal(path, saved.Result);

            using var archive = ZipFile.OpenRead(path);
            Assert.Equal(
                [
                    "SN_4.04.03-2020_calculation_test_cases.md", "SN_4.04.03-2020_section_10.1_protection_zone.md",
                    "images/fig_10_1.png", "images/fig_10_2.png", "images/fig_10_3.png", "images/fig_10_4.png"
                ],
                archive.Entries.Select(e => e.FullName).OrderBy(n => n, StringComparer.Ordinal));
            Assert.All(archive.Entries, e => Assert.True(e.Length > 0, e.FullName));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void SO_153_34_21_122_HasDocumentationNamedAfterItsFolder()
    {
        Assert.True(MethodologyDocumentation.IsAvailable(CalculationMethod.SO_153_34_21_122));
        Assert.Equal("SO_153-34.21.122-2003.zip",
            MethodologyDocumentation.ArchiveFileName(CalculationMethod.SO_153_34_21_122));
    }

    [Fact]
    public void Save_SO_153_34_21_122_WritesItsDocumentsOnly()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");

        try
        {
            var saved = MethodologyDocumentation.Save(CalculationMethod.SO_153_34_21_122, path);

            Assert.True(saved.IsSuccess, saved.Message);

            using var archive = ZipFile.OpenRead(path);
            Assert.Equal(
                [
                    "SO_153-34.21.122-2003_calculation_test_cases.md",
                    "SO_153-34.21.122-2003_section_3.3.2_protection_zone.md",
                    "images/fig_3_1.png", "images/fig_3_2.png", "images/fig_3_3.png", "images/fig_3_4.png",
                    "images/fig_3_5.png"
                ],
                archive.Entries.Select(e => e.FullName).OrderBy(n => n, StringComparer.Ordinal));
            Assert.All(archive.Entries, e => Assert.True(e.Length > 0, e.FullName));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void RD_34_21_122_HasDocumentationNamedAfterItsFolder()
    {
        Assert.True(MethodologyDocumentation.IsAvailable(CalculationMethod.RD_34_21_122));
        Assert.Equal("RD_34.21.122-87.zip", MethodologyDocumentation.ArchiveFileName(CalculationMethod.RD_34_21_122));
    }

    [Fact]
    public void Save_RD_34_21_122_WritesItsDocumentsOnly()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".zip");

        try
        {
            var saved = MethodologyDocumentation.Save(CalculationMethod.RD_34_21_122, path);

            Assert.True(saved.IsSuccess, saved.Message);

            using var archive = ZipFile.OpenRead(path);
            Assert.Equal(
                [
                    "RD_34.21.122-87_appendix_3_protection_zone.md",
                    "RD_34.21.122-87_calculation_test_cases.md",
                    "images/fig_p3_1.png", "images/fig_p3_2.png", "images/fig_p3_3.png", "images/fig_p3_4.png",
                    "images/fig_p3_5.png", "images/fig_p3_6.png", "images/fig_p3_7.png"
                ],
                archive.Entries.Select(e => e.FullName).OrderBy(n => n, StringComparer.Ordinal));
            Assert.All(archive.Entries, e => Assert.True(e.Length > 0, e.FullName));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Save_FolderMissing_Fails()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "docs.zip");

        var saved = MethodologyDocumentation.Save(CalculationMethod.SN_4_04_03, path);

        Assert.False(saved.IsSuccess);
        Assert.False(string.IsNullOrEmpty(saved.Message));
    }
}
