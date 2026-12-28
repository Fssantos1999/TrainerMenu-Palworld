using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TrainerMenuExternal;

internal sealed class MemoryReader : IDisposable
{
    private const uint ProcessVmOperation = 0x0008;
    private const uint ProcessCreateThread = 0x0002;
    private const uint ProcessVmRead = 0x0010;
    private const uint ProcessVmWrite = 0x0020;
    private const uint ProcessQueryInformation = 0x0400;
    private const uint ProcessSynchronize = 0x00100000;
    private const uint WaitObject0 = 0x00000000;

    private const uint WaitTimeout = 0x102;
    private readonly SafeProcessHandle _handle;
    private int _closed;

    private MemoryReader(SafeProcessHandle handle, int processId, string executablePath, ulong moduleBase, int moduleSize)
    {
        _handle = handle;
        ProcessId = processId;
        ExecutablePath = executablePath;
        ModuleBase = moduleBase;
        ModuleSize = moduleSize;
    }

    public int ProcessId { get; }
    public string ExecutablePath { get; }
    public ulong ModuleBase { get; }
    public int ModuleSize { get; }
    public bool IsOpen => Volatile.Read(ref _closed) == 0 && !_handle.IsClosed && !_handle.IsInvalid;
    public string LastProcessEventStatus { get; private set; } = "Nenhuma chamada ProcessEvent realizada.";

    public static bool TryOpenPalworld(out MemoryReader? reader, out string status, bool readOnly = false)
    {
        reader = null;
        Process[] processes = [];
        SafeProcessHandle? handle = null;
        try
        {
            processes = Process.GetProcessesByName("Palworld-Win64-Shipping");
            var process = processes.FirstOrDefault();
            if (process is null)
            {
                status = "Palworld-Win64-Shipping.exe nao encontrado.";
                return false;
            }

            using var module = process.MainModule;
            if (module is null || module.BaseAddress == IntPtr.Zero || module.ModuleMemorySize <= 0)
            {
                status = "Nao foi possivel ler o modulo principal do jogo.";
                return false;
            }

            handle = NativeMethods.OpenProcess(
                ProcessVmRead | ProcessQueryInformation | ProcessSynchronize |
                (readOnly ? 0u : ProcessCreateThread | ProcessVmOperation | ProcessVmWrite),
                false,
                (uint)process.Id);

            var error = Marshal.GetLastPInvokeError();
            if (handle.IsInvalid)
            {
                status = $"Sem acesso ao processo (Win32 {error}). Confira as permissões do jogo e do trainer.";
                return false;
            }

            reader = new MemoryReader(handle, process.Id, module.FileName,
                unchecked((ulong)module.BaseAddress.ToInt64()), module.ModuleMemorySize);
            handle = null;
            status = "Processo aberto; procurando o mundo do jogo...";
            return true;
        }
        catch (Exception ex)
        {
            status = $"Falha ao abrir o processo: {ex.Message}";
            return false;
        }
        finally
        {
            handle?.Dispose();
            foreach (var process in processes) process.Dispose();
        }
    }

    public bool HasExited => !IsRunning(out _);

    internal bool IsRunning(out int error)
    {
        error = 0;
        if (!IsOpen) return false;
        try
        {
            var result = NativeMethods.WaitForSingleObject(_handle, 0);
            if (result == uint.MaxValue) error = Marshal.GetLastPInvokeError();
            return result == WaitTimeout;
        }
        catch (ObjectDisposedException) { return false; }
    }

    public bool TryRead<T>(ulong address, out T value) where T : unmanaged
    {
        value = default;
        T temporary = default;
        if (!ReadExact(address, MemoryMarshal.AsBytes(new Span<T>(ref temporary)))) return false;
        value = temporary;
        return true;
    }

    public bool TryReadBlock(ulong address, byte[] buffer) => ReadExact(address, buffer);

