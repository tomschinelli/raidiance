using System;
using System.Linq;
using Godot;
using Raidiance.Shared;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. Shows <see cref="PrototypeOptions"/> at the top right of the screen, as buttons and sliders. The Host sets
/// them there, and the other players see them change. The Tab key hides it.
/// </summary>
/// <remarks>
/// To add an option, add it to <see cref="PrototypeOptions"/> and give it a row in <see cref="_Ready"/>.
/// </remarks>
public partial class OptionsPanel : CanvasLayer
{
    private const float Margin = 12;
    private const int FontSize = 11;
    private const float NameWidth = 106;
    private const float SliderWidth = 38;
    private const float ValueWidth = 30;

    // Tight, because the panel lies over the Raid.
    private const int BetweenRows = 2;

    private const string Keys = "Q  Lantern      Shift  Focus      Left click or Space  Banelight\n"
        + "Right click or 1 to 5  Mode      E  take a Banelamp      Tab  hide this";

    private static readonly Color Plate = new(0.06f, 0.04f, 0.09f, 0.85f);
    private static readonly Color Chosen = new(1, 0.72f, 0.15f);
    private static readonly Color Writing = new(0.88f, 0.87f, 0.92f);
    private static readonly Color Quiet = new(0.62f, 0.6f, 0.68f);

    // Paler for the others, so that it does not look like something they can click on.
    private static readonly Color OnlyToLookAt = new(1, 1, 1, 0.7f);

    [Export] private PrototypeOptions _options = null!;

    private readonly PanelContainer _box = new() { Name = "Box" };

    // It breaks the lines like a text. So short rows share one, and the panel covers less of the Raid.
    private readonly HFlowContainer _rows = new() { Name = "Rows" };

    // While it shows other values, so that this does not count as the player moving a slider.
    private bool _isRefreshing;
    private Action? _refresh;

    /// <summary>Whether the mouse is for the panel now, and not for the Raid.</summary>
    public bool IsUnderMouse => Visible && _box.GetGlobalRect().HasPoint(_box.GetGlobalMousePosition());

