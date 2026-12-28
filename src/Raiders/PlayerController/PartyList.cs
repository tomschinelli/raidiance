using System;
using System.Collections.Generic;
using Godot;
using Raidiance.Shared;

namespace Raidiance.Raiders;

/// <summary>
/// The Party List: it shows a player the name of each other Raider, and who of them is Downed. It is at the top left
/// of the screen. All names have the same light color.
/// </summary>
/// <remarks>
/// <para><see cref="Game"/> has one on each computer. It reads the <see cref="Raider"/> objects there, so a Raider who
/// leaves is no longer on the list. <see cref="Connecting.PartyConnection"/> knows the names.</para>
/// <para>It shows no Health and no position, and it changes without a flash or a sound.</para>
/// </remarks>
public partial class PartyList : CanvasLayer
{
    private const float Margin = 16;
    private const int FontSize = 18;
    private const int OutlineSize = 4;

    private static readonly Color NameColour = new("d8d8e0");

    private readonly Func<long, string> _nameOf;
    private readonly VBoxContainer _rows = new()
    {
        Name = "Rows",
        Position = new Vector2(Margin, Margin),
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    // What each row says. Kept, because new words in every frame are work for the garbage collector.
    private readonly List<(string Name, bool IsDowned)> _written = [];

    private long _idOfPlayerHere;

    public PartyList(Func<long, string> nameOf) => _nameOf = nameOf;

    public override void _Ready()
    {
        Layer = ScreenLayers.AboveTheCover;
        // Kept from the start: once the connection has ended, this computer takes the id of the Host.
        _idOfPlayerHere = Multiplayer.GetUniqueId();
        AddChild(_rows);
    }

    public override void _Process(double delta)
    {
        var raiders = Raider.All.Members(GetTree());
        var count = 0;
        for (var index = 0; index < raiders.Count; index++)
        {
            if (raiders[index].PlayerId != _idOfPlayerHere)
            {
                Write(count++, raiders[index]);
            }
        }

        while (_written.Count > count)
        {
            var last = _rows.GetChild(_written.Count - 1);
            _rows.RemoveChild(last);
            last.QueueFree();
            _written.RemoveAt(_written.Count - 1);
        }
    }

    private void Write(int row, Raider raider)
    {
        if (row == _written.Count)
        {
            _rows.AddChild(NewRow());
            _written.Add(default);
        }

        var label = _rows.GetChild<Label>(row);
        var written = (Name: _nameOf(raider.PlayerId), raider.IsDowned);
        if (_written[row] != written)
        {
            _written[row] = written;
            label.Text = written.IsDowned ? $"{written.Name} (Downed)" : written.Name;
        }
    }

    private static Label NewRow()
    {
        var row = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        row.AddThemeFontSizeOverride("font_size", FontSize);
        row.AddThemeColorOverride("font_color", NameColour);
        // Legible also over a lit floor.
        row.AddThemeColorOverride("font_outline_color", Colors.Black);
        row.AddThemeConstantOverride("outline_size", OutlineSize);
        return row;
    }
}
