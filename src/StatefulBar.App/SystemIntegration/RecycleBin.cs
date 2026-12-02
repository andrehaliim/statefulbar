using System.IO;
using System.Runtime.InteropServices;

namespace StatefulBar.App.SystemIntegration;

/// <summary>
/// Moves a file to the Recycle Bin (Undo of an untracked file in the branch flyout), so it can still be restored from there.
/// Uses the shell's <c>SHFileOperation</c> with <c>FOF_ALLOWUNDO</c>. On a drive without a Recycle Bin (network share) the
/// shell asks before deleting for good (<c>FOF_WANTNUKEWARNING</c>) instead of doing it silently.
/// </summary>
internal static class RecycleBin
{
    private const uint FO_DELETE = 3;
    private const ushort FOF_SILENT = 0x0004;
    private const ushort FOF_NOCONFIRMATION = 0x0010;
    private const ushort FOF_ALLOWUNDO = 0x0040;
    private const ushort FOF_NOERRORUI = 0x0400;
    private const ushort FOF_WANTNUKEWARNING = 0x4000;

    /// <summary>Null when the file is in the Recycle Bin, else why not (failed, or the user said no to deleting for good).</summary>
    public static string? MoveFile(string path)
    {
        if (!File.Exists(path))
        {
            return $"{Path.GetFileName(path)} no longer exists.";
        }
        var op = new SHFILEOPSTRUCT
        {
            wFunc = FO_DELETE,
            pFrom = Path.GetFullPath(path) + "\0", // the list ends with two NULs; marshalling adds the second
            fFlags = (ushort)(FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI | FOF_WANTNUKEWARNING),
        };
        var code = SHFileOperation(ref op);
        if (op.fAnyOperationsAborted)
        {
            return "Cancelled.";
        }
        if (code != 0)
        {
            return $"Couldn't move {Path.GetFileName(path)} to the Recycle Bin (error 0x{code:X}).";
        }
        return File.Exists(path) ? $"Couldn't move {Path.GetFileName(path)} to the Recycle Bin." : null;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string? pTo;
        public ushort fFlags;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);
}
