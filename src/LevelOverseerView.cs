using System.Collections.Generic;
using System.Linq;
using Godot;
using Raidiance.Enemies;
using Raidiance.Levels;
using Raidiance.Raiders;
using Raidiance.Shared;
using Raidiance.Sight;
using Raidiance.Weapons;

namespace Raidiance;

/// <summary>
/// The debug view for developers. It draws the results of <see cref="LevelOverseer"/> on the screen of the Host, such
/// as who sees whom. It also draws how far a Swing of each Raider reaches.
/// </summary>
/// <remarks>
/// Push F3 to show or hide it. It is only in debug builds.
/// </remarks>
public partial class LevelOverseerView : CanvasLayer
{
    private const Key Toggle = Key.F3;
    private const float RingRadiusInTiles = 0.55f;
    // Line of Sight itself has no end; this only shows which way it goes.
    private const float FieldOfViewRadiusInTiles = 4;
    private const float SightingRadiusInTiles = 0.25f;
    private const int FontSize = 10;

    private static readonly Color Exposed = Colors.Yellow;
    private static readonly Color NotExposed = Colors.SlateGray;
    private static readonly Color Seeing = Colors.LimeGreen;
    private static readonly Color Hurting = Colors.Red;
    private static readonly Color Sighting = Colors.Magenta;
    private static readonly Color SwingReach = Colors.Cyan;

    private Node2D _drawing = null!;

    public required LevelOverseer LevelOverseer { get; init; }

    public override void _Ready()
    {
        Layer = ScreenLayers.AboveTheCover;
        FollowViewportEnabled = true;
        Visible = false;

        _drawing = new Node2D();
        _drawing.Draw += DrawAll;
        AddChild(_drawing);
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Keycode: Toggle, Pressed: true, Echo: false })
        {
            Visible = !Visible;
        }
    }

    public override void _Process(double delta) => _drawing.QueueRedraw();

    /// <summary>The text beside a character, also while the view is hidden.</summary>
    public string Describe(Node characterNode)
    {
        var character = (ICharacter)characterNode;
        var seen = SeenBy(character).Cast<Node>().Select(other => other.Name.ToString()).ToArray();
        string[] lines =
        [
            LevelOverseer.IsExposed(character.Centre) ? "exposed" : "not exposed",
            $"sees {(seen.Length > 0 ? string.Join(", ", seen) : "no one")}",
            $"hurt {LevelOverseer.HurtTo(character):0.0}",
        ];
        string[] own = character switch
        {
            Enemy enemy => [enemy.State, .. DescribeSighting(enemy)],
            Raider raider => [$"health {raider.HealthFraction:0.00}", .. DescribeDowned(raider)],
            PracticeDummy dummy => [$"grid {dummy.RevealedShare:0%} revealed"],
            _ => [],
        };
        return string.Join('\n', [.. lines, .. own]);
    }

    private static string[] DescribeDowned(Raider raider) => raider.IsDowned ? ["Downed"] : [];

    private static string[] DescribeSighting(Enemy enemy) =>
        enemy.Sighting is { } spot ? [$"Sighting at {spot.X:0}, {spot.Y:0}"] : [];

    private ICharacter[] SeenBy(ICharacter viewer) =>
        [.. Characters().Where(other => other != viewer && LevelOverseer.Sees(viewer, other))];

    private IReadOnlyList<ICharacter> Characters() => ICharacter.All.Members(GetTree());

    private void DrawAll()
    {
        foreach (var light in ILightSource.AllOn.Members(GetTree()))
        {
            DrawHurtRadius(light);
        }

        foreach (var character in Characters())
        {
            DrawCharacter(character);
        }

        // No Raider is ever hurt, so this is how to look around inside a Hurt Radius.
        var mouse = _drawing.GetGlobalMousePosition();
        Write(mouse, $"Light hurts {LevelOverseer.HurtAt(mouse):0.0} here", Hurting);
    }

    private void DrawCharacter(ICharacter character)
    {
        var color = LevelOverseer.IsExposed(character.Centre) ? Exposed : NotExposed;
        DrawRing(character.Centre, RingRadiusInTiles, color);
        Write(character.Centre, Describe((Node)character), color);

        if (character is Enemy enemy)
        {
            DrawFieldOfView(character);
            DrawSighting(enemy);
        }

        if (character is Raider { Weapon: Sword sword } raider)
        {
            DrawSwingReach(raider, sword);
        }

        foreach (var seen in SeenBy(character))
        {
            // Starts beside the viewer, so that two who see each other get two lines.
            var aside = character.Centre.DirectionTo(seen.Centre).Orthogonal() * Tiles.ToPixels(0.15f);
            _drawing.DrawLine(character.Centre + aside, seen.Centre, Seeing);
        }
    }

    private void DrawHurtRadius(ILightSource light) =>
        _drawing.DrawSpreadOutline(light.Centre, light.Spread, Tiles.ToPixels(light.HurtRadiusInTiles), Hurting);

    private void DrawFieldOfView(ICharacter character) => _drawing.DrawSpreadOutline(character.Centre,
        new Spread(character.Aim, character.FieldOfViewInDegrees), Tiles.ToPixels(FieldOfViewRadiusInTiles), Seeing);

    /// <summary>The blade touches what has its edge within this.</summary>
    private void DrawSwingReach(Raider raider, Sword sword) => _drawing.DrawSpreadOutline(raider.Centre,
        new Spread(raider.Aim, sword.WidthInDegrees), Tiles.ToPixels(sword.ReachInTiles), SwingReach);

    /// <summary>A dashed line, so that it does not pass for seeing them.</summary>
    private void DrawSighting(Enemy enemy)
    {
        if (enemy.Sighting is { } spot)
        {
            _drawing.DrawDashedLine(enemy.Centre, spot, Sighting, dash: Tiles.ToPixels(0.25f));
            DrawRing(spot, SightingRadiusInTiles, Sighting);
        }
    }

    private void DrawRing(Vector2 centre, float radiusInTiles, Color color) =>
        _drawing.DrawArc(centre, Tiles.ToPixels(radiusInTiles), 0, Mathf.Tau, pointCount: 48, color);

    private void Write(Vector2 beside, string text, Color color) =>
        _drawing.DrawMultilineString(ThemeDB.FallbackFont, beside + Vector2.One * Tiles.ToPixels(0.6f), text,
            fontSize: FontSize, modulate: color);
}
