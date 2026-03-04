using UnityEngine;
using System.Collections.Generic;
using System.Linq;

namespace ScooterGame.Data
{
    [CreateAssetMenu(fileName = "ScooterLibrary", menuName = "ScooterGame/Scooter Library")]
    public class ScooterLibrary : ScriptableObject
    {
        public List<ScooterData> scooters = new List<ScooterData>();

        public ScooterData GetScooter(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return scooters.FirstOrDefault(s => s != null && s.scooterID == id);
        }

        public ScooterData GetDefaultScooter()
        {
            // Return first non-null scooter
            return scooters.FirstOrDefault(s => s != null);
        }
    }
}
