using Godot;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;

namespace Raidiance.Levels;

/// <summary>
/// A Light Source that you put in a Level, such as a lamp. Raiders can switch it on and off if you permit that.
/// </summary>
/// <remarks>
/// <para>You set these values in the editor: how far it shines, how much it hurts, and if it is on at the start. You
/// also set if it shines in all directions or as a cone. It never becomes empty, and no one can destroy it. If its
/// scene has a body, the Light Source stands in the Room and blocks the way.</para>
/// <para>The Host switches it for all players. For one that Raiders can carry, see <see cref="PortableLightSource"/>.
/// For the short Light of a Weapon, see <see cref="Weapons.WeaponLight"/>.</para>
/// </remarks>
[Tool]
public partial class LightSource : PointLight2D, ILightSource, IUsable
{
    // How far the sides of a cone fade on the screen, around the sharp edge the rules use.
    private const float ConeSoftnessInDegrees = 4;
    private const int ConeTextureSize = 256;
    private static readonly Color ConeOutline = new(1, 0.85f, 0.6f, 0.6f);

    // PROTOTYPE: fades from the middle of the cone to its sides, instead of only at the edge.
    [Export] public bool PrototypeFadesToTheSides { get; set; }

    [Export] private GradientTexture2D _falloff = null!;
    [Export] private AnimatedSprite2D? _look;

    private float _reachInTiles = 1;
    private float _widthInDegrees = 360;
    private bool _isOn = true;

    [Export]
    public float ReachInTiles
    {
        get => _reachInTiles;
        set
        {
            _reachInTiles = value;
            FitToReach();
        }
    }

    /// <summary>Zero for one that only reveals.</summary>
    [Export] public float HurtRadiusInTiles { get; private set; }

    [Export] public float HurtPerSecondAtCentre { get; private set; }

    /// <summary>All round at 360; less makes a cone that faces the way it is turned.</summary>
    [Export(PropertyHint.Range, "1,360,1")]
    public float WidthInDegrees
    {
        get => _widthInDegrees;
        set
        {
            _widthInDegrees = value;
            Shape();
        }
    }

    /// <summary>Whether a Raider can switch it; one that cannot is always on.</summary>
    [Export] public bool IsSwitchable { get; private set; }

    /// <summary>Set in the Level for the start; only Light Sources that are on count for the rules.</summary>
    [Export]
    public bool IsOn
    {
        get => _isOn;
        set
        {
            _isOn = value;
            ShowWhetherOn();
        }
    }

    public virtual Vector2 Centre => GlobalPosition;

    /// <summary>A cone faces the way it is turned.</summary>
    public Spread Spread => new(GlobalRotation, WidthInDegrees);

    public virtual Usage? Offers => IsSwitchable ? Usage.Switch : null;

    public override void _Ready()
    {
        Shape();
        ShowWhetherOn();
        if (!Engine.IsEditorHint())
        {
            IUsable.All.Add(this);
            Multiplayer.PeerConnected += TellLateJoiner;
        }
    }

    public override void _ExitTree()
    {
        if (!Engine.IsEditorHint())
        {
            Multiplayer.PeerConnected -= TellLateJoiner;
        }
    }

    public virtual void Use(Raider raider)
    {
        if (IsSwitchable)
        {
            Rpc(MethodName.Switch, !IsOn);
        }
    }

    public override void _Draw()
    {
        // The editor shows the Light all round, so that the scene does not keep a texture made for the cone.
        if (Engine.IsEditorHint() && !Spread.IsAllRound)
        {
            // Drawn turned with the Light Source, so the cone faces straight ahead.
            this.DrawSpreadOutline(Vector2.Zero, Spread with { Facing = 0 }, Tiles.ToPixels(ReachInTiles), ConeOutline);
        }
    }

    /// <summary>Someone who joins later starts from the Level as it was set up, not as it was changed since.</summary>
    protected virtual void TellLateJoiner(long playerId)
    {
        if (Multiplayer.IsServer() && IsSwitchable)
        {
            RpcId(playerId, MethodName.Switch, IsOn);
        }
    }

    [Rpc(CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Switch(bool on) => IsOn = on;

    // Builds the Light's texture, which only its width changes.
    private void Shape()
    {
        if (!IsNodeReady())
        {
            return;
        }

        QueueRedraw();
        if (Engine.IsEditorHint())
        {
            return;
        }

        Texture = Spread.IsAllRound ? _falloff : Cone();
        FitToReach();
    }

    private void FitToReach()
    {
        if (!IsNodeReady())
        {
            return;
        }

        QueueRedraw();
        if (!Engine.IsEditorHint())
        {
            TextureScale = 2 * Tiles.ToPixels(ReachInTiles) / Texture.GetWidth();
        }
    }

    // Switching only touches this, so it stays cheap.
    private void ShowWhetherOn()
    {
        if (!IsNodeReady() || Engine.IsEditorHint())
        {
            return;
        }

        Enabled = IsOn;
        if (IsOn)
        {
            ILightSource.AllOn.Add(this);
        }
        else
        {
            ILightSource.AllOn.Remove(this);
        }

        if (_look is not null)
        {
            _look.Modulate = IsOn ? Colors.White : Colors.DimGray;
            if (IsOn)
            {
                _look.Play();
            }
            else
            {
                _look.Pause();
            }
        }
    }

    /// <summary>The same falloff as all round, cut to the width with a soft edge.</summary>
    private ImageTexture Cone()
    {
        var image = Image.CreateEmpty(ConeTextureSize, ConeTextureSize, useMipmaps: false, Image.Format.Rgba8);
        var half = Spread.HalfWidth;
        var soft = Mathf.DegToRad(ConeSoftnessInDegrees);
        for (var x = 0; x < ConeTextureSize; x++)
        {
            for (var y = 0; y < ConeTextureSize; y++)
            {
                // From the centre, where the edge of the reach is 1.
                var offset = (new Vector2(x, y) + Vector2.One / 2) / ConeTextureSize * 2 - Vector2.One;
                var colour = _falloff.Gradient.Sample(offset.Length());
                colour.A *= Mathf.Clamp((half + soft / 2 - Mathf.Abs(offset.Angle())) / soft, 0, 1);
                if (PrototypeFadesToTheSides)
                {
                    colour.A *= Mathf.SmoothStep(0, 0.9f, 1 - Mathf.Abs(offset.Angle()) / half);
                }

                image.SetPixel(x, y, colour);
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
