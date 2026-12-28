using System.IO.MemoryMappedFiles;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace TrainerExpBridge;

internal static unsafe class NativeEntry
{
    private const uint Magic = 0x54504558;
    private const uint ProtocolVersion = 6;
    private const int SharedSize = 48;
    private const uint ImageTimestamp = 0x6B20E3DB;
    private const uint ImageSize = 0x09C95000;
    private const int StatusWaiting = 1;
    private const int StatusReady = 2;
    private const int StatusUnsupported = 3;
    private const int StatusHookFailed = 5;
    private const int StatusMultiplierApplied = 6;
    private const int StatusWorkerFailed = 8;
    private const int StatusProtectionFailed = 9;

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct SharedControl
    {
        public uint Magic;
        public uint Version;
        public long RecipientRates;
        public int Status;
        public int ProcessId;
        public int TrainerProcessId;
        public int Reserved;
        public long LastPlayerExp;
        public long LastPartyExp;
    }

    private static int _started;
    private static int _trainerProcessId;
    private static nint _controlPointer;
    private static MemoryMappedFile? _mapping;
    private static MemoryMappedViewAccessor? _view;

    [UnmanagedCallersOnly(EntryPoint = "TrainerExpStart")]
    public static int Start(nint trainerProcessIdValue)
    {
        var trainerProcessId = (int)trainerProcessIdValue;
        if (trainerProcessId <= 0)
            return 0;

        if (Interlocked.CompareExchange(ref _started, 1, 0) != 0)
            return Volatile.Read(ref _trainerProcessId) == trainerProcessId ? 1 : 0;

        Volatile.Write(ref _trainerProcessId, trainerProcessId);
        if (!ConnectControl(trainerProcessId))
        {
            Volatile.Write(ref _trainerProcessId, 0);
            Volatile.Write(ref _started, 0);
            return 0;
        }

        SetStatus(StatusWaiting);
        try
        {
            var worker = new Thread(() =>
            {
                try { Worker(); }
                catch { SetStatus(StatusWorkerFailed); }
            }) { IsBackground = true, Name = "Trainer EXP bridge" };
            worker.Start();
        }
        catch
        {
            SetStatus(StatusWorkerFailed);
            ReleaseUnusedControl();
            Volatile.Write(ref _trainerProcessId, 0);
            Volatile.Write(ref _started, 0);
            return 0;
        }
        return 1;
    }

    private static bool ConnectControl(int trainerProcessId)
    {
        try
        {
            var mapName = $"Local\\TrainerMenuPrivateExp6_{Environment.ProcessId}_{trainerProcessId}";
            _mapping = MemoryMappedFile.OpenExisting(mapName, MemoryMappedFileRights.ReadWrite);
            _view = _mapping.CreateViewAccessor(0, SharedSize, MemoryMappedFileAccess.ReadWrite);
            byte* pointer = null;
            _view.SafeMemoryMappedViewHandle.AcquirePointer(ref pointer);
            _controlPointer = (nint)(pointer + _view.PointerOffset);
            var control = (SharedControl*)_controlPointer;
            if (control->Magic == Magic && control->Version == ProtocolVersion &&
                control->ProcessId == Environment.ProcessId && control->TrainerProcessId == trainerProcessId)
                return true;

            ReleaseUnusedControl();
            return false;
        }
        catch
        {
            ReleaseUnusedControl();
            return false;
        }
    }

    private static void ReleaseUnusedControl()
    {
        if (Interlocked.Exchange(ref _controlPointer, 0) != 0)
            _view!.SafeMemoryMappedViewHandle.ReleasePointer();
        _view?.Dispose();
        _mapping?.Dispose();
        _view = null;
        _mapping = null;
    }

    // Steam build 27405241. The award routine multiplies RDX (EXP) by XMM3 (rate).
    private const int AwardRva = 0x2F49600;
    private const int WorldStorageRva = 0x9302B10;
    private const int GameInstanceExpDatabase = 0x590;
    private const int SaveParameter = 0x3E0;
    private const int IndividualExp = SaveParameter + 0x28;
    private const int IndividualIsPlayer = SaveParameter + 0xB0;
    private const int IndividualSlotContainer = SaveParameter + 0x158;
    private const int HandleGetParameterSlot = 0x2B0;
    private const int AwardPrefixLength = 9;
    private const long ExpectedEntry = 0x0002AE840FC0854D;
    private static nint _gameModule;
    private static nint _originalAward;
    private static nint _trainerHandle;

