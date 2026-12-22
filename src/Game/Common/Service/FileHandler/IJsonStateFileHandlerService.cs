using Game.Game.Common.Enum;
using System.Collections.Generic;

namespace Game.Game.Common.Service.FileHandler;

public interface IJsonStateFileHandlerService
{
    FileError Store(List<object?> data, string path, bool createDir = true);
    List<object?> Load(string path);
    // The states of a save that was cut off before it replaced the file (see FileHandlerService); empty when none.
    List<object?> LoadUnfinished(string path);
    // Moves that cut-off save into the file's place.
    FileError FinishUnfinished(string path);
    bool Exists(string path);
}
