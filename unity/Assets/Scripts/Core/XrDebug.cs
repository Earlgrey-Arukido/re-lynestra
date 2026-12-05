using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

namespace ReLynestra.Core
{
    public static class XrDebug
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Log()
        {
            var settings = XRGeneralSettings.Instance;
            Debug.Log($"[XR] isDeviceActive={XRSettings.isDeviceActive} " +
                      $"loadedDevice={XRSettings.loadedDeviceName} " +
                      $"manager={(settings != null && settings.Manager != null)} " +
                      $"activeLoader={(settings?.Manager?.activeLoader != null ? settings.Manager.activeLoader.name : "none")}");
        }
    }
}
