using System.Net;
using GameVault.Core;
using GameVault.Infrastructure.Metadata;
using GameVault.Infrastructure.Updates;

namespace GameVault.Tests;

/// <summary>Copies from 1.0.0 on keep updating if the repository is renamed to Geemo.</summary>
public sealed class RepositoryRenameTests
{
    private sealed class Handler(Func<Uri, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<string> Asked { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Asked.Add(request.RequestUri!.AbsolutePath);
            return Task.FromResult(respond(request.RequestUri));
        }
    }

    private static string Release(string repository) =>
        $$"""[{"tag_name":"v2.0.0","html_url":"https://github.com/{{repository}}/releases/tag/v2.0.0","prerelease":false}]""";

    private static async Task<(UpdateCheckResult, List<string>)> Check(Func<Uri, HttpResponseMessage> respond)
    {
        var handler = new Handler(respond);
        using var http = new PoliteHttp("GitHub", handler, minimumGap: TimeSpan.Zero);
        return (await new UpdateChecker(http).CheckAsync("1.0.0", CancellationToken.None), handler.Asked);
    }

    [Theory]
    [InlineData(HttpStatusCode.MovedPermanently)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task AfterARenameTheNewNameIsAsked(HttpStatusCode old)
    {
        var (result, asked) = await Check(url => url.AbsolutePath.Contains("/GameVault/")
            ? new HttpResponseMessage(old)
            : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Release("BlackNard/Geemo")) });
        Assert.Equal(UpdateStatus.Available, result.Status);
        Assert.Equal(["/repos/BlackNard/GameVault/releases", "/repos/BlackNard/Geemo/releases"], asked);
    }

    [Fact]
    public async Task OtherTroubleAsksOnlyOnce()
    {
        var (result, asked) = await Check(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        Assert.Equal(UpdateStatus.Failed, result.Status);
        Assert.Single(asked);
    }

    [Fact]
    public void BothNamesAreOursAndNoOtherIs()
    {
        Assert.True(UpdateChecker.IsReleaseLink("https://github.com/BlackNard/Geemo/releases/tag/v1.0.0"));
        Assert.True(UpdateChecker.IsReleaseLink("https://github.com/BlackNard/GameVault/releases/tag/v1.0.0"));
        Assert.True(UpdateChecker.IsDownloadLink("https://github.com/BlackNard/Geemo/releases/download/v1.0.0/x.exe", "v1.0.0", "x.exe"));
        Assert.False(UpdateChecker.IsReleaseLink("https://github.com/someone/Geemo/releases/tag/v1.0.0"));
    }

    [Theory]
    [InlineData("scripts/publish-release.ps1")]
    [InlineData("scripts/create-draft-release.ps1")]
    [InlineData("scripts/smoke-draft-release.ps1")]
    [InlineData("scripts/ReleasePackaging.psm1")]
    public void ReleaseScriptsAcceptBothNames(string script)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "GameVault.slnx"))) dir = dir.Parent;
        Assert.Contains("BlackNard/Geemo", File.ReadAllText(Path.Combine(dir!.FullName, script)));
    }
}
