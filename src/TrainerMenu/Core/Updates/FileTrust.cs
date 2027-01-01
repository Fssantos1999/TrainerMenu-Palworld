using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace TrainerMenuExternal;

internal sealed record FileTrust(string Name, string Hash, string Signature)
{
    [StructLayout(LayoutKind.Sequential)]
    private struct FileInfoNative
    {
        public uint Size;
        public nint Path, Handle, Subject;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrustData
    {
        public uint Size;
        public nint Policy, Client;
        public uint Ui, Revocation, Choice;
        public nint File;
        public uint Action;
        public nint State, Url;
        public uint Flags, Context;
        public nint SignatureSettings;
    }

    [DllImport("wintrust.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern uint WinVerifyTrust(nint hwnd, ref Guid action, ref TrustData data);

    internal static FileTrust Inspect(string path)
    {
        using var stream = File.OpenRead(path);
        string hash = Convert.ToHexStringLower(SHA256.HashData(stream));
        var action = new Guid("00AAC56B-CD44-11D0-8CC2-00C04FC295EE");
        var info = new FileInfoNative { Size = (uint)Marshal.SizeOf<FileInfoNative>(), Path = Marshal.StringToCoTaskMemUni(path) };
        nint pointer = 0;
        try
        {
            pointer = Marshal.AllocHGlobal((int)info.Size);
            Marshal.StructureToPtr(info, pointer, false);
            var data = new TrustData
            {
                Size = (uint)Marshal.SizeOf<TrustData>(), Ui = 2, Choice = 1, File = pointer,
                Flags = 0x1000 // WTD_CACHE_ONLY_URL_RETRIEVAL
            };
            var status = WinVerifyTrust(-1, ref action, ref data) switch
            {
                0 => "Válida segundo o Windows (consulta local)",
                0x800B0100 => "Sem assinatura Authenticode",
                var code => $"Não confirmada pelo Windows (0x{code:X8})"
            };
            return new(Path.GetFileName(path), hash, status);
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
            Marshal.FreeCoTaskMem(info.Path);
        }
    }
}
