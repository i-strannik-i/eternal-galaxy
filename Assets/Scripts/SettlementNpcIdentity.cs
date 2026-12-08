using UnityEngine;

namespace EternalGalaxy
{
    /// <summary>Stable identity shared by the Unity resident representation and server NPC registry.</summary>
    public sealed class SettlementNpcIdentity : MonoBehaviour
    {
        public string NpcId { get; private set; }
        public string Role { get; private set; }

        public void Initialize(string npcId, string role)
        {
            if (string.IsNullOrWhiteSpace(npcId) || string.IsNullOrWhiteSpace(role))
                throw new System.ArgumentException("NPC identity and role are required.");

            NpcId = npcId;
            Role = role;
        }
    }
}
