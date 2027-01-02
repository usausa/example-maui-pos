namespace Pos.Domain.Logic;

// 返品計算。元明細から返品明細を導出し、税は販売と同じ方法で再計算する
public static class ReturnLogic
{
    public static SalesResult Calculate(ReturnInput input)
    {
        var lines = input.Lines;
        var count = lines.Count;

        var originals = new Dictionary<Guid, ReturnOriginalLine>(input.OriginalLines.Count);
        foreach (var original in input.OriginalLines)
        {
            originals[original.Id] = original;
        }

        var returnedQuantities = new Dictionary<Guid, decimal>(count);
        var amounts = new decimal[count];
        var discountAmounts = new decimal[count];
        var allocatedDiscountAmounts = new decimal[count];
        var netAmounts = new decimal[count];
        var pointsEarned = new decimal[count];
        var pointsRedeemed = new decimal[count];
        var taxLines = new TaxLine[count];
        var subtotal = 0m;
        var discountTotal = 0m;
        var netSubtotal = 0m;
        var pointsEarnedTotal = 0m;
        var pointsRedeemedTotal = 0m;
        for (var i = 0; i < count; i++)
        {
            var line = lines[i];
            if (!originals.TryGetValue(line.OriginalLineId, out var original))
            {
                throw new ArgumentException($"Original line not found. originalLineId=[{line.OriginalLineId}]", nameof(input));
            }

            // 返品済みまでの累計との差にし、分けて返品しても合計が元の明細と同額になるようにする
            var before = returnedQuantities.GetValueOrDefault(original.Id, original.ReturnedQuantity);
            var after = before + line.Quantity;
            returnedQuantities[original.Id] = after;

            // 値引は差の端数で金額を超えることがあるので、金額までにする
            amounts[i] = Math.Floor(original.UnitPrice * after) - Math.Floor(original.UnitPrice * before);
            discountAmounts[i] = Math.Min(Prorate(original.DiscountAmount, original.Quantity, before, after), amounts[i]);
            allocatedDiscountAmounts[i] = Math.Min(Prorate(original.AllocatedDiscountAmount, original.Quantity, before, after), amounts[i] - discountAmounts[i]);
            netAmounts[i] = amounts[i] - discountAmounts[i] - allocatedDiscountAmounts[i];
            pointsEarned[i] = Prorate(original.PointsEarned, original.Quantity, before, after);
            pointsRedeemed[i] = Prorate(original.PointsRedeemed, original.Quantity, before, after);
            taxLines[i] = new TaxLine(original.TaxRateId, original.TaxRate, original.TaxIncluded, netAmounts[i]);

            subtotal += amounts[i];
            discountTotal += discountAmounts[i] + allocatedDiscountAmounts[i];
            netSubtotal += netAmounts[i];
            pointsEarnedTotal += pointsEarned[i];
            pointsRedeemedTotal += pointsRedeemed[i];
        }

        var tax = TaxLogic.Calculate(taxLines, input.TaxRounding);

        var taxTotal = 0m;
        var excludedTaxTotal = 0m;
        foreach (var summary in tax.Summaries)
        {
            taxTotal += summary.TaxAmount;
            if (!summary.TaxIncluded)
            {
                excludedTaxTotal += summary.TaxAmount;
            }
        }

        var total = netSubtotal + excludedTaxTotal;

        // 返還するポイントは返金額までにする (端数の差で超えた分は、後ろの明細から減らす)
        for (var i = count - 1; (i >= 0) && (pointsRedeemedTotal > total); i--)
        {
            var excess = Math.Min(pointsRedeemedTotal - total, pointsRedeemed[i]);
            pointsRedeemed[i] -= excess;
            pointsRedeemedTotal -= excess;
        }

        var resultLines = new SalesResultLine[count];
        for (var i = 0; i < count; i++)
        {
            resultLines[i] = new SalesResultLine
            {
                Id = lines[i].Id,
                LineNo = lines[i].LineNo,
                Amount = amounts[i],
                DiscountAmount = discountAmounts[i],
                AllocatedDiscountAmount = allocatedDiscountAmounts[i],
                NetAmount = netAmounts[i],
                PointsRedeemed = -(int)pointsRedeemed[i],
                PointsEarned = -(int)pointsEarned[i]
            };
        }

        var tenderedTotal = 0m;
        foreach (var payment in input.Payments)
        {
            tenderedTotal += payment.TenderedAmount;
        }

        return new SalesResult
        {
            Lines = resultLines,
            Discounts = [],
            TaxSummaries = tax.Summaries,
            Subtotal = subtotal,
            DiscountTotal = discountTotal,
            NetSubtotal = netSubtotal,
            TaxTotal = taxTotal,
            Total = total,
            TenderedTotal = tenderedTotal,
            ChangeAmount = tenderedTotal - total,
            PointsEarned = -(int)pointsEarnedTotal,
            PointsRedeemed = -(int)pointsRedeemedTotal
        };
    }

    private static decimal Prorate(decimal value, decimal quantity, decimal before, decimal after) =>
        Math.Floor(value * after / quantity) - Math.Floor(value * before / quantity);
}
