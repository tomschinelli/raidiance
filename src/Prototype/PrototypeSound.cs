using Godot;
using Raidiance.Shared;

namespace Raidiance.Prototype;

/// <summary>
/// PROTOTYPE. One generated sound that everyone nearby hears from where it is. No Enemy Senses it.
/// </summary>
/// <remarks>Call <see cref="PlayWhile"/> in each frame for one that loops, and <see cref="PlayOnce"/> for the others.</remarks>
public partial class PrototypeSound : AudioStreamPlayer2D
{
    private const float HeardWithinInTiles = 20;

    // So that a sound does not break off with a click.
    private const float FadeSeconds = 0.15f;

    private readonly float _fullVolume;

    /// <param name="file">In <c>sounds</c>, without its ending.</param>
    /// <param name="volumeInDecibels">Once it has faded in.</param>
    public PrototypeSound(string name, string file, float volumeInDecibels)
    {
        Name = name;
        Stream = GD.Load<AudioStream>($"res://sounds/{file}.wav");
        VolumeDb = volumeInDecibels;
        MaxDistance = Tiles.ToPixels(HeardWithinInTiles);
        PanningStrength = 2;
        _fullVolume = VolumeLinear;
    }

    /// <param name="loudness">As a share of its full volume. With 0, it does not play.</param>
    public void PlayOnce(float loudness = 1)
    {
        if (loudness > 0)
        {
            VolumeLinear = _fullVolume * loudness;
            Play();
        }
    }

    /// <summary>For each frame: fades in while it should play, and out afterwards.</summary>
    /// <param name="loudness">As a share of its full volume.</param>
    public void PlayWhile(bool shouldPlay, float seconds, float loudness = 1)
    {
        if (shouldPlay && loudness > 0 && !Playing)
        {
            VolumeLinear = 0;
            Play();
        }

        if (!Playing)
        {
            return;
        }

        var wanted = shouldPlay ? _fullVolume * loudness : 0;
        VolumeLinear = Mathf.MoveToward(VolumeLinear, wanted, _fullVolume * Mathf.Max(1, loudness) * seconds / FadeSeconds);
        if (wanted == 0 && VolumeLinear == 0)
        {
            Stop();
        }
    }
}