    private static void Worker()
    {
        var module = GetModuleHandleW(null);
        if (module == 0 || !IsSupportedImage(module, out _))
        {
            SetStatus(StatusUnsupported);
            return;
        }

        _trainerHandle = OpenProcess(0x00100000, false, (uint)_trainerProcessId);
        if (_trainerHandle == 0)
        {
            SetStatus(StatusWorkerFailed);
            return;
        }

        _gameModule = module;
        try
        {
            SetStatus(InstallAwardHook(module + AwardRva));
        }
        finally
        {
            if (Volatile.Read(ref _originalAward) == 0)
                CloseHandle(Interlocked.Exchange(ref _trainerHandle, 0));
        }
    }

    private static int InstallAwardHook(nint entry)
    {
        // Replace the aligned entry in one operation. The adjacent function has
        // only one padding byte, so its tail must not be used for the jump.
        if (((nuint)entry & 7) != 0 || !TryRead(entry, out long signature) ||
            signature != ExpectedEntry || !TryRead(entry + 8, out byte lastByte) || lastByte != 0 ||
            !TryRead(entry + 9, out uint bodyStart) || bodyStart != 0x48C48B48 ||
            !TryRead(entry + 9 + 0x2AE, out byte earlyReturn) || earlyReturn != 0xC3)
            return StatusHookFailed;

        var relay = AllocateRelay(entry);
        if (relay == 0)
            return StatusHookFailed;

        var trampoline = relay + 16;
        var callback = (nint)(delegate* unmanaged<nint, long, nint, float, byte, byte, byte, byte, void>)&AwardHook;
        WriteAbsoluteJump((byte*)relay, callback);

        // Reproduce TEST R8,R8 / JZ original_ret before continuing into the game.
        var code = (byte*)trampoline;
        code[0] = 0x4D;
        code[1] = 0x85;
        code[2] = 0xC0;
        code[3] = 0x75;
        code[4] = 0x01;
        code[5] = 0xC3;
        WriteAbsoluteJump(code + 6, entry + AwardPrefixLength);

        var displacement = (long)relay - ((long)entry + 5);
        if (displacement is < int.MinValue or > int.MaxValue ||
            !VirtualProtect(relay, 4096, 0x20, out _) ||
            !FlushInstructionCache(GetCurrentProcess(), relay, 4096) ||
            !VirtualProtect(entry, 8, 0x40, out var protection))
        {
            VirtualFree(relay, 0, 0x8000);
            return StatusHookFailed;
        }

        const long upperBytes = unchecked((long)0xFFFFFF0000000000UL);
        var patchedEntry = (signature & upperBytes) | ((long)(uint)displacement << 8) | 0xE9;
        var installed = false;
        var flushed = false;
        bool restored;
        try
        {
            Volatile.Write(ref _originalAward, trampoline);
            installed = Interlocked.CompareExchange(ref *(long*)entry, patchedEntry, signature) == signature;
            if (installed)
                flushed = FlushInstructionCache(GetCurrentProcess(), entry, 8);
        }
        finally
        {
            restored = VirtualProtect(entry, 8, protection, out _);
            if (!installed)
            {
                Volatile.Write(ref _originalAward, 0);
                VirtualFree(relay, 0, 0x8000);
            }
        }
        if (!restored || (installed && !flushed))
            return StatusProtectionFailed;
        return installed ? StatusReady : StatusHookFailed;
    }

    private static nint AllocateRelay(nint entry)
    {
        const long granularity = 0x10000;
        var aligned = (long)entry & -granularity;
        for (long distance = granularity; distance < 0x7FFF0000; distance += granularity)
        {
            var relay = VirtualAlloc((nint)(aligned - distance), 4096, 0x3000, 0x04);
            if (relay != 0)
                return relay;
            relay = VirtualAlloc((nint)(aligned + distance), 4096, 0x3000, 0x04);
            if (relay != 0)
                return relay;
        }
        return 0;
    }

