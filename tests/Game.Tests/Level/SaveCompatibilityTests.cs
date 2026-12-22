using Game.Game.Common.Domain;
using Game.Game.Common.Service.JsonConverter;
using Game.Game.Example.Domain;
using Game.Game.Settings.Domain;
using Game.Game.Settings.Enum;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Game.Tests.Level;

// Saves outlive the code that wrote them. The files in Saves/ were written by the game itself (a QA scenario that
// fills every state, saves and copies the file out — the qa-shots skill) and are never rewritten: a change that
// makes them unreadable or read differently — a slot moved, a state class or a saved property renamed, an enum
// member renamed or removed — fails here and not in a player's game. Such a change needs a new version of
// GameLevel.SavePath (and then a new file here) or code that reads the old form. A round trip
// (JsonConverterStateServiceTests) can't see any of this: it writes and reads with one code.
//
//   game.save               the game's save, every slot filled
//   settings.json           the settings in the current form: enums by name
//   settings_numbers.json   the same settings written while enums were saved as numbers
//   enum_names.txt          every member of every saved enum: a file holds only the names its game happened to use
//
// settings_numbers.json pins the order of the enum it holds: a member put in the middle of it fails here.
[TestFixture]
public class SaveCompatibilityTests
{
    // GameLevel's slots, in their order.
    public static readonly Type[] Slots =
    [
        typeof(IdState),
        typeof(NoteState),
    ];

    private JsonConverterStateService _converter = null!;

    [SetUp]
    public void SetUp()
    {
        _converter = new JsonConverterStateService();

        foreach (var type in Slots.Append(typeof(SettingsState)))
        {
            _converter.Register(type);
        }
    }

    [Test]
    public void ASaveOfTheGame_LoadsAsItWasWritten()
    {
        var states = _converter.Deserialize(Read("game.save"));

        Assert.That(states.Select(state => state?.GetType()), Is.EqualTo(Slots), "one state per slot, in order");
        Assert.That(((IdState)states[0]!).Counter, Is.EqualTo(42));

        var note = (NoteState)states[1]!;
        Assert.That(note.Text, Is.EqualTo("Note 2048, заметка"));
        // Written with the offset of the clock that stamped it: the moment is the same wherever the file is read.
        Assert.That(
            note.ChangedAt!.Value.ToUniversalTime(),
            Is.EqualTo(new DateTime(2026, 12, 22, 11, 34, 57, DateTimeKind.Utc).AddTicks(2052617))
        );
    }

    [TestCase("settings.json")]
    [TestCase("settings_numbers.json")]
    public void TheSettingsOfTheGame_LoadAsTheyWereWritten(string file)
    {
        var settings = (SettingsState)_converter.Deserialize(Read(file)).Single()!;

        Assert.That(settings.DisplayMode, Is.EqualTo(DisplayMode.Fullscreen));
        Assert.That((settings.WindowWidth, settings.WindowHeight), Is.EqualTo((1600, 900)));
        Assert.That(settings.LanguageCode, Is.EqualTo("ru"));
    }

    // Written again, a current file comes out the same: nothing was added to the saved form or dropped from it
    // unnoticed. A new saved property fails this — write a new file with the game (see the class comment) once the
    // old one still loads with the property's default.
    [TestCase("game.save")]
    [TestCase("settings.json")]
    public void ACurrentFile_WrittenAgain_IsTheSame(string file)
    {
        var text = Read(file).ReplaceLineEndings("\n");
        var again = _converter.Serialize(_converter.Deserialize(text)).ReplaceLineEndings("\n");

        Assert.That(MomentsInUtc(again), Is.EqualTo(MomentsInUtc(text)));
    }

    // Enums are saved by name, so a name once written is kept for good: a member renamed or removed turns every
    // save that holds it into "no save". Adding a member is fine — its line is added to the list here.
    [Test]
    public void SavedEnumNames_AreOnlyAddedTo()
    {
        var kept = Read("enum_names.txt").Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim()).ToList();
        var now = SavedEnumNames();

        Assert.That(kept.Except(now), Is.Empty,
            "a saved enum's member was renamed or removed: the saves that hold its name no longer load");
        Assert.That(now.Except(kept), Is.Empty,
            "a new member of a saved enum: add its line to Saves/enum_names.txt, it is kept from now on");
    }

    // "Enum.Member" for every enum a saved state holds, however deep (lists, dictionaries, nullables).
    private static SortedSet<string> SavedEnumNames()
    {
        var names = new SortedSet<string>(StringComparer.Ordinal);
        var seen = new HashSet<Type>();

        foreach (var slot in Slots.Append(typeof(SettingsState)))
        {
            CollectEnumNames(slot, seen, names);
        }

        return names;
    }

    private static void CollectEnumNames(Type type, HashSet<Type> seen, SortedSet<string> names)
    {
        type = Nullable.GetUnderlyingType(type) ?? type.GetElementType() ?? type;

        if (!seen.Add(type))
        {
            return;
        }

        if (type.IsEnum)
        {
            names.UnionWith(Enum.GetNames(type).Select(name => $"{type.Name}.{name}"));

            return;
        }

        // What is written: the properties of the game's own classes the serializer takes, and what a collection
        // holds.
        var saved = type.Assembly == typeof(IdState).Assembly
            ? type.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(IsWritten)
                .Select(property => property.PropertyType)
            : [];

        foreach (var inner in type.GetGenericArguments().Concat(saved))
        {
            CollectEnumNames(inner, seen, names);
        }
    }

    private static bool IsWritten(PropertyInfo property)
    {
        return property.SetMethod?.IsPublic == true && property.GetCustomAttribute<JsonIgnoreAttribute>() == null;
    }

    // A time is written with the offset of the machine that writes it: the same moment reads "…16:34:57+05:00" on
    // one and "…11:34:57+00:00" on another. Both texts are compared with every such time as its moment in UTC.
    private static string MomentsInUtc(string json)
    {
        return Regex.Replace(
            json,
            @"""(\d{4}-\d\d-\d\dT[\d:.]+(?:Z|[+-]\d\d:\d\d))""",
            match => DateTimeOffset.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)
                .UtcDateTime.ToString("O", CultureInfo.InvariantCulture)
        );
    }

    private static string Read(string file)
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (!File.Exists(Path.Combine(directory.FullName, "project.godot")))
        {
            directory = directory.Parent!;
        }

        return File.ReadAllText(Path.Combine(directory.FullName, "tests", "Game.Tests", "Level", "Saves", file));
    }
}
