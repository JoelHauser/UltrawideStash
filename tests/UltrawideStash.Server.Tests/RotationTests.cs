using System.Text.Json;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using UltrawideStash.Server;
using Xunit;

namespace UltrawideStash.Server.Tests;

/// <summary>
/// Forge issue #7: an item's rotation can be saved as a number (always on SPT 5), and a rotated item was read
/// as unrotated. The profile text here is parsed, never built from JsonObjects: a number
/// built in code reads differently from one read out of a file, which is how this was missed.
/// </summary>
public class RotationTests
{
    private static ProfileStore.StashContents Profile(string rotation, int x)
        => ProfileStore.Parse(
            "{\"characters\":{\"pmc\":{\"Inventory\":{\"stash\":\"s\",\"items\":["
            + "{\"_id\":\"s\",\"_tpl\":\"stash\"},"
            + "{\"_id\":\"a\",\"_tpl\":\"t\",\"parentId\":\"s\",\"slotId\":\"hideout\","
            + "\"location\":{\"x\":" + x + ",\"y\":0,\"r\":" + rotation + "}}]}}}}",
            "p.json", (string _) => (2, 1))!;

    [Theory]
    [InlineData("1")]
    [InlineData("\"1\"")]
    [InlineData("\"Vertical\"")]
    public void RotatedItemInTheLastColumnStaysPut(string rotation)
    {
        var item = Assert.Single(Profile(rotation, 18).Items);

        Assert.Equal(1, item.EffectiveWidth);
        Assert.Equal(2, item.EffectiveHeight);
        Assert.Empty(StashRepack.For([item], 19, 36).Moves);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("\"0\"")]
    [InlineData("\"Horizontal\"")]
    public void UnrotatedItemPastTheEdgeIsStillMoved(string rotation)
    {
        var item = Assert.Single(Profile(rotation, 18).Items);

        Assert.Equal(2, item.EffectiveWidth);
        Assert.Single(StashRepack.For([item], 19, 36).Moves);
    }

    /// <summary>The form SPT itself writes for a rotated item, whatever that is on this version.</summary>
    [Fact]
    public void SptsOwnFormOfARotatedItemIsRead()
    {
        var location = JsonSerializer.Deserialize<ItemLocation>("{\"x\":18,\"y\":0,\"r\":1}")!;
        using var written = JsonDocument.Parse(JsonSerializer.Serialize(location));

        var item = Assert.Single(Profile(written.RootElement.GetProperty("r").GetRawText(), 18).Items);

        Assert.Equal(1, item.EffectiveWidth);
    }
}
