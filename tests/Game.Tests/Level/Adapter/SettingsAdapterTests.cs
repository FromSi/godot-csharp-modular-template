using Game.Game.Common.Enum;
using Game.Game.Common.Repository;
using Game.Game.Common.Service;
using Game.Game.Common.Service.FileHandler;
using Game.Game.Level.Adapter;
using Game.Game.Settings.Domain;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;

namespace Game.Tests.Level.Adapter;

[TestFixture]
public class SettingsAdapterTests
{
    private List<string> _logged = null!;

    [SetUp]
    public void SetUp()
    {
        _logged = [];
    }

    [Test]
    public void SettingsFileStore_WritesOnlyTheSettingsToTheirFile()
    {
        var repository = new SingleRepository<SettingsState>();
        var settings = new SettingsState { WindowWidth = 1920, WindowHeight = 1080 };
        repository.Update(settings);
        var file = new Mock<IJsonStateFileHandlerService>();
        var slot = new StateSlot<SettingsState>(repository, () => new SettingsState());

        new SettingsFileStore(new SaveService("settings.json", file.Object, [slot]), _logged.Add).Save();

        file.Verify(f => f.Store(
            It.Is<List<object?>>(data => data.Count == 1 && data[0] == settings),
            "settings.json",
            It.IsAny<bool>()
        ), Times.Once);
        Assert.That(_logged, Is.Empty);
    }

    // The player isn't told (the choice holds until the game is closed), the log is.
    [Test]
    public void SettingsFileStore_LogsAFailedWrite()
    {
        var repository = new SingleRepository<SettingsState>();
        repository.Update(new SettingsState());
        var file = new Mock<IJsonStateFileHandlerService>();
        file.Setup(f => f.Store(It.IsAny<List<object?>>(), "settings.json", It.IsAny<bool>()))
            .Returns(FileError.AccessDenied);
        var slot = new StateSlot<SettingsState>(repository, () => new SettingsState());

        new SettingsFileStore(new SaveService("settings.json", file.Object, [slot]), _logged.Add).Save();

        Assert.That(_logged, Is.EqualTo(new[] { "Could not write the settings file: AccessDenied" }));
    }
}
