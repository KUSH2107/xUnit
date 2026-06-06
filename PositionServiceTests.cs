using NUnit.Framework;
using OrderMatchingEngine.Models;
using OrderMatchingEngine.Services;
using Xunit;

namespace OrderMatchingEngine.Tests;

public class PositionServiceTests
{
    [Fact]
    public void BuyThenSell_CalculatesRealizedPnL()
    {
        // Arrange
        var positionService = new PositionService();

        // Act
        positionService.ApplyFill(new FillEvent { Side = OrderSide.Buy, Price = 100, Quantity = 10 });
        positionService.ApplyFill(new FillEvent { Side = OrderSide.Sell, Price = 110, Quantity = 5 });
        var snapshot = positionService.GetPositionSnapshotAsync().Result;

        // Assert
        Assert.Equals(5, snapshot.NetQuantity);
        Assert.Equals(50, snapshot.RealizedPnL); // (110-100)*5
        Assert.Equals(100, snapshot.AveragePrice);
    }

    [Fact]
    public async Task UnrealizedPnL_UpdatesWithMarketPrice()
    {
        // Arrange
        var positionService = new PositionService();
        positionService.ApplyFill(new FillEvent { Side = OrderSide.Buy, Price = 100, Quantity = 10 });

        // Act
        await positionService.SetCurrentPriceAsync(120);
        var snapshot = await positionService.GetPositionSnapshotAsync();

        // Assert
        Assert.Equals(200, snapshot.UnrealizedPnL); // (120-100)*10
    }

    [Fact]
    public async Task ManualFill_AddsPosition()
    {
        // Arrange
        var positionService = new PositionService();

        // Act
        await positionService.AddManualFillAsync(OrderSide.Buy, 100, 10);
        var snapshot = await positionService.GetPositionSnapshotAsync();

        // Assert
        Assert.Equals(10, snapshot.NetQuantity);
        Assert.Equals(100, snapshot.AveragePrice);
    }

    [Fact]
    public void CrossingFromLongToShort_ResetsAverage()
    {
        // Arrange
        var positionService = new PositionService();
        positionService.ApplyFill(new FillEvent { Side = OrderSide.Buy, Price = 100, Quantity = 10 });

        // Act – sell all 10 and then 5 more (short)
        positionService.ApplyFill(new FillEvent { Side = OrderSide.Sell, Price = 110, Quantity = 15 });
        var snapshot = positionService.GetPositionSnapshotAsync().Result;

        // Assert
        Assert.Equals(-5, snapshot.NetQuantity);
        Assert.Equals(110, snapshot.AveragePrice); // new short position at sell price
        // Realized PnL from the 10 long: (110-100)*10 = 100
        Assert.Equals(100, snapshot.RealizedPnL);
    }
}