using EphemeralMongo.Download;

namespace EphemeralMongo.Tests;

public sealed class MongoExecutableDownloaderTests
{
    [Fact]
    public void SelectMongodRelease_WithLatestReleaseWithoutMatchingTarget_FallsBackToPreviousRelease()
    {
        var versions = CreateVersions(
            CreateVersion("7.0.1", ("x86_64", "base", "ubuntu2204"), ("arm64", "base", "macos")),
            CreateVersion("6.0.30", ("x86_64", "base", "ubuntu2204")),
            CreateVersion("6.0.29", ("x86_64", "base", "ubuntu2204"), ("arm64", "base", "macos")),
            CreateVersion("6.0.28", ("arm64", "base", "macos")));

        var (version, download) = MongoExecutableDownloader.SelectMongodRelease(versions, 6, "arm64", "base", "macos");

        Assert.Equal("6.0.29", version.Version);
        Assert.Equal("macos", download.Target);
    }

    [Fact]
    public void SelectMongodRelease_WithLatestReleaseWithMatchingTarget_SelectsLatestRelease()
    {
        var versions = CreateVersions(
            CreateVersion("6.0.30", ("x86_64", "base", "ubuntu2204")),
            CreateVersion("6.0.29", ("x86_64", "base", "ubuntu2204")));

        var (version, _) = MongoExecutableDownloader.SelectMongodRelease(versions, 6, "x86_64", "base", "ubuntu2204");

        Assert.Equal("6.0.30", version.Version);
    }

    [Fact]
    public void SelectMongodRelease_IgnoresNonProductionReleases()
    {
        var versions = CreateVersions(
            CreateVersion("6.0.31-rc0", productionRelease: false, ("x86_64", "base", "ubuntu2204")),
            CreateVersion("6.0.30", ("x86_64", "base", "ubuntu2204")));

        var (version, _) = MongoExecutableDownloader.SelectMongodRelease(versions, 6, "x86_64", "base", "ubuntu2204");

        Assert.Equal("6.0.30", version.Version);
    }

    [Fact]
    public void SelectMongodRelease_WithoutReleaseForMajorVersion_ThrowsMajorVersionException()
    {
        var versions = CreateVersions(CreateVersion("7.0.1", ("x86_64", "base", "ubuntu2204")));

        var exception = Assert.Throws<EphemeralMongoException>(() => MongoExecutableDownloader.SelectMongodRelease(versions, 6, "x86_64", "base", "ubuntu2204"));

        Assert.Equal("Could not find a production release for MongoDB major version 6", exception.Message);
    }

    [Fact]
    public void SelectMongodRelease_WithoutAnyReleaseMatchingTarget_ThrowsTargetException()
    {
        var versions = CreateVersions(
            CreateVersion("6.0.30", ("x86_64", "base", "ubuntu2204")),
            CreateVersion("6.0.29", ("x86_64", "base", "ubuntu2204")));

        var exception = Assert.Throws<EphemeralMongoException>(() => MongoExecutableDownloader.SelectMongodRelease(versions, 6, "arm64", "base", "macos"));

        Assert.Equal("Could not find a production release for MongoDB architecture arm64, edition base, and target macos", exception.Message);
    }

    private static MongoVersionsDto CreateVersions(params MongoVersionDto[] versions)
    {
        return new MongoVersionsDto { Versions = versions };
    }

    private static MongoVersionDto CreateVersion(string version, params (string Architecture, string Edition, string Target)[] downloads)
    {
        return CreateVersion(version, true, downloads);
    }

    private static MongoVersionDto CreateVersion(string version, bool productionRelease, params (string Architecture, string Edition, string Target)[] downloads)
    {
        return new MongoVersionDto
        {
            Version = version,
            ProductionRelease = productionRelease,
            Downloads = [.. downloads.Select(x => new MongoDownloadDto { Architecture = x.Architecture, Edition = x.Edition, Target = x.Target })],
        };
    }
}
