using GymTracker.Web.Data.Entities;
using GymTracker.Web.Services;

namespace GymTracker.Tests;

public class KneeServiceTests
{
    [Fact]
    public void BuildSummary_lists_counts_and_entries_in_chronological_order()
    {
        var notes = new List<KneeNote>
        {
            new() { Date = new DateTime(2026, 12, 18, 19, 30, 0), Kind = KneeEventKind.Fastidio, Intensity = 2 },
            new() { Date = new DateTime(2026, 12, 10, 18, 0, 0), Kind = KneeEventKind.Cedimento, Intensity = 6, Context = "squat" },
        };

        var text = KneeService.BuildSummary(notes, new DateTime(2026, 12, 1), new DateTime(2026, 12, 20));

        Assert.Contains("Eventi: 2 (cedimento: 1, fastidio: 1) · intensità media 4,0/10", text);
        Assert.True(text.IndexOf("Cedimento · 6/10 · squat") < text.IndexOf("Fastidio · 2/10"));
    }

    [Fact]
    public void BuildSummary_handles_empty_period() =>
        Assert.Contains("Nessun evento registrato.",
            KneeService.BuildSummary([], new DateTime(2026, 12, 1), new DateTime(2026, 12, 20)));
}
