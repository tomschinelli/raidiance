using System.Globalization;
using System.Linq;
using Godot;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>
/// Stands in for an Enemy to shoot at: light-averse, but it never moves or dies. It shows everyone the damage
/// it takes, and when it Senses a noise.
/// </summary>
public partial class TargetDummy : StaticBody2D, ICharacter, IHurtable, ISensing
{
    private const float ShowSensedSeconds = 0.5f;
    private const int FontSize = 10;

    private static readonly Vector2 Beside = new(16, -12);

    [Export] private Label _label = null!;

    private float _lastHurt;
    private float _sensedFor;

    public float HurtTaken { get; private set; }

    public Vector2 Centre => GlobalPosition;

    public float Aim => 0;

    public float FieldOfViewInDegrees => 0;

    public bool IsLightAverse => true;

    public override void _Ready()
    {
        AddToGroup(Groups.Characters);
        _label.AddThemeFontSizeOverride("font_size", FontSize);
        ShowTaken();
    }

    public void Hurt(float amount) => Rpc(MethodName.ShowHurt, amount);

    public void Sense(NoiseMade noise) => Rpc(MethodName.ShowSensed);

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
