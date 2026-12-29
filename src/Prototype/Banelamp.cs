using Godot;
using Raidiance.Raiders;
using Raidiance.Shared;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. A Banelamp in the Level. It lies on the floor until a Raider takes it with the use key.
/// </summary>
/// <remarks>
/// <para>Each computer has all of them from the start. The Synchronizer copies who holds each one and where it lies from
/// the Host to the others. So nothing else says who has which Banelamp.</para>
/// <para>While a Raider has it, <see cref="RaiderLamps"/> shows it in their hands and makes its Light.</para>
/// </remarks>
public partial class Banelamp : Node2D, IUsable
{
    private const float HoverInPixels = 1.5f;
    private const float HoverSeconds = 2;

    /// <summary>All Banelamps in the Level, also those that a Raider has.</summary>
    public static readonly Group<Banelamp> All = new("banelamps");

    [Export] private BanelampPicture _picture = null!;

    // Only so that one finds it in the dark. It is no Light for the rules.
    [Export] private PointLight2D _glow = null!;

    private PrototypeOptions _options = null!;
    private float _clock;

    [Export] public BanelampKind Kind { get; private set; }

    /// <summary>The player whose Raider has it according to the Host, or 0 while it lies on the floor.</summary>
    [Export] public long HolderId { get; set; }

    public Vector2 Centre => GlobalPosition;

    public Usage? Offers => HolderId == 0 ? Usage.Take : null;

    /// <summary>Nothing if this Raider has none.</summary>
    public static Banelamp? HeldBy(Raider raider)
    {
        foreach (var banelamp in All.Members(raider.GetTree()))
        {
            if (banelamp.HolderId == raider.PlayerId)
            {
                return banelamp;
            }
        }

        return null;
    }

    public override void _Ready()
    {
        All.Add(this);
        IUsable.All.Add(this);
        _options = Game.Of(this).Options;
    }

    public override void _Process(double delta)
    {
        _clock += (float)delta;
        Visible = HolderId == 0;
        _glow.Color = _options.ColourOf(Kind);
        _picture.ShowKind(Kind, _glow.Color);
        _picture.Position = new Vector2(0, HoverInPixels * Mathf.Sin(_clock * Mathf.Tau / HoverSeconds));
    }

    /// <summary>The Raider takes it, and leaves the one they had in its place.</summary>
    public void BeUsedByOnHost(Raider raider)
    {
        HeldBy(raider)?.LieDownOnHost(GlobalPosition);
        HolderId = raider.PlayerId;
    }

    public void LieDownOnHost(Vector2 at)
    {
        GlobalPosition = at;
        HolderId = 0;
    }
}
