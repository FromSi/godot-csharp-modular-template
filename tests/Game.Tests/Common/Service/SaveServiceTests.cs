using Game.Game.Common.Domain;
using Game.Game.Common.Enum;
using Game.Game.Common.Repository;
using Game.Game.Common.Service;
using Game.Game.Common.Service.FileHandler;
using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;

namespace Game.Tests.Common.Service;

[TestFixture]
public class SaveServiceTests
{
    private const string Path = "user://saves/game.save";

    private class Note
    {
        public string Text { get; set; } = "";
    }

    private ISingleRepository<IdState> _idRepository = null!;
    private ISingleRepository<Note> _noteRepository = null!;
    private Mock<IJsonStateFileHandlerService> _fileHandler = null!;
    private SaveService _service = null!;

    [SetUp]
    public void SetUp()
    {
        _idRepository = new SingleRepository<IdState>();
        _idRepository.Update(new IdState());
        _noteRepository = new SingleRepository<Note>();
        _noteRepository.Update(new Note());

        _fileHandler = new Mock<IJsonStateFileHandlerService>();
        _fileHandler.Setup(h => h.Load(Path)).Returns([]);
        _fileHandler.Setup(h => h.LoadUnfinished(Path)).Returns([]);
        _service = new SaveService(Path, _fileHandler.Object, new List<IStateSlot>
        {
            new StateSlot<IdState>(_idRepository, () => new IdState()),
            new StateSlot<Note>(_noteRepository, () => new Note()),
        });
    }

    [Test]
    public void Save_StoresEverySlotInOrder()
    {
        _idRepository.GetOne().Counter = 7;
        _noteRepository.GetOne().Text = "saved";

        List<object?>? stored = null;
        _fileHandler
            .Setup(h => h.Store(It.IsAny<List<object?>>(), Path, true))
            .Callback<List<object?>, string, bool>((data, _, _) => stored = data)
            .Returns(FileError.Ok);

        Assert.That(_service.Save(), Is.True);

        Assert.That(stored, Has.Count.EqualTo(2));
        Assert.That(((IdState)stored![0]!).Counter, Is.EqualTo(7));
        Assert.That(((Note)stored[1]!).Text, Is.EqualTo("saved"));
    }

    [Test]
    public void Save_IsFalseWhenTheFileIsNotWritten()
    {
        _fileHandler
            .Setup(h => h.Store(It.IsAny<List<object?>>(), Path, true))
            .Returns(FileError.AccessDenied);

        Assert.That(_service.Save(), Is.False);
        Assert.That(_service.LastFailure, Is.EqualTo("AccessDenied"));
    }

    // A save must never throw: the game would show no "couldn't save" and would not leave for the menu.
    [Test]
    public void Save_IsFalseWithTheReasonWhenTheStatesCannotBeWritten()
    {
        _fileHandler
            .Setup(h => h.Store(It.IsAny<List<object?>>(), Path, true))
            .Throws(new ArgumentException("NaN cannot be written as valid JSON"));

        Assert.That(_service.Save(), Is.False);
        Assert.That(_service.LastFailure, Is.EqualTo("ArgumentException: NaN cannot be written as valid JSON"));
    }

    [Test]
    public void Save_ForgetsTheReasonOfAnEarlierFailure()
    {
        _fileHandler
            .SetupSequence(h => h.Store(It.IsAny<List<object?>>(), Path, true))
            .Returns(FileError.AccessDenied)
            .Returns(FileError.Ok);

        Assert.That(_service.Save(), Is.False);
        Assert.That(_service.Save(), Is.True);
        Assert.That(_service.LastFailure, Is.Empty);
    }

    [Test]
    public void Load_RestoresEverySlot()
    {
        _fileHandler
            .Setup(h => h.Load(Path))
            .Returns([new IdState { Counter = 5 }, new Note { Text = "restored" }]);

        Assert.That(_service.Load(), Is.True);
        Assert.That(_idRepository.GetOne().Counter, Is.EqualTo(5));
        Assert.That(_noteRepository.GetOne().Text, Is.EqualTo("restored"));
    }

    [Test]
    public void Load_RejectsMissingIncompleteOrMismatchedFileWithoutTouchingState()
    {
        _idRepository.GetOne().Counter = 42;

        _fileHandler.Setup(h => h.Load(Path)).Returns([]);
        Assert.That(_service.Load(), Is.False);

        _fileHandler.Setup(h => h.Load(Path)).Returns([new IdState { Counter = 1 }]);
        Assert.That(_service.Load(), Is.False);

        _fileHandler.Setup(h => h.Load(Path)).Returns([new IdState { Counter = 1 }, new IdState()]);
        Assert.That(_service.Load(), Is.False);

        _fileHandler.Setup(h => h.Load(Path)).Returns([new IdState { Counter = 1 }, null]);
        Assert.That(_service.Load(), Is.False);

        Assert.That(_idRepository.GetOne().Counter, Is.EqualTo(42));
    }

