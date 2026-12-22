using Game.Game.Common.Domain;
using Game.Game.Common.Service.JsonConverter;
using Game.Game.Example.Domain;
using Game.Game.Settings.Domain;
using Game.Game.Settings.Enum;
using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace Game.Tests.Common.Service;

// Round-trips every saved state of the game through real JSON, so a type that doesn't
// (de)serialize (dictionary keys, nullables, lists with defaults, private setters) fails here,
// not in a player's save file. Keep the type list in sync with the slots in GameLevel.
[TestFixture]
public class JsonConverterStateServiceTests
{
    private enum Weather
    {
        Calm,
        Rain,
        Storm,
    }

    // A state as a game writes them: enums (plain, nullable, in a list), a number and a computed property.
    private class Forecast
    {
        public Weather Today { get; set; }
        public Weather? Tomorrow { get; set; }
        public List<Weather> Week { get; set; } = [];
        public double Degrees { get; set; }
        public bool IsWet => Today != Weather.Calm;
    }

    // Another module's state of a name that is already taken.
    private static class OtherModule
    {
        public class IdState;
    }

    private JsonConverterStateService _converter = null!;

    [SetUp]
    public void SetUp()
    {
        _converter = new JsonConverterStateService();

        foreach (var type in new[] { typeof(IdState), typeof(NoteState), typeof(SettingsState), typeof(Forecast) })
        {
            _converter.Register(type);
        }
    }

    [Test]
    public void EveryGameState_SurvivesARoundTrip()
    {
        var note = new NoteState();
        note.ChangeText("4242", new DateTime(2026, 1, 1, 12, 0, 9));

        var json = _converter.Serialize([new IdState { Counter = 9 }, note]);
        var states = _converter.Deserialize(json);

        Assert.That(states, Has.Count.EqualTo(2));
        Assert.That(((IdState)states[0]!).Counter, Is.EqualTo(9));
        Assert.That(((NoteState)states[1]!).Text, Is.EqualTo("4242"));
        Assert.That(((NoteState)states[1]!).ChangedAt, Is.EqualTo(new DateTime(2026, 1, 1, 12, 0, 9)));
    }

    [Test]
    public void Settings_SurviveARoundTrip()
    {
        var settings = new SettingsState
        {
            DisplayMode = DisplayMode.Fullscreen,
            WindowWidth = 1920,
            WindowHeight = 1080,
            LanguageCode = "ru",
        };

        var loaded = (SettingsState)_converter.Deserialize(_converter.Serialize([settings]))[0]!;

        Assert.That(loaded.DisplayMode, Is.EqualTo(DisplayMode.Fullscreen));
        Assert.That(loaded.WindowWidth, Is.EqualTo(1920));
        Assert.That(loaded.WindowHeight, Is.EqualTo(1080));
        Assert.That(loaded.LanguageCode, Is.EqualTo("ru"));
    }

    // A settings file written before the language setting existed loads with the default, English.
    [Test]
    public void Settings_WithoutALanguage_LoadAsEnglish()
    {
        var json = "[{\"_cls\": \"SettingsState\", \"_obj\": {\"displayMode\": 1}}]";

        var loaded = (SettingsState)_converter.Deserialize(json)[0]!;

        Assert.That(loaded.DisplayMode, Is.EqualTo(DisplayMode.Fullscreen));
        Assert.That(loaded.LanguageCode, Is.EqualTo("en"));
    }

    // By name: a member added in the middle of an enum moves no saved value.
    [Test]
    public void Enums_AreWrittenByName()
    {
        var json = _converter.Serialize(
        [
            new SettingsState { DisplayMode = DisplayMode.Fullscreen },
            new Forecast { Today = Weather.Rain, Tomorrow = Weather.Storm, Week = [Weather.Calm, Weather.Storm] },
        ]);

        Assert.That(json, Does.Contain("\"displayMode\": \"Fullscreen\""));
        Assert.That(json, Does.Contain("\"today\": \"Rain\""));
        Assert.That(json, Does.Contain("\"tomorrow\": \"Storm\""), "a nullable enum");
        Assert.That(json, Does.Contain("\"Calm\""), "a list of enums");
        Assert.That(json, Does.Not.Match("\"(displayMode|today|tomorrow)\": \\d"));
    }

