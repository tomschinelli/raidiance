using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// The figure of a Raider. It has legs and an upper body, which can point in different directions, and it wears the
/// color of the Raider.
/// </summary>
/// <remarks>
/// <para><see cref="Raider"/> tells it where to go and which <see cref="RaiderPose"/> to show. The figure selects the
/// animations.</para>
/// <para><see cref="Legs"/> calculates the direction of the legs. <see cref="TintedSprite"/> shows the color.</para>
/// </remarks>
public partial class RaiderFigure : Figure
{
    // Above the floor, but under everyone who stands and under a Light Source they put down.
    private const int OnTheFloor = -1;

    private static readonly StringName Standing = "legs_stand";
    private static readonly StringName Walking = "legs_walk";
    private static readonly StringName HoldingWeapon = "hold";
    private static readonly StringName Firing = "fire";
    private static readonly StringName Carrying = "carry";
    private static readonly StringName Lying = "downed";
    private static readonly StringName RevivingSomeone = "revive";

    [Export] private TintedSprite _legs = null!;
    [Export] private TintedSprite _upperBody = null!;

    private RaiderPose _pose;
    private float _shownLegsDirection;

    public override void _Ready() => _upperBody.AnimationFinished += PlayPose;

    /// <summary>Before its first frame: where it starts, which way it faces and what it wears.</summary>
    public void Prepare(Vector2 position, float aim, Color colour)
    {
        ShowAt(position, aim);
        _shownLegsDirection = aim;
        _legs.Tint = _upperBody.Tint = colour;
    }

    public void ShowPose(RaiderPose pose)
    {
        _pose = pose;
        var isDowned = pose is RaiderPose.Downed;
        // The picture of one who lies there has its own legs.
        _legs.Visible = !isDowned;
        ZIndex = isDowned ? OnTheFloor : 0;
        PlayPose();
    }

    /// <summary>Shows one attack, and then the pose again.</summary>
    public void ShowFiring() => _upperBody.Play(Firing);

    /// <summary>For each frame, once it is in its place: turns and moves the legs.</summary>
    public void ShowLegs(Vector2 velocity, float seconds)
    {
        _shownLegsDirection = Smoothing.Angle(_shownLegsDirection, Legs.Direction(velocity, ShownAim), seconds);
        _legs.GlobalRotation = _shownLegsDirection;
        _legs.Play(Legs.IsWalking(velocity) ? Walking : Standing);
    }

    protected override void Face(float aim)
    {
        // A Downed Raider still looks around, but stays on the floor the way they fell.
        if (_pose is not RaiderPose.Downed)
        {
            _upperBody.GlobalRotation = aim;
        }
    }

    private void PlayPose() => _upperBody.Play(_pose switch
    {
        RaiderPose.Downed => Lying,
        RaiderPose.Reviving => RevivingSomeone,
        RaiderPose.Carrying => Carrying,
        _ => HoldingWeapon,
    });
}
