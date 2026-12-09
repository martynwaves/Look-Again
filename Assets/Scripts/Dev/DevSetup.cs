// Without a headset, spawns the XR Interaction Simulator for mouse and keyboard play, its controllers starting where hands rest.
// Also stops its Q and E keys lowering or lifting the view off the floor, and hides a few harmless log messages in the Editor, in and out of Play mode.

using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using Object = UnityEngine.Object;

public static class DevSetup
{
    const string SimulatorResourcePath = "XR Interaction Simulator";
    const string SimulatedControllerLayout = "XRSimulatedController";
    const float HeadsetStartTimeout = 10f;

    // Where the simulated right controller starts, from the eyes (the left mirrors it): lower and wider, where hands rest
    static readonly Vector3 SimulatedHandRest = new(0.17f, -0.06f, 0.4f);

    // The simulator's mouse ignores anything nearer the camera than this; its default of 0.5 m hides the tops of items on the belt
    const float SimulatedAimRadius = 0.3f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static async void StartSimulatorIfNoHeadset()
    {
        if (HeadsetDisplay() is { } display)
        {
            float giveUpAt = Time.realtimeSinceStartup + HeadsetStartTimeout;
            while (!display.running && Time.realtimeSinceStartup < giveUpAt)
            {
                await Awaitable.NextFrameAsync();
                if (!Application.isPlaying) return;
            }
            if (display.running) return;
            Debug.LogWarning($"A headset was found but did not start within {HeadsetStartTimeout} seconds, so mouse and keyboard controls are on instead. Restart with the headset awake to use it.");
        }
        StartSimulator();
    }

    // Kept apart from the waiting above, since C# does not allow unsafe code in an async method
    static void StartSimulator()
    {
        GameObject prefab = Resources.Load<GameObject>(SimulatorResourcePath);
        if (prefab == null)
        {
            Debug.LogWarning($"XR Interaction Simulator prefab is missing at Resources/{SimulatorResourcePath}, keyboard and mouse controls are off.");
            return;
        }
        unsafe
        {
            InputSystem.onDeviceCommand -= AnswerHapticCapabilities;
            InputSystem.onDeviceCommand += AnswerHapticCapabilities;
        }
        GameObject simulator = Object.Instantiate(prefab);
        simulator.name = prefab.name;
        Object.DontDestroyOnLoad(simulator);
        RestSimulatedControllers(simulator);
        KeepOnTheFloor(simulator);
    }

    // The simulator's Q and E move the view straight down or up, off the player's height, which the game has no use for
    static void KeepOnTheFloor(GameObject simulator)
    {
        XRInteractionSimulator controls = simulator.GetComponentInChildren<XRInteractionSimulator>();
        InputAction vertical = controls != null ? controls.translateYInput?.inputActionReference?.action : null;
        if (vertical == null) return;
        for (int i = 0; i < vertical.bindings.Count; i++)
            if (vertical.bindings[i].isPartOfComposite && vertical.bindings[i].path is "<Keyboard>/q" or "<Keyboard>/e")
                vertical.ApplyBindingOverride(i, new InputBinding { overridePath = "" });
    }

    // The simulator starts its controllers just under the eyes, which shows the hands huge and close; its starting poses are private
    static void RestSimulatedControllers(GameObject simulator)
    {
        XRInteractionSimulator controls = simulator.GetComponentInChildren<XRInteractionSimulator>();
        if (controls == null) return;
        controls.deviceAimCameraRadius = SimulatedAimRadius;
        foreach ((string field, float side) in new[] { ("m_LeftControllerState", -1f), ("m_RightControllerState", 1f) })
        {
            FieldInfo state = typeof(XRInteractionSimulator).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (state?.GetValue(controls) is not XRSimulatedControllerState pose) continue;
            pose.devicePosition = new Vector3(side * SimulatedHandRest.x, SimulatedHandRest.y, SimulatedHandRest.z);
            state.SetValue(controls, pose);
        }
    }

    // XR is initialised before the first scene loads, and OpenXR only keeps its display when it found a headset
    static UnityEngine.XR.XRDisplaySubsystem HeadsetDisplay()
    {
        List<UnityEngine.XR.XRDisplaySubsystem> displays = new();
        SubsystemManager.GetSubsystems(displays);
        return displays.Count > 0 ? displays[0] : null;
    }

    static unsafe long? AnswerHapticCapabilities(InputDevice device, InputDeviceCommand* command)
    {
        if (device.layout != SimulatedControllerLayout || command->type != default(GetHapticCapabilitiesCommand).typeStatic) return null;
        ((GetHapticCapabilitiesCommand*)command)->numChannels = 1;
        return 0;
    }

#if UNITY_EDITOR
    // SubsystemRegistration runs before XR starts, which is when OpenXR logs its line
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    [UnityEditor.InitializeOnLoadMethod]
    static void InstallLogFilter()
    {
        if (Debug.unityLogger.logHandler is LogFilter) return;
        Debug.unityLogger.logHandler = new LogFilter(Debug.unityLogger.logHandler);
    }

    class LogFilter : ILogHandler
    {
        static readonly string[] HiddenPrefixes =
        {
            "Loading OpenXR loader library at path: ",
            "To avoid interfering with point and click interactions, XRUIInputModule mouse and touch input will be disabled",
            "Error reason is 'NoSubscription'",
        };

        readonly ILogHandler inner;

        public LogFilter(ILogHandler inner) { this.inner = inner; }

        public void LogFormat(LogType logType, Object context, string format, params object[] args)
        {
            if (logType == LogType.Log && args.Length == 1 && args[0] is string message && IsHidden(message)) return;
            inner.LogFormat(logType, context, format, args);
        }

        public void LogException(Exception exception, Object context) => inner.LogException(exception, context);

        static bool IsHidden(string message)
        {
            foreach (string prefix in HiddenPrefixes) if (message.StartsWith(prefix)) return true;
            return false;
        }
    }
#endif
}
