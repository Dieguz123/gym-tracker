using GymTracker.Web.Services;

namespace GymTracker.Tests;

public class PasswordGateTests
{
    [Theory]
    [InlineData("segreta", "segreta", true)]
    [InlineData("segreta", "Segreta", false)]
    [InlineData("segreta", "segret", false)]
    [InlineData("segreta", "", false)]
    [InlineData("segreta", null, false)]
    [InlineData("", "", false)]   // password non configurata: nessuno entra
    [InlineData(null, null, false)]
    public void Verify_accepts_only_the_exact_configured_password(string? configured, string? attempt, bool expected) =>
        Assert.Equal(expected, PasswordGate.Verify(configured, attempt));
}
