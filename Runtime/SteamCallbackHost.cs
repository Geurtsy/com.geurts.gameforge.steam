// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEngine;

namespace Geurts.GameForge.Steam
{
    /// <summary>Frame-based callback owner in retained SCN_BigBang, independent of simulation time scale.</summary>
    [AddComponentMenu("")]
    public sealed class SteamCallbackHost : MonoBehaviour
    {
        private SteamSession _session;
        /// <summary>Binds the callback host to the runtime session owned by Steam.</summary>
        /// <param name="session">The current Steam session, or null when released.</param>
        internal void Bind(SteamSession session) { _session = session; }
        /// <summary>Advances the native callback pump and managed timeouts at Unity's required frame boundary.</summary>
        private void Update() => _session?.Tick();
    }
}
