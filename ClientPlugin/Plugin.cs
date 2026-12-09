using System.Collections.Generic;
using System.Reflection;
using ClientPlugin.Anomaly;
using ClientPlugin.RichHud;
using ClientPlugin.Settings;
using ClientPlugin.Settings.Layouts;
using JetBrains.Annotations;
using Sandbox.Graphics.GUI;
using VRage.Plugins;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("HdrOutput.Dx11")]

#if !DEV_BUILD
[assembly: AssemblyVersion("1.4.1.0")]
[assembly: AssemblyFileVersion("1.4.1.0")]
#endif

namespace ClientPlugin;

public class Plugin : IPlugin
{
    public const string Name = "HdrOutput";
    // Public for HdrOutput.Dx11. The JIT rejects calls to these internal
    // members with ArgumentException ("Value does not fall within the expected
    // range") even with InternalsVisibleTo, so the satellite never starts.
    public static string StatusTitle { get; set; } = "HDR Output";
    public static string StatusInfo { get; set; }
    public static bool DisplayHdrSupported { get; set; }
    // False until DXGI (DX11) or DisplayServices.Info (Vulkan) has read the monitor.
    public static bool DisplayHdrKnown { get; set; }
    public static bool IsLive { get; set; }

    public const string WindowsHdrOffWarning = "Windows HDR is off: turn on Use HDR in Windows display settings first";

    // Shown above the HDR toggle in Pulsar and Rich HUD; never blocks the toggle itself.
    public static string HdrWarning =>
        !DisplayHdrKnown ? "Windows HDR: checking display..." :
        DisplayHdrSupported ? "Windows HDR: on" :
        Config.Current.ForceEnable ? "Windows HDR is off (Force enable is on)" :
        WindowsHdrOffWarning;
    public static string AssetFolder { get; internal set; }
    public static string AnomalyPackRoot { get; internal set; }

    private SettingsGenerator _settingsGenerator;

    [UsedImplicitly]
    public void LoadAssets(string path)
    {
        VRage.Utils.MyLog.Default.WriteLine($"HDR: LoadAssets called with path: {path}");
        AssetFolder = path;
        if (AnomalyRenderer.AllowDx11Device)
            Dx11Bridge.Call("SetAssetsPath", path);
    }

    [UsedImplicitly]
    public void LoadAssets(IReadOnlyDictionary<string, string> assets)
    {
        if (assets == null)
            return;
        foreach (var pair in assets)
        {
            if (string.IsNullOrEmpty(pair.Value))
                continue;
            VRage.Utils.MyLog.Default.WriteLine($"HDR: asset {pair.Key}={pair.Value}");
            if (pair.Key == "AnomalyPack")
                AnomalyPackRoot = pair.Value;
            else
                AssetFolder = pair.Value;
        }
        if (AnomalyRenderer.AllowDx11Device)
            Dx11Bridge.Call("ApplyAssets");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public void Init(object gameInstance)
    {
        if (Config.Current.DisabledAfterCrash)
        {
            StatusTitle = "HDR Output — Disabled (last launch crashed)";
            StatusInfo = "Auto-disabled after a crash during plugin init.\n" +
                         "Uncheck 'DisabledAfterCrash' in the config to retry on next launch.";
            VRage.Utils.MyLog.Default.WriteLine("HDR: Skipped due to DisabledAfterCrash flag");
            _settingsGenerator = new SettingsGenerator();
            AnomalyTerminalHook.TryInstall();
            return;
        }
        _settingsGenerator = new SettingsGenerator();
        AnomalyTerminalHook.TryInstall();
    }

    public void Dispose()
    {
        AnomalyConsumerDemand.Release();
        ConfigStorage.FlushPending(true);
        if (AnomalyRenderer.AllowGuestWork)
        {
            GuestDisplay.Disable();
            RequestRenderer(false);
        }
        if (AnomalyRenderer.AllowDx11Device)
            Dx11Bridge.Call("OnDispose");
        SatelliteAssembly.Reset();
    }

    public void Update()
    {
        AnomalyConsumerDemand.Update(false);
        PluginStatusPage.TryInstall("HDR", Config.ShowStatus);
        AnomalyTerminalHook.TryInstall();
        AnomalyTerminalHook.RefreshWarning();
        ConfigStorage.FlushPending();
        if (AnomalyRenderer.AllowGuestWork)
        {
            var enabled = Config.Current.Enabled && !Config.Current.DisabledAfterCrash;
            RequestRenderer(enabled);
            GuestDisplay.Update(enabled);
        }
        if (AnomalyRenderer.Decided && !AnomalyRenderer.AllowDx11Device && !Config.Current.DisabledAfterCrash)
        {
            StatusTitle = AnomalyRenderer.LinuxRequiresGuest
                ? "HDR Output — waiting for Vulkan"
                : AnomalyRenderer.AllowGuestWork
                    ? "HDR Output — Vulkan"
                    : "HDR Output — DX11 display closed";
            StatusInfo = AnomalyRenderer.AllowGuestWork
                ? "FP16 presentation request: " + (Config.Current.Enabled ? "on" : "off") + ". " + GuestDisplay.Status + "."
                : AnomalyRenderer.LinuxRequiresGuest
                    ? "Linux stays idle until Anomaly's Vulkan guest bus is open."
                    : "Swapchain path stays on DX11. Renderer is " + AnomalyRenderer.ActiveName + ".";
            IsLive = false;
        }
        if (!AnomalyRenderer.AllowDx11Device || Config.Current.DisabledAfterCrash)
            return;
        Dx11Bridge.Call("OnUpdate");
    }

    internal static string ResolvePackRoot()
    {
        if (!string.IsNullOrEmpty(AnomalyPackRoot) && System.IO.Directory.Exists(AnomalyPackRoot))
            return AnomalyPackRoot;
        if (string.IsNullOrEmpty(AssetFolder))
            return AnomalyPackRoot;
        var nested = System.IO.Path.Combine(AssetFolder, "AnomalyPack");
        return System.IO.Directory.Exists(nested) ? nested : AnomalyPackRoot;
    }

    static void RequestRenderer(bool enabled)
    {
        foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType("ClientPlugin.Shaders.DisplayServices", false);
            if (type == null)
                continue;
            type.GetMethod(enabled ? "Request" : "Release")?.Invoke(null, new object[] { 1 });
            return;
        }
    }

    [UsedImplicitly]
    public void OpenConfigDialog()
    {
        _settingsGenerator.SetLayout<Simple>();
        MyGuiSandbox.AddScreen(_settingsGenerator.Dialog);
    }
}