    private bool ReadExact(ulong address, Span<byte> buffer)
    {
        if (!IsOpen || !Addressing.ContainsRange(address, buffer.Length)) return false;
        try
        {
            // A leitura em segundo plano pode coincidir com o descarte da sessão.
            var size = (nuint)buffer.Length;
            return NativeMethods.ReadProcessMemory(_handle, Addressing.ToIntPtr(address),
                ref MemoryMarshal.GetReference(buffer), size, out var read) && read == size;
        }
        catch (ObjectDisposedException) { return false; }
    }

    public bool TryInjectDll(string path, out string status) => TryInjectDll(path, "TrainerExpStart", out status);

    public bool TryInjectDll(string path, string entryPoint, out string status)
    {
        status = string.Empty;
        if (!IsOpen || HasExited || !File.Exists(path))
        {
            status = "Módulo nativo não encontrado ao lado do trainer.";
            return false;
        }

        try
        {
            var moduleName = Path.GetFileName(path);
            if (!IsRemoteModuleLoaded(moduleName) && !TryLoadRemoteModule(path, out status))
                return false;

            var localBridge = NativeLibrary.Load(Path.GetFullPath(path));
            try
            {
                var localStart = NativeLibrary.GetExport(localBridge, entryPoint);
                if (!TryResolveRemoteAddress(localStart, moduleName, out var remoteStart))
                {
                    status = "Não foi possível localizar a entrada C# NativeAOT no processo do jogo.";
                    return false;
                }

                var thread = NativeMethods.CreateRemoteThread(_handle, IntPtr.Zero, 0, remoteStart, new IntPtr(Environment.ProcessId), 0, out _);
                if (thread == IntPtr.Zero)
                {
                    status = "O Palworld recusou a inicialização do bridge C# NativeAOT.";
                    return false;
                }

                try
                {
                    if (NativeMethods.WaitForSingleObject(thread, 15000) != WaitObject0 ||
                        !NativeMethods.GetExitCodeThread(thread, out var result) || result == 0)
                    {
                        status = $"O bridge nativo {entryPoint} não confirmou a inicialização.";
                        return false;
                    }
                    status = $"Bridge nativo {entryPoint} inicializado.";
                    return true;
                }
                finally
                {
                    NativeMethods.CloseHandle(thread);
                }
            }
            finally
            {
                NativeLibrary.Free(localBridge);
            }
        }
        catch (Exception ex)
        {
            status = $"Falha ao iniciar o bridge C# NativeAOT: {ex.Message}";
            return false;
        }
    }

    private bool TryLoadRemoteModule(string path, out string status)
    {
        status = string.Empty;
        var kernel32 = NativeMethods.GetModuleHandleW("kernel32.dll");
        var localLoadLibrary = NativeMethods.GetProcAddress(kernel32, "LoadLibraryW");
        if (kernel32 == IntPtr.Zero || localLoadLibrary == IntPtr.Zero ||
            !TryResolveRemoteAddress(localLoadLibrary, null, out var remoteLoadLibrary))
        {
            status = "Não foi possível localizar LoadLibraryW no processo do jogo.";
            return false;
        }

        var pathBytes = System.Text.Encoding.Unicode.GetBytes(Path.GetFullPath(path) + "\0");
        var remotePath = NativeMethods.VirtualAllocEx(_handle, IntPtr.Zero, (nuint)pathBytes.Length, 0x3000, 0x04);
        if (remotePath == IntPtr.Zero)
        {
            status = "Não foi possível reservar memória para carregar o bridge.";
            return false;
        }

        if (!TryWriteBlock((ulong)remotePath, pathBytes))
        {
            NativeMethods.VirtualFreeEx(_handle, remotePath, 0, 0x8000);
            status = "Não foi possível preparar o caminho do bridge.";
            return false;
        }

        var thread = NativeMethods.CreateRemoteThread(_handle, IntPtr.Zero, 0, remoteLoadLibrary, remotePath, 0, out _);
        if (thread == IntPtr.Zero)
        {
            NativeMethods.VirtualFreeEx(_handle, remotePath, 0, 0x8000);
            status = "O Palworld recusou o carregamento do bridge C# NativeAOT.";
            return false;
        }

        var completed = false;
        try
        {
            completed = NativeMethods.WaitForSingleObject(thread, 15000) == WaitObject0;
            if (!completed || !NativeMethods.GetExitCodeThread(thread, out var moduleHandle) || moduleHandle == 0)
            {
                status = "O carregamento do bridge C# NativeAOT não foi confirmado.";
                return false;
            }
            return true;
        }
        finally
        {
            NativeMethods.CloseHandle(thread);
            if (completed && !HasExited)
                NativeMethods.VirtualFreeEx(_handle, remotePath, 0, 0x8000);
        }
    }

