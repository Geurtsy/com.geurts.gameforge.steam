// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Steam
{
    /// <summary>Managed observation returned only after native initialization. No SDK types cross this boundary.</summary>
    public sealed class SteamObservation
    {
        public ForgePlatformIdentity Identity { get; }
        public bool Connected { get; }
        public bool OverlayAvailable { get; }
        /// <summary>Captures current native observations for the session owner.</summary>
        /// <param name="identity">Current observed identity, or null.</param>
        /// <param name="connected">Current logged-on client connection.</param>
        /// <param name="overlayAvailable">Current SDK overlay-support observation, independent of rendering proof.</param>
        public SteamObservation(ForgePlatformIdentity identity, bool connected, bool overlayAvailable)
        { Identity = identity; Connected = connected; OverlayAvailable = overlayAvailable; }
    }
    /// <summary>Small adapter extension point; production discovery uses the single pinned conditional backend.</summary>
    public interface ISteamBackend : IDisposable
    {
        event Action<SteamObservation> ObservationChanged;
        event Action<bool> OverlayChanged;
        /// <summary>Initializes once in the deliberately selected development or customer-player context and checks the actual AppID.</summary>
        /// <param name="expectedAppId">The explicitly selected development or real customer AppID.</param>
        /// <returns>The actual initial observations.</returns>
        SteamObservation Start(uint expectedAppId);
        /// <summary>Pumps callbacks on the owning main-thread host after successful startup.</summary>
        void Pump();
    }
    /// <summary>Marks adapters which arbitrate native ownership through God's shared registry before acquiring a process guard.</summary>
    public interface ISteamSharedNativeBackend
    {
        /// <summary>Invalidates cached platform/service state before the shared provider shuts down.</summary>
        event Action<string> NativeSessionWithdrawn;
    }
    /// <summary>Factory implemented in the optional, version-constrained vendor assembly.</summary>
    public interface ISteamBackendFactory
    {
        /// <summary>Creates an inactive adapter; construction must never initialize Steam.</summary>
        /// <returns>An adapter owned and disposed by the requesting session.</returns>
        ISteamBackend Create();
    }
    /// <summary>Optional pre-initialization customer launch policy, implemented only by the native adapter.</summary>
    public interface ISteamLaunchBackend
    {
        /// <summary>Checks an explicit real AppID before initialization. Never invoke in an Editor or local context.</summary>
        /// <param name="appId">Real game AppID, excluding sample 480.</param>
        /// <returns>True means Steam requested relaunch and this process must quit without initialization.</returns>
        bool RestartIfNecessary(uint appId);
    }
    /// <summary>Resolves the conditionally compiled Steamworks.NET adapter while keeping ordinary local mode independent.</summary>
    internal static class SteamBackendResolver
    {
        internal const string FactoryType = "Geurts.GameForge.Steam.Backend.SteamworksBackendFactory, Geurts.GameForge.Steam.Backend";
        internal static bool Available => Type.GetType(FactoryType, false) != null;
        /// <summary>Creates the current supported native backend factory instance when available.</summary>
        /// <returns>The selected backend, or null when no supported factory exists.</returns>
        internal static ISteamBackend Create()
        {
            var type = Type.GetType(FactoryType, false);
            if (type == null || !typeof(ISteamBackendFactory).IsAssignableFrom(type))
                throw new InvalidOperationException("The pinned Steamworks.NET backend is absent or incompatible. Add the tested project package and compile; local development remains available.");
            return ((ISteamBackendFactory)Activator.CreateInstance(type)).Create();
        }
    }
}
