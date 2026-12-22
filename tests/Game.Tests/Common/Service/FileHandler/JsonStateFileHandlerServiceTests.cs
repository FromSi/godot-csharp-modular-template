using Game.Game.Common.Enum;
using Game.Game.Common.Service;
using Game.Game.Common.Service.FileHandler;
using Game.Game.Common.Service.JsonConverter;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using FileAccess = Godot.FileAccess;

namespace Game.Tests.Common.Service.FileHandler;

// Writes go through path.tmp, are read back, and only then replace the save, so a failed write
// never damages the previous one.
[TestFixture]
public class JsonStateFileHandlerServiceTests
{
    private const string Path = "user://saves/game.save";
    private const string TempPath = Path + ".tmp";
    private const string RootPath = "user://settings.json";
    private const string RootTempPath = RootPath + ".tmp";
    private const string Json = "[{\"_cls\":\"Note\"}]";

    private Mock<IOsService> _os = null!;
    private Mock<IFileSystemService> _fileSystem = null!;
    private Mock<IJsonConverterStateService> _converter = null!;
    private Mock<IFileAccess> _file = null!;
    private JsonStateFileHandlerService _service = null!;
    private string _written = "";

    [SetUp]
    public void SetUp()
    {
        _os = new Mock<IOsService>();
        _fileSystem = new Mock<IFileSystemService>();
        _converter = new Mock<IJsonConverterStateService>();
        _file = new Mock<IFileAccess>();
        _written = "";

        _converter.Setup(c => c.Serialize(It.IsAny<List<object?>>())).Returns(Json);
        _file.Setup(f => f.StoreString(It.IsAny<string>())).Callback<string>(text => _written = text);
        _file.Setup(f => f.GetAsText()).Returns(() => _written);
        _fileSystem.Setup(s => s.DirExists("user://saves")).Returns(true);
        _fileSystem.Setup(s => s.FileExists(TempPath)).Returns(true);
        _fileSystem.Setup(s => s.Open(TempPath, It.IsAny<FileAccess.ModeFlags>())).Returns(_file.Object);
        _fileSystem.Setup(s => s.Rename(TempPath, Path)).Returns(FileError.Ok);

        _service = new JsonStateFileHandlerService(_os.Object, _fileSystem.Object, _converter.Object);
    }

    [Test]
    public void Store_WritesTheTempFileThenReplacesTheSave()
    {
        Assert.That(_service.Store([], Path), Is.EqualTo(FileError.Ok));

        Assert.That(_written, Is.EqualTo(Json));
        _fileSystem.Verify(s => s.Open(Path, It.IsAny<FileAccess.ModeFlags>()), Times.Never);
        _fileSystem.Verify(s => s.Rename(TempPath, Path), Times.Once);
    }