    private bool IsRemoteModuleLoaded(string moduleName)
    {
        try
        {
            using var process = Process.GetProcessById(ProcessId);
            foreach (ProcessModule module in process.Modules)
                if (string.Equals(module.ModuleName, moduleName, StringComparison.OrdinalIgnoreCase))
                    return true;
        }
        catch
        {
        }
        return false;
    }

    private bool TryResolveRemoteAddress(IntPtr localAddress, string? expectedModuleName, out IntPtr remoteAddress)
    {
        remoteAddress = IntPtr.Zero;
        try
        {
            using var localProcess = Process.GetCurrentProcess();
            using var remoteProcess = Process.GetProcessById(ProcessId);
            ProcessModule? localOwner = null;
            ProcessModule? remoteOwner = null;
            var address = unchecked((ulong)localAddress.ToInt64());
            foreach (ProcessModule module in localProcess.Modules)
            {
                var start = unchecked((ulong)module.BaseAddress.ToInt64());
                if (address >= start && address < start + (ulong)module.ModuleMemorySize)
                {
                    localOwner = module;
                    break;
                }
            }
            if (localOwner is null || expectedModuleName is not null &&
                !string.Equals(localOwner.ModuleName, expectedModuleName, StringComparison.OrdinalIgnoreCase))
                return false;
            foreach (ProcessModule module in remoteProcess.Modules)
            {
                if (string.Equals(module.ModuleName, localOwner.ModuleName, StringComparison.OrdinalIgnoreCase))
                {
                    remoteOwner = module;
                    break;
                }
            }
            if (localOwner is null || remoteOwner is null)
                return false;
            var localBase = unchecked((ulong)localOwner.BaseAddress.ToInt64());
            var remoteBase = unchecked((ulong)remoteOwner.BaseAddress.ToInt64());
            var offset = address - localBase;
            if (offset >= (ulong)localOwner.ModuleMemorySize)
                return false;
            remoteAddress = Addressing.ToIntPtr(remoteBase + offset);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool TryWriteBlock(ulong address, byte[] buffer) => WriteExact(address, buffer, out _);

    private bool WriteExact(ulong address, Span<byte> buffer, out int error)
    {
        error = 0;
        if (!IsOpen || !Addressing.ContainsRange(address, buffer.Length)) return false;
        try
        {
            var size = (nuint)buffer.Length;
            if (NativeMethods.WriteProcessMemory(_handle, Addressing.ToIntPtr(address),
                ref MemoryMarshal.GetReference(buffer), size, out var written)) return written == size;
            error = Marshal.GetLastPInvokeError();
            return false;
        }
        catch (ObjectDisposedException) { return false; }
    }

    public bool TryWriteGameInstructionByte(ulong address, byte expected, byte value)
    {
        if (address < ModuleBase || address - ModuleBase >= (ulong)ModuleSize ||
            !TryRead(address, out byte current) || current != expected)
            return false;

        var wrote = TryWrite(address, value);
        var flushed = NativeMethods.FlushInstructionCache(_handle, Addressing.ToIntPtr(address), 1);
        return wrote && flushed && TryRead(address, out byte actual) && actual == value;
    }

    public bool TryWrite<T>(ulong address, T value) where T : unmanaged =>
        WriteExact(address, MemoryMarshal.AsBytes(new Span<T>(ref value)), out _);

    public bool TryCallProcessEvent(ulong objectAddress, ulong functionAddress, ulong processEventAddress,
        byte[] parameters, out byte[] result)
    {
        result = [];
        if (!IsOpen || !Addressing.IsPlausible(objectAddress) || !Addressing.IsPlausible(functionAddress) ||
            !Addressing.IsPlausible(processEventAddress) || parameters.Length is < 1 or > 0x1000)
        {
            LastProcessEventStatus = "Alvo, função ou parâmetros fora do intervalo esperado.";
            return false;
        }

        const uint memCommitReserve = 0x3000;
        const uint pageExecuteReadWrite = 0x40;
        const uint memRelease = 0x8000;
        var code = new List<byte>(96) { 0x48, 0x83, 0xEC, 0x28 };
        AppendImmediate(code, [0x48, 0xB9], objectAddress);    // RCX = UObject
        AppendImmediate(code, [0x48, 0xBA], functionAddress);  // RDX = UFunction
        AppendImmediate(code, [0x49, 0xB8], 0);               // R8 = parameter buffer (patched below)
        AppendImmediate(code, [0x48, 0xB8], processEventAddress);
        code.AddRange([0xFF, 0xD0, 0x48, 0x83, 0xC4, 0x28]);
        var completionImmediateOffset = code.Count + 2;
        AppendImmediate(code, [0x48, 0xB8], 0);               // RAX = completion marker address (patched below)
        code.AddRange([0xC7, 0x00]);                          // [RAX] = completion marker
        code.AddRange(BitConverter.GetBytes(0xC10C0A1Fu));
        code.AddRange([0x31, 0xC0, 0xC3]);                   // return a deterministic exit code

        const int parameterOffset = 0x100;
        var completionOffset = (parameterOffset + parameters.Length + 0xF) & ~0xF;
        var allocationSize = (completionOffset + sizeof(uint) + 0xFFF) & ~0xFFF;
        var remote = NativeMethods.VirtualAllocEx(_handle, IntPtr.Zero, (nuint)allocationSize, memCommitReserve, pageExecuteReadWrite);
        if (remote == IntPtr.Zero)
        {
            var nativeError = Marshal.GetLastPInvokeError();
            LastProcessEventStatus = $"VirtualAllocEx falhou (Win32 {nativeError}).";
            return false;
        }

        var remoteAddress = unchecked((ulong)remote.ToInt64());
        var parameterAddress = remoteAddress + (ulong)parameterOffset;
        var completionAddress = remoteAddress + (ulong)completionOffset;
        BitConverter.GetBytes(parameterAddress).CopyTo(CollectionsMarshal.AsSpan(code).Slice(26, 8));
        BitConverter.GetBytes(completionAddress).CopyTo(CollectionsMarshal.AsSpan(code).Slice(completionImmediateOffset, 8));
        if (!WriteExact(remoteAddress, code.ToArray(), out var error) || !WriteExact(parameterAddress, parameters, out error))
        {
            LastProcessEventStatus = error == 0 ? "Escrita recusada ou incompleta." :
                $"Não foi possível escrever o stub ou os parâmetros (Win32 {error}).";
            NativeMethods.VirtualFreeEx(_handle, remote, 0, memRelease);
            return false;
        }
        if (!NativeMethods.FlushInstructionCache(_handle, remote, (nuint)code.Count))
        {
            var nativeError = Marshal.GetLastPInvokeError();
            LastProcessEventStatus = $"FlushInstructionCache falhou (Win32 {nativeError}).";
            NativeMethods.VirtualFreeEx(_handle, remote, 0, memRelease);
            return false;
        }

        var thread = NativeMethods.CreateRemoteThread(_handle, IntPtr.Zero, 0, remote, IntPtr.Zero, 0, out _);
        if (thread == IntPtr.Zero)
        {
            var nativeError = Marshal.GetLastPInvokeError();
            LastProcessEventStatus = $"CreateRemoteThread falhou (Win32 {nativeError}).";
            NativeMethods.VirtualFreeEx(_handle, remote, 0, memRelease);
            return false;
        }

        var completed = false;
        try
        {
            var waitResult = NativeMethods.WaitForSingleObject(thread, 5000);
            var waitError = Marshal.GetLastPInvokeError();
            if (waitResult != WaitObject0)
            {
                LastProcessEventStatus = waitResult switch
                {
                    WaitTimeout => "A chamada ProcessEvent excedeu cinco segundos.",
                    uint.MaxValue => $"A espera pela thread remota falhou (Win32 {waitError}).",
                    _ => $"Resultado de espera inesperado (0x{waitResult:X8})."
                };
                return false;
            }
            completed = true;

            if (!NativeMethods.GetExitCodeThread(thread, out var exitCode))
            {
                var exitError = Marshal.GetLastPInvokeError();
                LastProcessEventStatus = $"Falha ao consultar o resultado da thread (Win32 {exitError}).";
                return false;
            }
            if (exitCode != 0)
            {
                LastProcessEventStatus = $"A thread remota terminou com código 0x{exitCode:X8}.";
                return false;
            }

            var marker = new byte[sizeof(uint)];
            if (!TryReadBlock(completionAddress, marker) || BitConverter.ToUInt32(marker) != 0xC10C0A1Fu)
            {
                LastProcessEventStatus = "A thread terminou sem confirmar a execução de ProcessEvent.";
                return false;
            }

            result = new byte[parameters.Length];
            if (!TryReadBlock(parameterAddress, result))
            {
                LastProcessEventStatus = "ProcessEvent terminou, mas os parâmetros de retorno não puderam ser lidos.";
                return false;
            }
            LastProcessEventStatus = "ProcessEvent executado; efeito no jogo ainda precisa ser observado.";
            return true;
        }
        finally
        {
            NativeMethods.CloseHandle(thread);
            if (completed)
                NativeMethods.VirtualFreeEx(_handle, remote, 0, memRelease);
        }
    }

    private static void AppendImmediate(List<byte> code, byte[] opcode, ulong value)
    {
        code.AddRange(opcode);
        code.AddRange(BitConverter.GetBytes(value));
    }

    public bool TryReadModule(out byte[]? bytes)
    {
        bytes = null;
        if (!IsOpen || !Addressing.ContainsRange(ModuleBase, ModuleSize))
        {
            return false;
        }

        var image = new byte[ModuleSize];
        if (!TryReadBlock(ModuleBase, image))
        {
            return false;
        }

        bytes = image;
        return true;
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 0) _handle.Dispose();
    }
}

internal static class NativeMethods
{
    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern SafeProcessHandle OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool ReadProcessMemory(SafeProcessHandle process, IntPtr address, ref byte buffer, nuint size, out nuint bytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool WriteProcessMemory(SafeProcessHandle process, IntPtr address, ref byte buffer, nuint size, out nuint bytesWritten);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool FlushInstructionCache(SafeProcessHandle process, IntPtr address, nuint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr VirtualAllocEx(SafeProcessHandle process, IntPtr address, nuint size, uint allocationType, uint protect);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool VirtualFreeEx(SafeProcessHandle process, IntPtr address, nuint size, uint freeType);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr CreateRemoteThread(SafeProcessHandle process, IntPtr threadAttributes, nuint stackSize,
        IntPtr startAddress, IntPtr parameter, uint creationFlags, out uint threadId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    internal static extern IntPtr GetModuleHandleW(string moduleName);

    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    internal static extern IntPtr GetProcAddress(IntPtr module, string procedureName);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GetExitCodeThread(IntPtr thread, out uint exitCode);
}

internal static class Addressing
{
    private const ulong MaxAddress = 0x00007FFFFFFFFFFF;
    public static bool IsPlausible(ulong value) => value >= 0x10000 && value <= MaxAddress;
    internal static bool ContainsRange(ulong start, int length) =>
        length > 0 && IsPlausible(start) && (ulong)(length - 1) <= MaxAddress - start;
    public static IntPtr ToIntPtr(ulong value) => new(unchecked((long)value));
}
