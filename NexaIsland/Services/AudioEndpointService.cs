using System.Runtime.InteropServices;

namespace NexaIsland.Services;

/// <summary>
/// Reads and controls the default Windows render endpoint through the built-in Core Audio COM API.
/// No polling or third-party runtime dependency is introduced by this service.
/// </summary>
internal static class AudioEndpointService
{
    private const uint ClsCtxAll = 23;
    private static readonly Guid AudioEndpointVolumeIid = new("5CDF2C82-841E-4546-9722-0CF74078229A");

    public static AudioEndpointState GetDefaultState() =>
        WithDefaultEndpoint(endpoint =>
        {
            Check(endpoint.GetMasterVolumeLevelScalar(out var volume));
            Check(endpoint.GetMute(out var isMuted));
            return new AudioEndpointState(Math.Clamp(volume, 0f, 1f), isMuted);
        });

    public static void SetVolume(float volume)
    {
        if (!float.IsFinite(volume))
            throw new ArgumentOutOfRangeException(nameof(volume));

        WithDefaultEndpoint(endpoint =>
        {
            var context = Guid.Empty;
            Check(endpoint.SetMasterVolumeLevelScalar(Math.Clamp(volume, 0f, 1f), ref context));
            return true;
        });
    }

    public static void AdjustVolume(float delta)
    {
        if (!float.IsFinite(delta))
            throw new ArgumentOutOfRangeException(nameof(delta));

        WithDefaultEndpoint(endpoint =>
        {
            Check(endpoint.GetMasterVolumeLevelScalar(out var current));
            var context = Guid.Empty;
            Check(endpoint.SetMasterVolumeLevelScalar(Math.Clamp(current + delta, 0f, 1f), ref context));
            return true;
        });
    }

    public static void ToggleMute() =>
        WithDefaultEndpoint(endpoint =>
        {
            Check(endpoint.GetMute(out var isMuted));
            var context = Guid.Empty;
            Check(endpoint.SetMute(!isMuted, ref context));
            return true;
        });

    private static T WithDefaultEndpoint<T>(Func<IAudioEndpointVolume, T> action)
    {
        IMMDeviceEnumerator? enumerator = null;
        IMMDevice? device = null;
        object? activated = null;

        try
        {
            enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
            Check(enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out var defaultDevice));
            device = defaultDevice;

            if (device is null)
                throw new InvalidOperationException("Windows did not return a default audio output device.");

            var interfaceId = AudioEndpointVolumeIid;
            Check(device.Activate(ref interfaceId, ClsCtxAll, IntPtr.Zero, out var endpointObject));
            activated = endpointObject;

            return action((IAudioEndpointVolume)activated);
        }
        finally
        {
            ReleaseComObject(activated);
            ReleaseComObject(device);
            ReleaseComObject(enumerator);
        }
    }

    private static void Check(int hresult)
    {
        if (hresult < 0)
            Marshal.ThrowExceptionForHR(hresult);
    }

    private static void ReleaseComObject(object? instance)
    {
        if (instance is not null && Marshal.IsComObject(instance))
            _ = Marshal.ReleaseComObject(instance);
    }

    private enum EDataFlow
    {
        Render = 0,
        Capture = 1,
        All = 2
    }

    private enum ERole
    {
        Console = 0,
        Multimedia = 1,
        Communications = 2
    }

    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorComObject
    {
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(EDataFlow dataFlow, uint stateMask, out IntPtr devices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice device);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig]
        int Activate(
            ref Guid interfaceId,
            uint classContext,
            IntPtr activationParameters,
            [MarshalAs(UnmanagedType.IUnknown)] out object interfacePointer);
    }

    [ComImport]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint channelCount);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, ref Guid eventContext);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, ref Guid eventContext);
        [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool isMuted, ref Guid eventContext);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool isMuted);
    }
}

internal readonly record struct AudioEndpointState(float Volume, bool IsMuted);
