using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomDemandForecastServiceTests
{
    private readonly UmiMomDemandForecastService _service = new();

    [Fact]
    public void Chooses_Better_Baseline_Using_Rolling_Origin_Backtest()
    {
        var rows = Enumerable.Range(1, 8)
            .Select(i => new UmiMomDemandForecastService.Observation(i, 100m, false));
        var result = _service.Forecast(rows);
        Assert.Equal(UmiMomDemandForecastService.BaselineMethod.Naive, result.SelectedMethod);
        Assert.Equal(100m, result.ForecastQuantity);
        Assert.Equal(0m, result.Mae);
        Assert.Equal(7, result.BacktestObservations);
    }

    [Fact]
    public void Excludes_Capacity_Constrained_Sales_From_Demand_Fit()
    {
        var rows = new[]
        {
            new UmiMomDemandForecastService.Observation(1,100m,false),
            new UmiMomDemandForecastService.Observation(2,100m,false),
            new UmiMomDemandForecastService.Observation(3,10m,true),
            new UmiMomDemandForecastService.Observation(4,100m,false),
            new UmiMomDemandForecastService.Observation(5,100m,false),
            new UmiMomDemandForecastService.Observation(6,100m,false)
        };
        var result = _service.Forecast(rows);
        Assert.Equal(5, result.TrainingObservations);
        Assert.Equal(100m, result.ForecastQuantity);
    }

    [Fact]
    public void Does_Not_Compress_Capacity_Censored_Periods_For_Seasonal_Lag()
    {
        var quantities = new decimal[] { 10,20,30,40,40,0,0,0,0,0,0,0,10,20,30,40 };
        var rows = quantities.Select((q,i) =>
            new UmiMomDemandForecastService.Observation(i + 1, q, i == 2 || i == 14));
        var result = _service.Forecast(rows);
        Assert.Equal(UmiMomDemandForecastService.BaselineMethod.SeasonalNaive12, result.SelectedMethod);
        Assert.Equal(40m, result.ForecastQuantity);
    }
    [Fact]
    public void Rejects_Gaps_And_Insufficient_Valid_History()
    {
        Assert.Throws<ArgumentException>(() => _service.Forecast(new[]
        {
            new UmiMomDemandForecastService.Observation(1,10m,false),
            new UmiMomDemandForecastService.Observation(2,10m,false),
            new UmiMomDemandForecastService.Observation(4,10m,false),
            new UmiMomDemandForecastService.Observation(5,10m,false)
        }));
        Assert.Throws<ArgumentException>(() => _service.Forecast(Enumerable.Range(1,4)
            .Select(i => new UmiMomDemandForecastService.Observation(i,10m,true))));
    }

    [Fact]
    public void Rejects_Negative_Observed_Demand()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.Forecast(new[]
        {
            new UmiMomDemandForecastService.Observation(1,10m,false),
            new UmiMomDemandForecastService.Observation(2,10m,false),
            new UmiMomDemandForecastService.Observation(3,10m,false),
            new UmiMomDemandForecastService.Observation(4,-1m,false)
        }));
    }
}