    public override void _Ready()
    {
        Layer = ScreenLayers.AboveTheCover;
        AddBox();
        AddWords(_options.IsSetHere ? "Options, for everyone in the Raid" : "Options, only the Host sets them", Writing);
        AddChoice("Banelamps", ["Narrow, wide, between", "All alike", "Each in its own way"],
            () => (int)_options.Differ, choice => _options.ChooseDiffer((HowBanelampsDiffer)choice));
        AddChoice("Shape in beam", ["Off", "On"],
            () => _options.ShowsShapeOnFloor ? 1 : 0, choice => _options.ChooseShapeOnFloor(choice > 0));
        AddChoice("Colour", ["All violet", "Each its own"],
            () => _options.HasOwnColours ? 1 : 0, choice => _options.ChooseOwnColours(choice > 0));
        AddChoice("Invincible", ["Off", "On"],
            () => _options.AreRaidersInvincible ? 1 : 0, choice => _options.ChooseInvincibleRaiders(choice > 0));
        AddChoice("Grid size", [.. BanelampShapes.GridSizes.Select(size => $"{size}×{size}")],
            () => Array.IndexOf(BanelampShapes.GridSizes, _options.GridSize), choice => _options.ChooseGridSize(BanelampShapes.GridSizes[choice]));
        AddChoice("Hidden Pattern fills", ["Only a sound", "Its cells fill", "Enemy glows"],
            () => (int)_options.HiddenFill, choice => _options.ChooseHiddenFill((HowHiddenFillShows)choice));
        AddChoice("Start again with", ["Dummies only", "Small Stalkers too", "The big one too"],
            () => (int)_options.Round, choice => _options.StartAgainWith((Round)choice));
        AddFightNumbers();
        AddSlider("Enemy trembles by", "Tremble", () => _options.TremblesByPixels, _options.SetTremble,
            () => (0, 5, 0.25), value => value > 0 ? $"{value:0.##} px" : "Off");
        AddSlider("Focus hums", "HumVolume", () => _options.HumVolume, _options.SetHumVolume,
            () => (0, 3, 0.1), value => value > 0 ? $"{value * 100:0}%" : "Off");
        AddSlider("Reveal sounds", "RevealVolume", () => _options.RevealVolume, _options.SetRevealVolume,
            () => (0, 3, 0.1), value => value > 0 ? $"{value * 100:0}%" : "Off");
        AddBeams();
        AddWords(Keys, Quiet);
        _options.Changed += Refresh;
        Refresh();
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { PhysicalKeycode: Key.Tab, Pressed: true, Echo: false })
        {
            Visible = !Visible;
        }
    }

    // --- Helpers ---

    private void Refresh()
    {
        _isRefreshing = true;
        _refresh?.Invoke();
        _isRefreshing = false;
    }

    private void AddBox()
    {
        var look = new StyleBoxFlat { BgColor = Plate };
        look.SetContentMarginAll(8);
        look.SetCornerRadiusAll(4);
        _box.AddThemeStyleboxOverride("panel", look);
        _box.Theme = new Theme { DefaultFontSize = FontSize };
        _rows.AddThemeConstantOverride("v_separation", BetweenRows);
        _box.AddChild(_rows);
        AddChild(_box);
        _box.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight, margin: (int)Margin);
        _box.GrowHorizontal = Control.GrowDirection.Begin;
    }

    private void AddWords(string words, Color colour)
    {
        var label = NewLabel(words, width: 0);
        label.AddThemeColorOverride("font_color", colour);
        _rows.AddChild(label);
    }

    /// <summary>A row of buttons, with the chosen one highlighted.</summary>
    private void AddChoice(string name, string[] choices, Func<int> chosen, Action<int> choose)
    {
        var row = new HBoxContainer { Name = name };
        row.AddChild(NewName(name));
        var group = new ButtonGroup();
        for (var index = 0; index < choices.Length; index++)
        {
            var number = index;
            var button = OnlyForHost(new Button { Name = $"Choice{number}", Text = choices[number], ToggleMode = true, ButtonGroup = group });
            button.AddThemeStyleboxOverride("pressed", ChosenLook());
            button.AddThemeColorOverride("font_pressed_color", Colors.Black);
            button.AddThemeColorOverride("font_hover_pressed_color", Colors.Black);
            button.Pressed += () => choose(number);
            _refresh += () => button.SetPressedNoSignal(chosen() == number);
            row.AddChild(button);
        }

        _rows.AddChild(row);
    }

    private void AddFightNumbers()
    {
        AddFightNumber("Ward opens in", FightNumber.Open);
        AddFightNumber("closes in", FightNumber.Close);
        AddFightNumber("Pattern fills in", FightNumber.Fill);
        AddFightNumber("Walks in beam", FightNumber.WalkInBeam);
    }

    private void AddFightNumber(string name, FightNumber number)
    {
        var isShare = number is FightNumber.WalkInBeam;
        AddSlider(name, $"Fight{number}", () => _options.Get(number), value => _options.Set(number, value),
            () => isShare ? (0.05, 1, 0.05) : (0.5, 10, 0.5), value => isShare ? $"{value * 100:0}%" : $"{value:0.#} s");
    }

    /// <summary>A slider with its name before it.</summary>
    private void AddSlider(
        string label, string name, Func<float> get, Action<float> set, Func<(double Least, double Most, double Step)> range, Func<float, string> inWords)
    {
        var cell = NewSlider(name, get, set, range, inWords);
        var labelBefore = NewName(label);
        cell.AddChild(labelBefore);
        cell.MoveChild(labelBefore, 0);
        _rows.AddChild(cell);
    }

    /// <summary>A table with a slider for each number of each beam.</summary>
    private void AddBeams()
    {
        var table = new GridContainer { Name = "Beams", Columns = 1 + Enum.GetValues<BeamNumber>().Length };
        table.AddThemeConstantOverride("v_separation", BetweenRows);
        table.AddChild(NewLabel("", NameWidth));
        foreach (var number in Enum.GetValues<BeamNumber>())
        {
            table.AddChild(NewLabel(number.ToString(), width: 0));
        }

        foreach (var beam in Enum.GetValues<Beam>())
        {
            table.AddChild(NewName(beam.ToString()));
            foreach (var number in Enum.GetValues<BeamNumber>())
            {
                table.AddChild(NewSlider(beam, number));
            }
        }

        _rows.AddChild(table);
    }

    private HBoxContainer NewSlider(Beam beam, BeamNumber number) => NewSlider(
        $"{beam}{number}", () => _options.Get(beam, number), value => _options.Set(beam, number, value),
        () => RangeOf(_options.FormOf(beam), number), value => InWords(_options.FormOf(beam), number, value));

    private HBoxContainer NewSlider(
        string name, Func<float> get, Action<float> set, Func<(double Least, double Most, double Step)> range, Func<float, string> inWords)
    {
        var slider = OnlyForHost(new HSlider
        {
            Name = "Slider",
            CustomMinimumSize = new Vector2(SliderWidth, 0),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        });
        var value = NewLabel("", ValueWidth);
        slider.ValueChanged += changed =>
        {
            if (!_isRefreshing)
            {
                set((float)changed);
            }
        };
        _refresh += () =>
        {
            var now = get();
            (slider.MinValue, slider.MaxValue, slider.Step) = range();
            slider.Value = now;
            value.Text = inWords(now);
        };
        var cell = new HBoxContainer { Name = name };
        cell.AddChild(slider);
        cell.AddChild(value);
        return cell;
    }

    private static (double Least, double Most, double Step) RangeOf(BeamForm form, BeamNumber number) => (number, form) switch
    {
        (BeamNumber.Width, BeamForm.Cone) => (5, 180, 5),
        (BeamNumber.Width, BeamForm.Strip) => (0.4, 3, 0.2),
        (BeamNumber.Width, BeamForm.Circle) => (1, 10, 0.5),
        (BeamNumber.Reach, _) => (2, 24, 1),
        (BeamNumber.Shake, _) => (0, 15, 1),
        _ => (0.1, 1.5, 0.1),
    };

    // "t" is for tiles.
    private static string InWords(BeamForm form, BeamNumber number, float value) => number switch
    {
        BeamNumber.Width when form is not BeamForm.Cone => $"{value:0.#} t",
        BeamNumber.Width or BeamNumber.Shake => $"{value:0}°",
        BeamNumber.Reach => $"{value:0} t",
        _ => $"{value * 100:0}%",
    };

    /// <summary>The others only look at it. No one gets to it with the keys, because those are for the Raider.</summary>
    private T OnlyForHost<T>(T control)
        where T : Control
    {
        control.FocusMode = Control.FocusModeEnum.None;
        control.MouseFilter = _options.IsSetHere ? Control.MouseFilterEnum.Stop : Control.MouseFilterEnum.Ignore;
        control.Modulate = _options.IsSetHere ? Colors.White : OnlyToLookAt;
        return control;
    }

    // At the right, next to its own buttons. Else it would look like a part of the choice before it on the same line.
    private static Label NewName(string name)
    {
        var label = NewLabel(name, NameWidth);
        label.HorizontalAlignment = HorizontalAlignment.Right;
        return label;
    }

    private static Label NewLabel(string words, float width) =>
        new() { Text = words, CustomMinimumSize = new Vector2(width, 0) };

    private static StyleBoxFlat ChosenLook()
    {
        var look = new StyleBoxFlat { BgColor = Chosen };
        look.SetContentMarginAll(4);
        look.SetCornerRadiusAll(3);
        return look;
    }
}
