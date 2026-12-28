using System.Globalization;
using System.Linq;
using Godot;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance.Levels;

/// <summary>
/// A target to test Weapons and Light. Light hurts it like an Enemy, but it does not move and does not die.
/// </summary>
/// <remarks>
/// It shows the damage that it gets to all players. It also shows when it Senses a noise.
/// </remarks>
public partial class TargetDummy : StaticBody2D, ICharacter, IHurtable, ISensing, IAttackable
{
    private const float ShowSensedSeconds = 0.5f;
    private const int FontSize = 10;

    private static readonly Vector2 Beside = new(16, -12);

    [Export] private Label _label = null!;
    [Export] private CollisionShape2D _body = null!;

    private float _lastHurt;
    private float _sensedFor;

    public float HurtTaken { get; private set; }

    public Vector2 Centre => GlobalPosition;

    public Vector2 ShownPosition => GlobalPosition;

    public float BodyRadius => ((CircleShape2D)_body.Shape).Radius;

    public float Aim => 0;

    public float FieldOfViewInDegrees => 0;

    public bool IsLightAverse => true;

    public override void _Ready()
    {
        ICharacter.All.Add(this);
        IAttackable.All.Add(this);
        _label.AddThemeFontSizeOverride("font_size", FontSize);
        ShowTaken();
    }

    public void Hurt(float amount, ICharacter? attacker) => Rpc(MethodName.ShowHurt, amount);

    public void SenseOnHost(NoiseMade noise) => Rpc(MethodName.ShowSensed);

    public override void _Process(double delta)
    {
        // Over the cover, so that it can be read in Darkness too.
        _label.Position = GetGlobalTransformWithCanvas().Origin + Beside;
        if (_sensedFor > 0)
        {
            _sensedFor -= (float)delta;
            ShowTaken();
        }
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowHurt(float amount)
    {
        _lastHurt = amount;
        HurtTaken += amount;
        ShowTaken();
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowSensed()
    {
        _sensedFor = ShowSensedSeconds;
        ShowTaken();
    }

    private void ShowTaken() => _label.Text = string.Join('\n', new[]
    {
        HurtTaken > 0 ? Number(-_lastHurt) : "",
        $"total {Number(HurtTaken)}",
        _sensedFor > 0 ? "sensed" : "",
    }.Where(line => line != ""));

    private static string Number(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);
}
