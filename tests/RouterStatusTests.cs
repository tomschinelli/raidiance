using Raidiance.Connecting;

namespace Raidiance.Tests;

public class RouterStatusTests
{
    private const string Public = "8.8.8.8";
    private const string Shared = "100.64.1.2";
    private const string Local = "192.168.1.20";
    private const string Refused = "The router refused";
    private const string Guide = "in your router and send it to";

    private static readonly PortCheckState[] AllStates = Enum.GetValues<PortCheckState>();

    [Fact]
    public void A_confirmed_port_is_called_confirmed()
    {
        var text = Text(new RouterAnswer(true, Public, null), PortCheckState.Confirmed);

        Assert.Contains("Confirmed", text);
        Assert.Contains("7000", text);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void No_answer_to_the_check_reads_could_not_confirm(bool isOpen) =>
        Assert.Contains("Could not confirm", Text(Answer(isOpen, Public), PortCheckState.NotConfirmed));

    [Fact]
    public void The_port_is_never_called_closed()
    {
        foreach (var check in AllStates)
        {
            foreach (var address in new[] { Public, Shared, null })
            {
                Assert.DoesNotContain("closed", Text(Answer(true, address), check), StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotContain("closed", Text(Answer(false, address), check), StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Without_a_public_address_the_advice_is_someone_else_or_a_VPN_and_not_the_guide(bool isOpen)
    {
        var text = Text(Answer(isOpen, Shared), PortCheckState.NotPossible);

        Assert.Contains("will not help", text);
        Assert.Contains("someone else host", text);
        Assert.Contains("Tailscale", text);
        Assert.DoesNotContain(Guide, text);
    }

    [Fact]
    public void An_unknown_address_is_not_called_not_public()
    {
        Assert.DoesNotContain("public", Text(Answer(true, null), PortCheckState.NotPossible));
        Assert.DoesNotContain("public", Text(Answer(false, null), PortCheckState.NotPossible));
    }

    [Theory]
    [InlineData(null, PortCheckState.NotPossible)]
    [InlineData(Public, PortCheckState.Running)]
    [InlineData(Public, PortCheckState.NotConfirmed)]
    public void A_router_that_did_not_open_the_port_gets_a_warning_and_the_guide(string? address, PortCheckState check)
    {
        var text = Text(Answer(false, address), check);

        Assert.Contains($"Warning: {Refused}", text);
        Assert.Contains(Guide, text);
        Assert.Contains(Local, text);
    }

    [Fact]
    public void The_guide_names_the_port_the_address_of_this_PC_and_the_firewall()
    {
        var text = Text(Answer(false, null), PortCheckState.NotPossible);

        Assert.Contains($"Open UDP port 7000 in your router and send it to this PC ({Local})", text);
        Assert.Contains("firewall", text);
    }

    [Fact]
    public void The_guide_still_helps_on_a_PC_without_a_network() =>
        Assert.Contains("Open UDP port 7000", RouterStatus.For(Answer(false, null), PortCheckState.NotPossible, 7000, null));

    [Fact]
    public void No_guide_is_needed_when_the_check_shows_that_the_port_already_works() =>
        Assert.DoesNotContain(Guide, Text(Answer(false, Public), PortCheckState.Confirmed));

    private static RouterAnswer Answer(bool isOpen, string? address) => new(isOpen, address, isOpen ? null : Refused);

    private static string Text(RouterAnswer answer, PortCheckState check) => RouterStatus.For(answer, check, 7000, Local);
}
