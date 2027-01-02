namespace Pos.Domain.Logic;

public sealed class ReturnLogicTests
{
    private static readonly Guid ReturnLine1 = new("00000000-0000-0000-0005-000000000001");

    private static readonly Guid ReturnLine2 = new("00000000-0000-0000-0005-000000000002");

    private static readonly Guid ReturnLine3 = new("00000000-0000-0000-0005-000000000003");

    // SD カード 2 個のうち 1 個を返品。値引・ポイントは数量比で切り捨て
    [Fact]
    public void CalculatePartialReturn()
    {
        // Arrange
        var input = new ReturnInput
        {
            TaxRounding = TaxRounding.Floor,
            OriginalLines = SalesExample.OriginalLines(),
            Lines = [new() { Id = ReturnLine1, LineNo = 1, OriginalLineId = SalesExample.SdCardLine, Quantity = 1m }],
            Payments =
            [
                new() { Id = SalesExample.PointsPayment, Kind = PaymentKind.Points, Amount = 123m, TenderedAmount = 123m },
                new() { Id = SalesExample.CashPayment, Kind = PaymentKind.Cash, Amount = 1853m, TenderedAmount = 1853m, AllowsChange = true }
            ]
        };

        // Act
        var result = ReturnLogic.Calculate(input);

        // Assert
        var line = Assert.Single(result.Lines);
        Assert.Equal(ReturnLine1, line.Id);
        Assert.Equal(2000m, line.Amount);
        Assert.Equal(0m, line.DiscountAmount);
        Assert.Equal(24m, line.AllocatedDiscountAmount);
        Assert.Equal(1976m, line.NetAmount);
        Assert.Equal(-18, line.PointsEarned);
        Assert.Equal(-123, line.PointsRedeemed);

        var summary = Assert.Single(result.TaxSummaries);
        Assert.Equal(1976m, summary.TaxableAmount);
        Assert.Equal(179m, summary.TaxAmount);

        Assert.Empty(result.Discounts);
        Assert.Equal(2000m, result.Subtotal);
        Assert.Equal(24m, result.DiscountTotal);
        Assert.Equal(1976m, result.NetSubtotal);
        Assert.Equal(179m, result.TaxTotal);
        Assert.Equal(1976m, result.Total);
        Assert.Equal(1976m, result.TenderedTotal);
        Assert.Equal(0m, result.ChangeAmount);
        Assert.Equal(-18, result.PointsEarned);
        Assert.Equal(-123, result.PointsRedeemed);
    }

    // 全数量の返品は元取引と同額になる
    [Fact]
    public void CalculateFullReturnEqualsOriginal()
    {
        // Arrange
        var original = SalesLogic.Calculate(SalesExample.Input());

        var input = new ReturnInput
        {
            TaxRounding = TaxRounding.Floor,
            OriginalLines = SalesExample.OriginalLines(),
            Lines =
            [
                new() { Id = ReturnLine1, LineNo = 1, OriginalLineId = SalesExample.CameraLine, Quantity = 1m },
                new() { Id = ReturnLine2, LineNo = 2, OriginalLineId = SalesExample.SdCardLine, Quantity = 2m },
                new() { Id = ReturnLine3, LineNo = 3, OriginalLineId = SalesExample.DeliveryLine, Quantity = 1m }
            ],
            Payments =
            [
                new() { Id = SalesExample.PointsPayment, Kind = PaymentKind.Points, Amount = 5000m, TenderedAmount = 5000m },
                new() { Id = SalesExample.CashPayment, Kind = PaymentKind.Cash, Amount = 75100m, TenderedAmount = 75100m, AllowsChange = true }
            ]
        };

        // Act
        var result = ReturnLogic.Calculate(input);

        // Assert
        Assert.Equal(original.Subtotal, result.Subtotal);
        Assert.Equal(original.DiscountTotal, result.DiscountTotal);
        Assert.Equal(original.NetSubtotal, result.NetSubtotal);
        Assert.Equal(original.TaxTotal, result.TaxTotal);
        Assert.Equal(original.Total, result.Total);
        Assert.Equal(-original.PointsEarned, result.PointsEarned);
        Assert.Equal(-original.PointsRedeemed, result.PointsRedeemed);
        for (var i = 0; i < original.Lines.Count; i++)
        {
            Assert.Equal(original.Lines[i].Amount, result.Lines[i].Amount);
            Assert.Equal(original.Lines[i].DiscountAmount, result.Lines[i].DiscountAmount);
            Assert.Equal(original.Lines[i].AllocatedDiscountAmount, result.Lines[i].AllocatedDiscountAmount);
            Assert.Equal(original.Lines[i].NetAmount, result.Lines[i].NetAmount);
            Assert.Equal(-original.Lines[i].PointsEarned, result.Lines[i].PointsEarned);
            Assert.Equal(-original.Lines[i].PointsRedeemed, result.Lines[i].PointsRedeemed);
        }
    }