    private static void WriteAbsoluteJump(byte* code, nint destination)
    {
        // JMP QWORD PTR [RIP+0], followed by the address.
        code[0] = 0xFF;
        code[1] = 0x25;
        Unsafe.WriteUnaligned(code + 2, 0);
        Unsafe.WriteUnaligned(code + 6, destination);
    }

    [UnmanagedCallersOnly]
    private static void AwardHook(nint database, long exp, nint handle, float rate,
        byte arg5, byte arg6, byte notify, byte expType)
    {
        var original = (delegate* unmanaged<nint, long, nint, float, byte, byte, byte, byte, void>)Volatile.Read(ref _originalAward);
        var adjustedRate = rate;
        nint individual = 0;
        bool isLocalPlayer = false;
        long before = 0;
        try
        {
            var control = (SharedControl*)Volatile.Read(ref _controlPointer);
            var rates = control == null ? 0L : Volatile.Read(ref control->RecipientRates);
            if (rates != 0 && exp > 0 && Volatile.Read(ref control->Status) is StatusReady or StatusMultiplierApplied &&
                WaitForSingleObject(_trainerHandle, 0) == 0x102 &&
                TryGetEligibleIndividual(database, handle, out individual, out isLocalPlayer))
            {
                var multiplier = BitConverter.Int32BitsToSingle(
                    unchecked((int)(isLocalPlayer ? rates : rates >> 32)));
                var scaledRate = GetAdjustedRate(exp, rate, multiplier);
                if (scaledRate > rate &&
                    TryRead(individual + IndividualExp, out before) && before >= 0)
                    adjustedRate = scaledRate;
            }
        }
        catch
        {
            adjustedRate = rate;
        }

        original(database, exp, handle, adjustedRate, arg5, arg6, notify, expType);

        if (adjustedRate != rate && individual != 0 &&
            TryRead(individual + IndividualExp, out long after) && after > before)
        {
            var control = (SharedControl*)Volatile.Read(ref _controlPointer);
            if (isLocalPlayer)
                Volatile.Write(ref control->LastPlayerExp, after - before);
            else
                Volatile.Write(ref control->LastPartyExp, after - before);
            SetStatus(StatusMultiplierApplied);
        }
    }

    private static float GetAdjustedRate(long exp, float rate, float multiplier)
    {
        var maximumRequested = float.IsPositiveInfinity(multiplier);
        if ((!maximumRequested && !(multiplier is > 1 and <= 900_000)) || rate <= 0 || !float.IsFinite(rate))
            return rate;

        // The engine multiplies this float rate by the base XP in double precision.
        // Round the rate ceiling down if converting it to float exceeded the XP limit.
        var maximumRate = (float)(int.MaxValue / (double)exp);
        if ((double)maximumRate * exp > int.MaxValue)
            maximumRate = MathF.BitDecrement(maximumRate);

        var requestedRate = maximumRequested ? maximumRate : (float)Math.Min((double)rate * multiplier, maximumRate);
        return Math.Max(rate, requestedRate);
    }

    private static bool TryGetEligibleIndividual(nint database, nint handle, out nint individual, out bool isLocalPlayer)
    {
        individual = 0;
        isLocalPlayer = false;
        if (!TryRead(_gameModule + WorldStorageRva, out nint world) || world == 0 ||
            !TryRead(world + 0x38, out nint netDriver) || netDriver != 0 ||
            !TryRead(world + 0x1B8, out nint gameInstance) ||
            !TryRead(gameInstance + GameInstanceExpDatabase, out nint liveDatabase) || liveDatabase != database ||
            !TryRead(gameInstance + 0x38, out nint players) ||
            !TryRead(gameInstance + 0x40, out int playerCount) || playerCount != 1 ||
            !TryRead(players, out nint localPlayer) ||
            !TryRead(localPlayer + 0x30, out nint controller) ||
            !TryRead(controller + 0x338, out nint pawn) ||
            !TryRead(pawn + 0x638, out nint parameterComponent) ||
            !TryRead(parameterComponent + 0x170, out nint localHandle) || localHandle == 0 ||
            !TryRead(parameterComponent + 0x178, out nint localIndividual) || localIndividual == 0 ||
            !TryRead(localIndividual + IndividualIsPlayer, out byte isPlayer) || isPlayer != 1)
            return false;

        if (handle == localHandle)
        {
            individual = localIndividual;
            isLocalPlayer = true;
            return true;
        }

        if (!TryRead(controller + 0x298, out nint state) ||
            !TryRead(state + 0x628, out nint otomo) ||
            !TryRead(otomo + 0x28, out Guid teamId) || teamId == Guid.Empty ||
            !TryRead(localHandle, out nint localVtable) ||
            !TryRead(localVtable + HandleGetParameterSlot, out nint getter) ||
            getter < _gameModule || getter >= _gameModule + ImageSize ||
            !TryRead(handle, out nint receiverVtable) ||
            !TryRead(receiverVtable + HandleGetParameterSlot, out nint receiverGetter) ||
            receiverGetter != getter)
            return false;

        var candidate = ((delegate* unmanaged<nint, nint>)getter)(handle);
        if (candidate == 0 || candidate == localIndividual ||
        !TryRead(candidate + IndividualIsPlayer, out isPlayer) || isPlayer != 0 ||
            !TryRead(candidate + IndividualSlotContainer, out Guid candidateTeam) || candidateTeam != teamId)
            return false;

        individual = candidate;
        return true;
    }

