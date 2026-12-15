using EternalGalaxy.Server;
using Xunit;

namespace EternalGalaxy.Server.Tests;

public sealed class NewEdenNpcRegistryTests
{
    [Fact]
    public void RegistryContainsStableUniqueIdsAndCanonicalRoles()
    {
        var all = NewEdenNpcRegistry.All;

        Assert.Equal(7, all.Count);
        Assert.Equal(all.Count, all.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal("DISPATCHER", NewEdenNpcRegistry.TryGet(NewEdenNpcRegistry.MiraId, out var mira) ? mira.Role : null);
        Assert.Equal("WORKSHOP_MASTER", NewEdenNpcRegistry.TryGet(NewEdenNpcRegistry.LevId, out var lev) ? lev.Role : null);
        Assert.Equal("MEDIC", NewEdenNpcRegistry.TryGet(NewEdenNpcRegistry.AdaId, out var ada) ? ada.Role : null);
        Assert.Equal("LAND_BUREAU_INSPECTOR", NewEdenNpcRegistry.TryGet(NewEdenNpcRegistry.NayaId, out var naya) ? naya.Role : null);
        Assert.Equal("QUARRY_OPERATOR", NewEdenNpcRegistry.TryGet(NewEdenNpcRegistry.RomanId, out var roman) ? roman.Role : null);
        Assert.Equal("LOGISTICS_CARRIER", NewEdenNpcRegistry.TryGet(NewEdenNpcRegistry.BackgroundCarrierId, out var carrier) ? carrier.Role : null);
        Assert.Equal("REGIONAL_AIR_LOGISTICS_CARRIER", NewEdenNpcRegistry.TryGet(NewEdenNpcRegistry.RegionalAirCarrierId, out var regionalCarrier) ? regionalCarrier.Role : null);
    }

    [Fact]
    public void RegistryRejectsUnknownNpcIds()
    {
        Assert.False(NewEdenNpcRegistry.TryGet("NPC-NE-999", out _));
    }
}
