// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEngine;

namespace Geurts.GameForge.Steam
{
    /// <summary>Frame-based callback owner in retained SCN_BigBang, independent of simulation time scale.</summary>
    [AddComponentMenu("")]
    public sealed class SteamCallbackHost : MonoBehaviour
    {
        private SteamSession _session;
        internal void Bind(SteamSession session) { _session = session; }
        private void Update() => _session?.Tick();
    }
}
