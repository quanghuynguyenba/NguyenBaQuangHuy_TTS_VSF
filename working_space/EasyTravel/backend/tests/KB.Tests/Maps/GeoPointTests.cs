using KB.Domain;
using KB.Domain.Maps;
using Xunit;

namespace KB.Tests.Maps;

public sealed class GeoPointTests
{
    [Fact]
    public void Create_accepts_hanoi_coordinates()
    {
        var result = GeoPoint.Create(21.0285, 105.8542);

        Assert.True(result.IsSuccess);
        Assert.Equal(21.0285, result.Value.Lat);
        Assert.Equal(105.8542, result.Value.Lng);
    }

    [Theory]
    [InlineData(7.99, 105.85)]
    [InlineData(24.01, 105.85)]
    [InlineData(21.02, 101.99)]
    [InlineData(21.02, 110.01)]
    [InlineData(double.NaN, 105.85)]
    [InlineData(21.02, double.PositiveInfinity)]
    public void Create_rejects_outside_vietnam_bbox(double lat, double lng)
    {
        var result = GeoPoint.Create(lat, lng);

        Assert.False(result.IsSuccess);
        Assert.Equal(KbErrors.InvalidCoordinates.Code, result.Error.Code);
    }

    [Fact]
    public void Parse_accepts_invariant_lat_lng_with_spaces()
    {
        var result = GeoPoint.Parse(" 21.0285 , 105.8542 ");

        Assert.True(result.IsSuccess);
        Assert.Equal(21.0285, result.Value.Lat);
        Assert.Equal(105.8542, result.Value.Lng);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("21.0")]
    [InlineData("NaN,105")]
    public void Parse_rejects_garbage(string input)
    {
        var result = GeoPoint.Parse(input);

        Assert.False(result.IsSuccess);
        Assert.Equal(KbErrors.InvalidCoordinates.Code, result.Error.Code);
    }

    [Fact]
    public void Rounded_keeps_five_digits()
    {
        var rounded = new GeoPoint(21.028549, 105.854211).Rounded(5);

        Assert.Equal(21.02855, rounded.Lat);
        Assert.Equal(105.85421, rounded.Lng);
    }
}
