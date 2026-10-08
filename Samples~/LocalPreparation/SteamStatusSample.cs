// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

/// <summary>Optional authored sample reading cached neutral platform status without native activation.</summary>
public sealed class SteamStatusSample : MonoBehaviour
{
    [ShowInInspector, ReadOnly, Tooltip("The last explicit cached observation, never a native acceptance claim.")]
    private string _observation = "Not checked";
    /// <summary>Reads the active provider's cached status, or reports absence.</summary>
    [Button("Refresh cached status")]
    public void RefreshStatus() => _observation = BrickHost.Current?.TryGet<IForgePlatformStatus>(out var status) == true ? status.Snapshot.Reason : "No active platform provider.";
}
