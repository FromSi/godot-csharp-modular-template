using Game.Game.Common.Enum;
using System;
using System.IO;
using FileAccess = Godot.FileAccess;

namespace Game.Game.Common.Service.FileHandler;

/// <summary>
/// Reads and writes one text file, encrypted in production. A write never damages the old file:
/// it goes to <c>path.tmp</c>, is read back and compared, and only then replaces the file —
/// a full disk or a crash mid-write leaves the previous file as it was. The replacing itself is not one step
/// everywhere (on Windows the old file is deleted, then the new one is moved): cut between the two, the checked
/// <c>path.tmp</c> is all that is left — <see cref="LoadUnfinished"/> reads it and <see cref="FinishUnfinished"/>
/// moves it into place (the caller's, once it has checked what it read: the next write starts by writing over
/// <c>path.tmp</c>, the only copy).
/// </summary>
public abstract class FileHandlerService
{
    private const string TempSuffix = ".tmp";
    private const string SchemeMark = "://";
    private const string EncryptionKey = "2f207ce7395badbdde6d92386b1650a7d18a15d24dca9d2eb40f6c9a4f8e27b6";

    protected readonly IOsService OsService;
    protected readonly IFileSystemService FileSystemService;

    protected FileHandlerService(IOsService osService, IFileSystemService fileSystemService)
    {
        OsService = osService;
        FileSystemService = fileSystemService;
    }

    protected abstract void WriteContent(IFileAccess file, string content);
    protected abstract string? ReadContent(IFileAccess file);

    public FileError Store(string content, string path, bool createDir = true)
    {
        var tempPath = path + TempSuffix;
        var (error, file) = OpenFileForWrite(tempPath, createDir);

        if (error != FileError.Ok)
        {
            return error;
        }

        WriteContent(file!, content);
        file!.Close();
        file.Dispose();

        // An encrypted file is written out only on Close, so reading back is the one sure check.
        if (Load(tempPath) != content)
        {
            FileSystemService.Remove(tempPath);

            return FileError.Failed;
        }

        return FileSystemService.Rename(tempPath, path);
    }

    public string? Load(string path)
    {
        var (error, file) = OpenFileForRead(path);

        if (error != FileError.Ok)
        {
            return null;
        }

        var content = ReadContent(file!);
        file!.Close();
        file.Dispose();

        return content;
    }

    // What a save that was cut off before its last step left: the content written and checked, not yet moved over
    // the file. Null when there is none.
    public string? LoadUnfinished(string path)
    {
        return Load(path + TempSuffix);
    }

    // The last step of that cut-off save: its content moved over the file (replacing one that does not load).
    public FileError FinishUnfinished(string path)
    {
        return FileSystemService.Rename(path + TempSuffix, path);
    }

    private (FileError, IFileAccess?) OpenFileForWrite(string path, bool createDir)
    {
        var error = CheckAndCreateDir(path, createDir);

        if (error != FileError.Ok)
        {
            return (error, null);
        }

        var file = OsService.IsProduction()
            ? FileSystemService.OpenEncryptedWithPass(path, FileAccess.ModeFlags.Write, EncryptionKey)
            : FileSystemService.Open(path, FileAccess.ModeFlags.Write);

        return file == null ? (FileError.FileCantOpen, null) : (FileError.Ok, file);
    }

    private (FileError, IFileAccess?) OpenFileForRead(string path)
    {
        if (!FileSystemService.FileExists(path))
        {
            return (FileError.FileNotFound, null);
        }

        var file = OsService.IsProduction()
            ? FileSystemService.OpenEncryptedWithPass(path, FileAccess.ModeFlags.Read, EncryptionKey)
            : FileSystemService.Open(path, FileAccess.ModeFlags.Read);

        return file == null ? (FileError.FileCantOpen, null) : (FileError.Ok, file);
    }

    private FileError CheckAndCreateDir(string filePath, bool create)
    {
        var dirPath = DirectoryOf(filePath);

        if (dirPath == "" || FileSystemService.DirExists(dirPath))
        {
            return FileError.Ok;
        }

        return !create ? FileError.CantCreate : FileSystemService.MakeDirRecursive(dirPath);
    }

    // A file right in a root ("user://settings.json") is in the root itself, "user://". Cut at the last slash it
    // would be "user:/", a relative path to Godot: a folder "user:" made where the game was started.
    private static string DirectoryOf(string filePath)
    {
        var scheme = filePath.IndexOf(SchemeMark, StringComparison.Ordinal);

        if (scheme < 0)
        {
            return Path.GetDirectoryName(filePath) ?? "";
        }

        var rootLength = scheme + SchemeMark.Length;
        var lastSlash = filePath.LastIndexOf('/');

        return lastSlash < rootLength ? filePath[..rootLength] : filePath[..lastSlash];
    }
}
