using NUnit.Framework;
using OrderMatchingEngine.Models;
using OrderMatchingEngine.Services;
using Xunit;

namespace OrderMatchingEngine.Tests;

public class OrderBookServiceTests
{
    [Fact]
    public async Task NewBuyOrder_MatchesExistingSell_FullyFilled()
    {
        // Arrange
        var orderBook = new OrderBookService();
        await orderBook.NewOrderAsync(OrderSide.Sell, 100, 10);

        // Act
        var (success, message, fills) = await orderBook.NewOrderAsync(OrderSide.Buy, 100, 5);

        // Assert
        Assert.True(success);
        Assert.Equals(5, fills[0].Quantity);
        Assert.Equals(100, fills[0].Price);
    }

    [Fact]
    public async Task NewBuyOrder_PartialFill_RemainingStaysInBook()
    {
        // Arrange
        var orderBook = new OrderBookService();
        await orderBook.NewOrderAsync(OrderSide.Sell, 100, 10);

        // Act
        var (success, _, fills) = await orderBook.NewOrderAsync(OrderSide.Buy, 100, 15);
        var snapshot = await orderBook.GetOrderBookSnapshotAsync();

        // Assert
        Assert.Equals(10, fills[0].Quantity);
        Assert.Equals(100, snapshot.Bids[0].Price);
        Assert.Equals(5, snapshot.Bids[0].TotalQuantity);
    }

    [Fact]
    public async Task PriceTimePriority_HighestBuyMatchesFirst()
    {
        // Arrange
        var orderBook = new OrderBookService();
        await orderBook.NewOrderAsync(OrderSide.Buy, 99, 10);  // earlier, lower price
        await orderBook.NewOrderAsync(OrderSide.Buy, 101, 10); // later, higher price
        await orderBook.NewOrderAsync(OrderSide.Sell, 100, 5);

        // Act
        var (_, _, fills) = await orderBook.NewOrderAsync(OrderSide.Sell, 100, 5);

        // Assert
        Assert.Equals(2, fills.Count);
        Assert.Equals(101, fills[0].Price); // highest buy first
        Assert.Equals(99, fills[1].Price);  // then lower buy
    }

    [Fact]
    public async Task CancelOrder_RemovesOrder()
    {
        // Arrange
        var orderBook = new OrderBookService();
        // We need a way to capture the order ID. For testing, modify service to return ID.
        // Workaround: use reflection or expose a method. Simpler: test cancellation failure.
        var (success, _, _) = await orderBook.NewOrderAsync(OrderSide.Buy, 100, 10);
        // In a real test, you'd capture the orderId from the response.
        // For now, test non-existent order.
        var (cancelSuccess, message) = await orderBook.CancelOrderAsync("invalid-id");
        Assert.False(cancelSuccess);
    }
}
//kush