    // A save cut off between "the old file deleted" and "the new one moved in" (Windows replaces a file in these
    // two steps): the written and checked file next to it is the save.
    [Test]
    public void Load_ReadsTheUnfinishedSaveWhenTheFileIsMissing()
    {
        _fileHandler
            .Setup(h => h.LoadUnfinished(Path))
            .Returns([new IdState { Counter = 5 }, new Note { Text = "unfinished" }]);

        Assert.That(_service.CanLoad(), Is.True);
        Assert.That(_service.Load(), Is.True);
        Assert.That(_idRepository.GetOne().Counter, Is.EqualTo(5));
        Assert.That(_noteRepository.GetOne().Text, Is.EqualTo("unfinished"));
    }

    [Test]
    public void Load_ReadsTheUnfinishedSaveWhenTheFileDoesNotMatch()
    {
        _fileHandler.Setup(h => h.Load(Path)).Returns([new IdState { Counter = 1 }]);
        _fileHandler
            .Setup(h => h.LoadUnfinished(Path))
            .Returns([new IdState { Counter = 5 }, new Note { Text = "unfinished" }]);

        Assert.That(_service.Load(), Is.True);
        Assert.That(_idRepository.GetOne().Counter, Is.EqualTo(5));
    }

    // The next write starts by writing over the cut-off save, the only copy there is: once it is checked and
    // loaded, it is moved into the file's place. Asking whether a save loads moves nothing.
    [Test]
    public void Load_MovesTheUnfinishedSaveItLoadedIntoPlace()
    {
        _fileHandler
            .Setup(h => h.LoadUnfinished(Path))
            .Returns([new IdState { Counter = 5 }, new Note { Text = "unfinished" }]);

        _service.CanLoad();
        _fileHandler.Verify(h => h.FinishUnfinished(Path), Times.Never);

        _service.Load();
        _fileHandler.Verify(h => h.FinishUnfinished(Path), Times.Once);

        Assert.That(_service.Save(), Is.True);
        _fileHandler.Verify(h => h.FinishUnfinished(Path), Times.Once, "moved once, not before every save");
    }

    [Test]
    public void Load_OfTheFileInPlace_MovesNothing()
    {
        _fileHandler
            .Setup(h => h.Load(Path))
            .Returns([new IdState { Counter = 5 }, new Note { Text = "in place" }]);

        _service.Load();
        _service.Save();

        _fileHandler.Verify(h => h.FinishUnfinished(Path), Times.Never);
    }

    // The move failed (the file is held by another program): a save writes nothing — it would write over the
    // only copy — and says so, until the move works.
    [Test]
    public void Save_WritesNothingUntilTheUnfinishedSaveIsInPlace()
    {
        _fileHandler
            .Setup(h => h.LoadUnfinished(Path))
            .Returns([new IdState { Counter = 5 }, new Note { Text = "unfinished" }]);
        _fileHandler
            .SetupSequence(h => h.FinishUnfinished(Path))
            .Returns(FileError.AccessDenied)
            .Returns(FileError.AccessDenied)
            .Returns(FileError.Ok);
        _service.Load();

        Assert.That(_service.Save(), Is.False);
        Assert.That(_service.LastFailure, Is.EqualTo("AccessDenied"));
        _fileHandler.Verify(h => h.Store(It.IsAny<List<object?>>(), Path, true), Times.Never);

        Assert.That(_service.Save(), Is.True);
        _fileHandler.Verify(h => h.Store(It.IsAny<List<object?>>(), Path, true), Times.Once);
    }

    // A file left by a save whose last step failed is newer than the save, but the player was told that save
    // failed: the file that is in place wins.
    [Test]
    public void Load_PrefersTheFileToTheUnfinishedSave()
    {
        _fileHandler
            .Setup(h => h.Load(Path))
            .Returns([new IdState { Counter = 5 }, new Note { Text = "in place" }]);
        _fileHandler
            .Setup(h => h.LoadUnfinished(Path))
            .Returns([new IdState { Counter = 6 }, new Note { Text = "unfinished" }]);

        Assert.That(_service.Load(), Is.True);
        Assert.That(_noteRepository.GetOne().Text, Is.EqualTo("in place"));
    }

    [Test]
    public void Load_RejectsAnUnfinishedSaveThatDoesNotMatch()
    {
        _idRepository.GetOne().Counter = 42;
        _fileHandler.Setup(h => h.LoadUnfinished(Path)).Returns([new IdState { Counter = 1 }]);

        Assert.That(_service.CanLoad(), Is.False);
        Assert.That(_service.Load(), Is.False);
        Assert.That(_idRepository.GetOne().Counter, Is.EqualTo(42));
    }

    [Test]
    public void CanLoad_OnlyForAFileThatMatchesTheSlots()
    {
        _idRepository.GetOne().Counter = 42;

        _fileHandler.Setup(h => h.Load(Path)).Returns([]);
        Assert.That(_service.CanLoad(), Is.False);

        _fileHandler.Setup(h => h.Load(Path)).Returns([new IdState { Counter = 1 }, new IdState()]);
        Assert.That(_service.CanLoad(), Is.False);

        _fileHandler.Setup(h => h.Load(Path)).Returns([new IdState { Counter = 1 }, new Note()]);
        Assert.That(_service.CanLoad(), Is.True);

        Assert.That(_idRepository.GetOne().Counter, Is.EqualTo(42));
    }
}