    // Files written while enums were saved as numbers.
    [Test]
    public void Enums_SavedAsNumbers_AreStillRead()
    {
        var json = "[{\"_cls\": \"Forecast\", \"_obj\": {\"today\": 1, \"tomorrow\": 2, \"week\": [0, 2]}}]";

        var forecast = (Forecast)_converter.Deserialize(json)[0]!;

        Assert.That(forecast.Today, Is.EqualTo(Weather.Rain));
        Assert.That(forecast.Tomorrow, Is.EqualTo(Weather.Storm));
        Assert.That(forecast.Week, Is.EqualTo(new[] { Weather.Calm, Weather.Storm }));
    }

    // A name the code no longer has (a member renamed or removed) is a broken file, not a silent default.
    [Test]
    public void Enum_WithAnUnknownName_ReadsAsNoStates()
    {
        var json = "[{\"_cls\": \"SettingsState\", \"_obj\": {\"displayMode\": \"NoSuchMode\"}}]";

        Assert.That(_converter.Deserialize(json), Is.Empty);
    }

    // What is computed from other fields is not data: written, it would be a field no one reads.
    [Test]
    public void ComputedProperties_AreNotWritten()
    {
        var json = _converter.Serialize([new Forecast { Today = Weather.Rain, Degrees = 4.5 }]);

        Assert.That(json, Does.Not.Contain("isWet"));
        Assert.That(json, Does.Contain("\"degrees\": 4.5"), "a saved property stays");
    }

    // A file written while they were: the extra field is skipped.
    [Test]
    public void ComputedProperties_InAnOlderFile_AreSkipped()
    {
        var json = "[{\"_cls\": \"Forecast\", \"_obj\": {\"today\": \"Rain\", \"isWet\": false}}]";

        var forecast = (Forecast)_converter.Deserialize(json)[0]!;

        Assert.That(forecast.Today, Is.EqualTo(Weather.Rain));
        Assert.That(forecast.IsWet, Is.True);
    }

    // A state is found by its class name alone: the second one would replace the first, whose saves never load.
    [Test]
    public void Register_TwoStatesOfOneName_Throws()
    {
        Assert.That(() => _converter.Register(typeof(OtherModule.IdState)), Throws.InvalidOperationException);
    }

    [Test]
    public void Register_TheSameStateAgain_IsFine()
    {
        Assert.That(() => _converter.Register(typeof(SettingsState)), Throws.Nothing);
    }

    // The one way a save can throw from inside: a number that JSON cannot hold (SaveService.Save turns it into
    // false and a reason).
    [Test]
    public void Serialize_ANumberJsonCannotHold_Throws()
    {
        var forecast = new Forecast { Degrees = double.NaN };

        Assert.That(() => _converter.Serialize([forecast]), Throws.InstanceOf<ArgumentException>());
    }

    // A truncated or malformed file reads as "no states", so a load is refused instead of crashing.
    [TestCase("")]
    [TestCase("[{\"_cls\": \"NoteState\", \"_obj\": {\"text\": \"12")]
    [TestCase("{}")]
    [TestCase("[1, 2]")]
    [TestCase("[{\"_obj\": null}]")]
    [TestCase("[{\"_cls\": \"NoteState\", \"_arr\": 5}]")]
    public void BrokenJson_ReadsAsNoStates(string json)
    {
        Assert.That(_converter.Deserialize(json), Is.Empty);
    }

    [Test]
    public void Serialize_SkipsUnregisteredTypes()
    {
        var converter = new JsonConverterStateService();
        converter.Register(typeof(IdState));

        var states = converter.Deserialize(converter.Serialize([new IdState(), new NoteState()]));

        // The slot count no longer matches, so SaveService.Load rejects such a file as a whole.
        Assert.That(states, Has.Count.EqualTo(1));
    }
}