    private static void SetStatus(int status)
    {
        var control = (SharedControl*)Volatile.Read(ref _controlPointer);
        if (control != null && control->Magic == Magic && control->Version == ProtocolVersion)
            Volatile.Write(ref control->Status, status);
    }

    private static bool IsSupportedImage(nint moduleBase, out uint imageSize)
    {
        imageSize = 0;
        if (!TryRead(moduleBase, out ushort mz) || mz != 0x5A4D || !TryRead(moduleBase + 0x3C, out int peOffset) || peOffset is < 0x40 or > 0x1000 ||
            !TryRead(moduleBase + peOffset, out uint pe) || pe != 0x00004550 ||
            !TryRead(moduleBase + peOffset + 8, out uint timestamp) || timestamp != ImageTimestamp ||
            !TryRead(moduleBase + peOffset + 24 + 56, out imageSize) || imageSize != ImageSize)
            return false;
        return true;
    }

    private static bool IsReadable(nint address, int size) => IsReadable(address, (nuint)size);

    private static bool IsReadable(nint address, nuint size)
    {
        if (address == 0 || size == 0 || VirtualQuery(address, out var info, (nuint)sizeof(MemoryBasicInformation)) == 0 ||
            info.State != 0x1000 || (info.Protect & (0x01 | 0x100)) != 0)
            return false;
        var start = (nuint)address;
        var region = (nuint)info.BaseAddress;
        return start >= region && start - region < info.RegionSize && size <= info.RegionSize - (start - region);
    }

    private static bool IsWritable(nint address, nuint size)
    {
        if (address == 0 || size == 0 || VirtualQuery(address, out var info, (nuint)sizeof(MemoryBasicInformation)) == 0 ||
            info.State != 0x1000 || (info.Protect & (0x01 | 0x100)) != 0 ||
            (info.Protect & 0xFF) is not (0x04 or 0x08 or 0x40 or 0x80))
            return false;
        var start = (nuint)address;
        var region = (nuint)info.BaseAddress;
        return start >= region && start - region < info.RegionSize && size <= info.RegionSize - (start - region);
    }

    private static bool TryRead<T>(nint address, out T value) where T : unmanaged
    {
        value = default;
        if (!IsReadable(address, sizeof(T)))
            return false;
        value = *(T*)address;
        return true;
    }

    private static bool TryWrite<T>(nint address, T value) where T : unmanaged
    {
        if (!IsWritable(address, (nuint)sizeof(T)))
            return false;
        *(T*)address = value;
        Thread.MemoryBarrier();
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryBasicInformation
    {
        public nint BaseAddress;
        public nint AllocationBase;
        public uint AllocationProtect;
        public ushort PartitionId;
        public nuint RegionSize;
        public uint State;
        public uint Protect;
        public uint Type;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandleW(string? moduleName);

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentProcess();

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool VirtualProtect(nint address, nuint size, uint newProtect, out uint oldProtect);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nuint VirtualQuery(nint address, out MemoryBasicInformation info, nuint length);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FlushInstructionCache(nint process, nint address, nuint size);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint WaitForSingleObject(nint handle, uint milliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint VirtualAlloc(nint address, nuint size, uint allocationType, uint protection);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool VirtualFree(nint address, nuint size, uint freeType);

}

