using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// The figure of a Raider. It has legs and an upper body, which can point in different directions. All Raiders look
/// the same.
/// </summary>
/// <remarks>
/// <para><see cref="Raider"/> tells it where to go and which <see cref="RaiderPose"/> to show. The figure selects the
/// animations.</para>
/// <para><see cref="Legs"/> calculates the direction of the legs.</para>
/// </remarks>
public partial class RaiderFigure : Figure
{
    // Above the floor, but under everyone who stands and under a Light Source they put down.
    private const int OnTheFloor = -1;

    private static readonly StringName Standing = "legs_stand";
    private static readonly StringName Walking = "legs_walk";
    private static readonly StringName HoldingWeapon = "hold";
    private static readonly StringName HoldingWeaponWalking = "walk";
    private static readonly StringName Firing = "fire";
    private static readonly StringName Carrying = "carry";
    private static readonly StringName Lying = "downed";
    private static readonly StringName RevivingSomeone = "revive";

    [Export] private AnimatedSprite2D _legs = null!;
    [Export] private AnimatedSprite2D _upperBody = null!;

    private RaiderPose _pose;
    private bool _isWalking;
    private float _shownLegsDirection;

    public override void _Ready() => _upperBody.AnimationFinished += PlayPose;

    /// <summary>Before its first frame: where it starts and which way it faces.</summary>
    public void Prepare(Vector2 position, float aim)
    {
        ShowAt(position, aim);
        _shownLegsDirection = aim;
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
    public void ShowFiring()
    {
        // While the trigger is held, the next attack can come before the last one has ended.
        _upperBody.Stop();
        _upperBody.Play(Firing);
    }

    /// <summary>For each frame, once it is in its place: turns the legs, and shows if it walks or stands.</summary>
    public void ShowMovement(Vector2 velocity, float seconds)
    {
        _isWalking = Legs.IsWalking(velocity);
        _shownLegsDirection = Smoothing.Angle(_shownLegsDirection, Legs.Direction(velocity, ShownAim), seconds);
        _legs.GlobalRotation = _shownLegsDirection;
        _legs.Play(_isWalking ? Walking : Standing);
        // Each read makes a new name, which would wait for the garbage collector in every frame.
        using var shown = _upperBody.Animation;
        // An attack goes on to its end, also when they start or stop walking.
        if (shown != Firing)
        {
            PlayPose();
        }
    }

    protected override void Face(float aim)
    {
        // A Downed Raider still looks around, but stays on the floor the way they fell.
        if (_pose is not RaiderPose.Downed)
        {
            _upperBody.GlobalRotation = aim;
        }
    }

    // --- Helpers ---

    private void PlayPose() => _upperBody.Play(_pose switch
    {
        RaiderPose.Downed => Lying,
        RaiderPose.Reviving => RevivingSomeone,
        RaiderPose.Carrying => Carrying,
        _ => _isWalking ? HoldingWeaponWalking : HoldingWeapon,
    });
}

/// <summary>
/// What the players see a Raider do. A Raider has one pose at a time.
/// </summary>
/// <remarks>
/// <see cref="Raider"/> selects the pose, and <see cref="RaiderFigure"/> shows it.
/// </remarks>
public enum RaiderPose
{
    HoldingWeapon,
    Carrying,
    Reviving,
    Downed,
}

/// <summary>
/// Calculates in which direction the legs of a Raider point, and if they walk or stand.
/// </summary>
/// <remarks>
/// The legs follow the movement, but the upper body follows the aim. Thus, a Raider can walk in one direction and aim
/// in a different one.
/// </remarks>
public static class Legs
{
    // What is left of the speed while a wall is in the way.
    private const float StoppedInTilesPerSecond = 0.1f;

    /// <summary>In radians.</summary>
    public static float Direction(Vector2 velocity, float aim) => IsWalking(velocity) ? velocity.Angle() : aim;

    public static bool IsWalking(Vector2 velocity) =>
        velocity.Length() > Tiles.ToPixels(StoppedInTilesPerSecond);
}
