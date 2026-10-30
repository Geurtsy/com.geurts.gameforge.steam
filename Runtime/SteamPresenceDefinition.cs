// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Steam
{
    /// <summary>Reusable authored presence fields; game state and published localization tokens are supplied by the game.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Steam/Presence Definition", fileName = "SO_Steam_Presence")]
    public sealed class SteamPresenceDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Exact Steam keys and game-authored values. For modern friends-list display supply steam_display with an existing published localization token. No fields are published by editing this asset."), ForgeSection("Presence fields"), BoxGroup("Presence fields/Values", false)]
        private List<SteamPresenceEntry> _fields = new List<SteamPresenceEntry>();
        /// <summary>Returns immutable external-identity fields for validation and explicit publication.</summary>
        public IReadOnlyList<ForgePresenceField> Fields => _fields?.Select(field => field == null ? null : new ForgePresenceField(field.key, field.value)).ToArray();
        /// <summary>Reports authored UTF-8, uniqueness and bounded-field errors without native calls.</summary>
        public string ConfigurationIssue() => SteamClientServices.ValidatePresence(Fields);
        /// <summary>Sets an in-memory definition through the same validation as no-code authoring.</summary>
        public void Configure(IEnumerable<ForgePresenceField> fields)
        {
            var values = fields?.ToArray(); string issue = SteamClientServices.ValidatePresence(values);
            if (issue != null) throw new ArgumentException(issue);
            _fields = values.Select(field => new SteamPresenceEntry { key = field.Key, value = field.Value }).ToList();
        }
    }

    /// <summary>Unity-serialized authored pair; keys are provider identities, not Unity object connections.</summary>
    [Serializable]
    public sealed class SteamPresenceEntry
    {
        [Tooltip("Exact case-sensitive Steam presence key, fewer than 64 UTF-8 bytes.")] public string key;
        [Tooltip("Game-authored value, fewer than 256 UTF-8 bytes. Localization tokens must exist in Steamworks.")] public string value;
    }
}