    [Test]
    public void Store_KeepsTheOldSaveWhenTheReadBackDiffers()
    {
        _file.Setup(f => f.GetAsText()).Returns("[{\"_cls\"");   // the disk filled up mid-write

        Assert.That(_service.Store([], Path), Is.EqualTo(FileError.Failed));

        _fileSystem.Verify(s => s.Remove(TempPath), Times.Once);
        _fileSystem.Verify(s => s.Rename(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void Store_KeepsTheOldSaveWhenTheTempFileDoesNotOpen()
    {
        _fileSystem.Setup(s => s.Open(TempPath, It.IsAny<FileAccess.ModeFlags>())).Returns((IFileAccess?)null);

        Assert.That(_service.Store([], Path), Is.EqualTo(FileError.FileCantOpen));

        _fileSystem.Verify(s => s.Rename(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void Store_ReportsAFailedReplace()
    {
        _fileSystem.Setup(s => s.Rename(TempPath, Path)).Returns(FileError.AccessDenied);

        Assert.That(_service.Store([], Path), Is.EqualTo(FileError.AccessDenied));
    }

    // The written and checked temporary file is what LoadUnfinished reads: a failed replace must not delete it.
    [Test]
    public void Store_AFailedReplaceLeavesTheWrittenFile()
    {
        _fileSystem.Setup(s => s.Rename(TempPath, Path)).Returns(FileError.Failed);

        _service.Store([], Path);

        _fileSystem.Verify(s => s.Remove(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void FinishUnfinished_MovesTheWrittenFileIntoPlace()
    {
        _fileSystem.Setup(s => s.Rename(TempPath, Path)).Returns(FileError.AccessDenied);

        Assert.That(_service.FinishUnfinished(Path), Is.EqualTo(FileError.AccessDenied));

        _fileSystem.Verify(s => s.Rename(TempPath, Path), Times.Once);
        _fileSystem.Verify(s => s.Open(It.IsAny<string>(), It.IsAny<FileAccess.ModeFlags>()), Times.Never);
    }

    // Where replacing a file is two steps (Windows: the old one deleted, the new one moved in), a save cut off
    // between them leaves no file, only the written and checked temporary one.
    [Test]
    public void LoadUnfinished_ReadsTheFileASaveDidNotMoveIntoPlace()
    {
        var states = new List<object?> { "state" };
        _fileSystem.Setup(s => s.Rename(TempPath, Path)).Returns(FileError.Failed);
        _converter.Setup(c => c.Deserialize(Json)).Returns(states);
        _service.Store([], Path);

        Assert.That(_service.LoadUnfinished(Path), Is.SameAs(states));
        Assert.That(_service.Load(Path), Is.Empty, "the file itself is not there");
    }

    [Test]
    public void LoadUnfinished_WithNoSuchFile_IsEmpty()
    {
        _fileSystem.Setup(s => s.FileExists(TempPath)).Returns(false);

        Assert.That(_service.LoadUnfinished(Path), Is.Empty);
    }

    [Test]
    public void Store_EncryptsInProduction()
    {
        _os.Setup(o => o.IsProduction()).Returns(true);
        _fileSystem
            .Setup(s => s.OpenEncryptedWithPass(TempPath, It.IsAny<FileAccess.ModeFlags>(), It.IsAny<string>()))
            .Returns(_file.Object);

        Assert.That(_service.Store([], Path), Is.EqualTo(FileError.Ok));

        _fileSystem.Verify(s => s.Open(It.IsAny<string>(), It.IsAny<FileAccess.ModeFlags>()), Times.Never);
    }

    // "user:/" is a relative path to Godot: it would make a folder "user:" where the game was started.
    [Test]
    public void Store_AFileInTheRootNeedsNoFolderMade()
    {
        SetUpRootFile();
        _fileSystem.Setup(s => s.DirExists("user://")).Returns(true);

        Assert.That(_service.Store([], RootPath), Is.EqualTo(FileError.Ok));

        _fileSystem.Verify(s => s.MakeDirRecursive(It.IsAny<string>()), Times.Never);
    }

    [Test]
    public void Store_AMissingRootIsMadeByItsWholeName()
    {
        SetUpRootFile();

        Assert.That(_service.Store([], RootPath), Is.EqualTo(FileError.Ok));

        _fileSystem.Verify(s => s.MakeDirRecursive("user://"), Times.Once);
        _fileSystem.Verify(s => s.MakeDirRecursive(It.IsAny<string>()), Times.Once);
    }

    [Test]
    public void Store_MakesTheMissingFolderOfTheFile()
    {
        _fileSystem.Setup(s => s.DirExists("user://saves")).Returns(false);

        Assert.That(_service.Store([], Path), Is.EqualTo(FileError.Ok));

        _fileSystem.Verify(s => s.MakeDirRecursive("user://saves"), Times.Once);
    }

    [Test]
    public void Exists_AsksTheFileSystem()
    {
        _fileSystem.Setup(s => s.FileExists(Path)).Returns(true);

        Assert.That(_service.Exists(Path), Is.True);
        Assert.That(_service.Exists("user://saves/other.save"), Is.False);
    }

    private void SetUpRootFile()
    {
        _fileSystem.Setup(s => s.FileExists(RootTempPath)).Returns(true);
        _fileSystem.Setup(s => s.Open(RootTempPath, It.IsAny<FileAccess.ModeFlags>())).Returns(_file.Object);
        _fileSystem.Setup(s => s.Rename(RootTempPath, RootPath)).Returns(FileError.Ok);
    }
}
