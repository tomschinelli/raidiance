using Godot;
using Raidiance.Shared;
using Raidiance.Weapons;

namespace Raidiance.Raiders;

/// <summary>
/// The figure of a Raider. It has legs and an upper body, which can point in different directions. All Raiders look
/// the same.
/// </summary>
/// <remarks>
/// <para><see cref="Raider"/> tells it where to go, which <see cref="RaiderPose"/> to show, and when a
/// <see cref="Swing"/> starts, stops and ends. The figure selects the animations.</para>
/// <para><see cref="Legs"/> calculates the direction of the legs.</para>
/// <para>The <see cref="Weapon"/> is on top of the upper body and turns with it. While the hands do something else, it is
/// not visible.</para>
/// </remarks>
public partial class RaiderFigure : Figure
{
    // Above the floor, but under everyone who stands and under a Light Source they put down.
    private const int OnTheFloor = -1;

    private static readonly StringName Standing = "legs_stand";
    private static readonly StringName Walking = "legs_walk";
    private static readonly StringName EmptyHands = "hold";
    private static readonly StringName EmptyHandsWalking = "walk";
    private static readonly StringName Carrying = "carry";
    // With the Weapon in its name, because others will come.
    private static readonly StringName SwordSwinging = "sword_swing";
    private static readonly StringName Lying = "downed";
    private static readonly StringName RevivingSomeone = "revive";

    [Export] private AnimatedSprite2D _legs = null!;
    [Export] private AnimatedSprite2D _upperBody = null!;

    private Weapon? _weapon;
    private RaiderPose _pose;
    private bool _isWalking;
    private float _shownLegsDirection;
    private SwingSide _swingSide;
    // Where the hand with the Sword is between two Swings. The next one starts there.
    private SwingSide _restingSide = SwingSide.Right;

    /// <summary>Before its first frame: where it starts and which way it faces.</summary>
    public void Prepare(Vector2 position, float aim)
    {
        ShowAt(position, aim);
        _shownLegsDirection = aim;
    }

    public void PutInHands(Weapon weapon)
    {
        _weapon = weapon;
        _upperBody.AddChild(weapon);
    }

    public void ShowPose(RaiderPose pose)
    {
        _pose = pose;
        var isDowned = pose is RaiderPose.Downed;
        // The picture of one who lies there has its own legs.
        _legs.Visible = !isDowned;
        ZIndex = isDowned ? OnTheFloor : 0;
        if (_weapon is not null)
        {
            _weapon.Visible = pose is RaiderPose.FreeHands or RaiderPose.SwordSwinging;
        }

        PlayPose();
    }

    public void ShowSwing(SwingSide side)
    {
        _swingSide = side;
        _restingSide = side is SwingSide.Right ? SwingSide.Left : SwingSide.Right;
        ShowPose(RaiderPose.SwordSwinging);
    }

    /// <summary>An Enemy stopped the blade. The arms stay there until the Swing ends, and then go back.</summary>
    public void StopSwing()
    {
        _restingSide = _swingSide;
        _upperBody.Pause();
    }

    public void EndSwingIfAny()
    {
        if (_pose is RaiderPose.SwordSwinging)
        {
            ShowPose(RaiderPose.FreeHands);
        }
    }

    /// <summary>For each frame, once it is in its place: turns the legs, and shows if it walks or stands.</summary>
    public void ShowMovement(Vector2 velocity, float seconds)
    {
        _isWalking = Legs.IsWalking(velocity);
        _shownLegsDirection = Smoothing.Angle(_shownLegsDirection, Legs.Direction(velocity, ShownAim), seconds);
        _legs.GlobalRotation = _shownLegsDirection;
        _legs.Play(_isWalking ? Walking : Standing);
        // To play it again would move the arms on while an Enemy stops the blade.
        if (_pose is not RaiderPose.SwordSwinging)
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

    private void PlayPose()
    {
        // The pictures have the hand with the Sword on the right.
        _upperBody.FlipV = SwordSide is SwingSide.Left;
        _upperBody.Play(_pose switch
        {
            RaiderPose.Downed => Lying,
            RaiderPose.Reviving => RevivingSomeone,
            RaiderPose.Carrying => Carrying,
            RaiderPose.SwordSwinging => SwordSwinging,
            _ => _isWalking ? EmptyHandsWalking : EmptyHands,
        });
    }

    private SwingSide SwordSide => _pose switch
    {
        RaiderPose.SwordSwinging => _swingSide,
        RaiderPose.FreeHands => _restingSide,
        _ => SwingSide.Right,
    };
}

/// <summary>
/// What the players see a Raider do. A Raider has one pose at a time.
/// </summary>
/// <remarks>
/// <see cref="Raider"/> selects the pose, and <see cref="RaiderFigure"/> shows it. Only the figure uses
/// <see cref="SwordSwinging"/>: for the Raider, the hands are free during a <see cref="Swing"/>.
/// </remarks>
public enum RaiderPose
{
    FreeHands,
    Carrying,
    Reviving,
    Downed,
    SwordSwinging,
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
