using System;

namespace BossRoom
{
    /// <summary>All adjustable numbers for the generated boss room. 1 unit = 1 m.</summary>
    [Serializable]
    public class BossRoomSettings
    {
        public float tunnelWidth = 4f;
        public float tunnelHeight = 3.5f;
        public float tunnelLength = 45f;
        public float domeRadius = 22f;
        public float domeHeight = 14f;
        public float ringWidth = 5f;
        public float platformRadius = 12f;
        public float platformHeight = 0f; // flush with the ledges
        public float chasmDepth = 30f;
        public float noiseAmount = 0.4f;
        public int coalCount = 30; // per side: the trail runs both ways round the dome from the brazier
        public int seed = 12345;
    }
}