    // 数量を分けて返品しても、合計は元の明細と同額になる
    [Fact]
    public void CalculateSplitReturnsEqualOriginal()
    {
        // Arrange
        var original = SalesExample.OriginalLines()[1] with { UnitPrice = 1000m, Quantity = 3m, DiscountAmount = 100m, AllocatedDiscountAmount = 50m, PointsEarned = 28, PointsRedeemed = 200 };

        // Act
        var results = Enumerable.Range(0, 3).Select(x => CalculateReturn(original with { ReturnedQuantity = x }, 1m)).ToList();

        // Assert
        Assert.Equal(3000m, results.Sum(static x => x.Subtotal));
        Assert.Equal(100m, results.Sum(static x => x.Lines[0].DiscountAmount));
        Assert.Equal(50m, results.Sum(static x => x.Lines[0].AllocatedDiscountAmount));
        Assert.Equal(2850m, results.Sum(static x => x.Total));
        Assert.Equal(-28, results.Sum(static x => x.PointsEarned));
        Assert.Equal(-200, results.Sum(static x => x.PointsRedeemed));
    }

    // 1 回の返品で同じ明細を分けても、まとめて返品したときと同額になる
    [Fact]
    public void CalculateSameLineTwiceEqualsSingleLine()
    {
        // Arrange
        var original = SalesExample.OriginalLines()[1] with { UnitPrice = 1000m, Quantity = 3m, DiscountAmount = 100m };

        // Act
        var single = CalculateReturn(original, 3m);
        var split = CalculateReturn(original, 1m, 2m);

        // Assert
        Assert.Equal(single.DiscountTotal, split.DiscountTotal);
        Assert.Equal(single.Total, split.Total);
        Assert.Equal(single.PointsEarned, split.PointsEarned);
        Assert.Equal(single.PointsRedeemed, split.PointsRedeemed);
    }

    // すべてポイントで払った明細を分けて返品しても、返還するポイントは返金額を超えない (超えると返金の支払が合わず、返品できない)
    [Theory]
    [InlineData(100, 100, 200, true, 200)]
    [InlineData(105, 0, 346, false, 345)]
    public void CalculatePointRefundIsLimitedToTotal(int unitPrice, int discountAmount, int pointsRedeemed, bool taxIncluded, int refundTotal)
    {
        // Arrange
        var original = SalesExample.OriginalLines()[1] with { UnitPrice = unitPrice, Quantity = 3m, DiscountAmount = discountAmount, AllocatedDiscountAmount = 0m, PointsEarned = 0, PointsRedeemed = pointsRedeemed, TaxIncluded = taxIncluded };

        // Act
        var results = Enumerable.Range(0, 3).Select(x => CalculateReturn(original with { ReturnedQuantity = x }, 1m)).ToList();

        // Assert
        Assert.Equal(refundTotal, results.Sum(static x => x.Total));
        Assert.All(results, static x => Assert.InRange(-x.PointsRedeemed, 0, x.Total));
        Assert.All(results, static x => Assert.Equal(x.PointsRedeemed, x.Lines[0].PointsRedeemed));
    }

    // 値引が単価に近い明細を分けて返品しても、返金額は負にならない
    [Fact]
    public void CalculateSplitReturnsAreNotNegative()
    {
        // Arrange
        var original = SalesExample.OriginalLines()[1] with { UnitPrice = 100m, Quantity = 3m, DiscountAmount = 100m, AllocatedDiscountAmount = 200m, PointsEarned = 0, PointsRedeemed = 0 };

        // Act
        var results = Enumerable.Range(0, 3).Select(x => CalculateReturn(original with { ReturnedQuantity = x }, 1m)).ToList();

        // Assert
        Assert.All(results, static x => Assert.True(x.Total >= 0m));
    }

    // 元の取引にない明細の返品は計算できない (例外)
    [Fact]
    public void CalculateThrowsForUnknownOriginalLine()
    {
        // Arrange
        var input = new ReturnInput
        {
            TaxRounding = TaxRounding.Floor,
            OriginalLines = SalesExample.OriginalLines(),
            Lines = [new() { Id = ReturnLine1, LineNo = 1, OriginalLineId = Guid.NewGuid(), Quantity = 1m }]
        };

        // Act / Assert
        Assert.Throws<ArgumentException>(() => ReturnLogic.Calculate(input));
    }

    //--------------------------------------------------------------------------------
    // Helper
    //--------------------------------------------------------------------------------

    private static SalesResult CalculateReturn(ReturnOriginalLine original, params decimal[] quantities) =>
        ReturnLogic.Calculate(new ReturnInput
        {
            TaxRounding = TaxRounding.Floor,
            OriginalLines = [original],
            Lines = quantities.Select((x, i) => new ReturnInputLine { Id = Guid.NewGuid(), LineNo = i + 1, OriginalLineId = original.Id, Quantity = x }).ToList()
        });
}
