namespace GymTracker.Web.Components.Shared;

public record ChartPoint(DateTime X, double Y);

/// <summary>
/// Una serie del grafico. <paramref name="ColorVar"/> è una custom property CSS, es. "--series-1".
/// <paramref name="Dashed"/> disegna una linea tratteggiata (serie secondaria); <paramref name="Area"/> riempie sotto la linea.
/// </summary>
public record ChartSeries(string Name, string ColorVar, IReadOnlyList<ChartPoint> Points, bool Dashed = false, bool Area = false);
