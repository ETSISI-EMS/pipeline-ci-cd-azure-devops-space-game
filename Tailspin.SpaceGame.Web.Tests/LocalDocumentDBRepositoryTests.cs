using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using TailSpin.SpaceGame.Web;
using TailSpin.SpaceGame.Web.Models;
using Xunit;

namespace TailSpin.SpaceGame.Web.Tests;

// Pruebas unitarias: comprueban el repositorio de puntuaciones de forma aislada.
public sealed class LocalDocumentDBRepositoryTests : IDisposable
{
    private readonly string _file = Path.GetTempFileName();
    private readonly LocalDocumentDBRepository<Score> _repository;

    public LocalDocumentDBRepositoryTests()
    {
        File.WriteAllText(_file, """
            [
              { "id": "1", "profileId": "1", "score": 100, "gameMode": "Solo", "gameRegion": "Milky Way" },
              { "id": "2", "profileId": "2", "score": 300, "gameMode": "Duo",  "gameRegion": "Milky Way" },
              { "id": "3", "profileId": "3", "score": 200, "gameMode": "Solo", "gameRegion": "Andromeda" }
            ]
            """);
        _repository = new LocalDocumentDBRepository<Score>(_file);
    }

    public void Dispose() => File.Delete(_file);

    [Fact]
    public async Task GetItemsAsync_OrdersByScoreDescending()
    {
        var items = await _repository.GetItemsAsync(_ => true, s => s.HighScore, page: 0, pageSize: 10);

        Assert.Equal(new[] { 300, 200, 100 }, items.Select(s => s.HighScore));
    }

    [Fact]
    public async Task GetItemsAsync_ReturnsRequestedPage()
    {
        var items = await _repository.GetItemsAsync(_ => true, s => s.HighScore, page: 1, pageSize: 2);

        Assert.Equal(100, Assert.Single(items).HighScore);
    }

    [Theory]
    [InlineData("Solo", 2)]
    [InlineData("Duo", 1)]
    [InlineData("Trio", 0)]
    public async Task CountItemsAsync_CountsOnlyMatchingItems(string mode, int expected)
    {
        Assert.Equal(expected, await _repository.CountItemsAsync(s => s.GameMode == mode));
    }
}
