using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScooterGame
{
    [Serializable]
    public class TrafficSpawnGroup
    {
        public string name;
        public List<TrafficVehicle> prefabs = new List<TrafficVehicle>();
    }
}
