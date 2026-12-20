namespace GymTracker.Web.Components.Shared;

public record ChartPoint(DateTime X, double Y);

/// <summary>Una serie del grafico. <paramref name="ColorVar"/> è una custom property CSS, es. "--series-1".</summary>
public record ChartSeries(string Name, string ColorVar, IReadOnlyList<ChartPoint> Points);
