using UnityEngine;

namespace PuzzleRoom
{
    /// <summary>
    /// Pure layout numbers for the puzzle room. Entrance (south wall) at -Z, gate and exit corridor at +Z,
    /// west alcove (moon) at -X, east alcove (sun) at +X. Floor is y = 0.
    /// </summary>
    public static class PuzzleRoomLayout
    {
        // Which way each pillar must face: 0 = north (gate), 1 = east, 2 = south (entrance), 3 = west.
        public static readonly int[] Solution = { 1, 3, 0, 2 };

        // One riddle per pillar, I to IV from the west. Editable later on the RotationPuzzle component.
        public static readonly string[] DefaultRiddles =
        {
            "Face the bed where the sun is born.",
            "The sun's last gasp falls here. Look toward the hollow where it sinks.",
            "Look to the iron that wants to open, and cannot yet.",
            "Return your gaze to where your fear began.",
        };

        public static readonly string[] Numerals = { "I", "II", "III", "IV" };

        public const float PillarSpacing = 3f;
        public const float RoomHalfWidth = 10f;
        public const float RoomSouthZ = -12f;
        public const float RoomNorthZ = 12f;
        public const float WallHeight = 6f;
        public const float WallThickness = 0.6f;

        public const float GateWidth = 9.4f;     // about the width of the MobRoom gate
        public const float GateHeight = 5f;
        public const float ExitDepth = 20f;      // the tunnel beyond the gate

        public const float EntranceWidth = 4f;   // the tunnel the player arrives through (south side)
        public const float EntranceHeight = 4f;
        public const float EntranceLength = 10f;

        public const float PillarHeight = 1.2f;

        public const float AlcoveCenterZ = 4f;
        public const float AlcoveWidth = 4f;
        public const float AlcoveDepth = 3f;
        public const float AlcoveHeight = 4f;

        /// <summary>Pillars stand in a row along X, numbered I to IV from the west.</summary>
        public static Vector3 PillarPosition(int index) => new Vector3((index - 1.5f) * PillarSpacing, PillarHeight * 0.5f, 0f);

        /// <summary>World direction a pillar's marker points in after the given number of quarter turns.</summary>
        public static Vector3 FacingForStep(int step)
        {
            switch (((step % 4) + 4) % 4)
            {
                case 0: return Vector3.forward;
                case 1: return Vector3.right;
                case 2: return Vector3.back;
                default: return Vector3.left;
            }
        }

        /// <summary>At the far end of the entrance tunnel, facing the room.</summary>
        /// The Player's origin is the middle of its 2 m capsule, so it spawns 1.1 above the floor (same as the boss room).
        public static Vector3 PlayerSpawn => new Vector3(0f, 1.1f, RoomSouthZ - EntranceLength + 1.5f);
        /// <summary>Plaques hang above their pillar, out of the way.</summary>
        public static Vector3 PlaquePosition(int index) => new Vector3((index - 1.5f) * PillarSpacing, 3.3f, 0f);
        /// <summary>To the right of the pillars (+X) as the player faces the gate.</summary>
        public static Vector3 ButtonPosition => new Vector3(7.5f, 0f, 0f);
        public static Vector3 GatePosition => new Vector3(0f, 0f, RoomNorthZ + WallThickness * 0.5f);   // in the middle of the north wall
        /// <summary>Just past the gate, so the glow and fade play while the player walks down the tunnel.</summary>
        public static Vector3 ExitTriggerCenter => new Vector3(0f, 1.5f, RoomNorthZ + 3f);

        /// <summary>side = -1 for the west alcove (moon), +1 for the east alcove (sun). The point is on the room's wall plane.</summary>
        public static Vector3 AlcoveDoorCenter(int side) => new Vector3(side * RoomHalfWidth, 0f, AlcoveCenterZ);

        /// <summary>Where a skeleton appears, inside the alcove.</summary>
        public static Vector3 AlcoveSpawn(int side) => new Vector3(side * (RoomHalfWidth + AlcoveDepth * 0.5f), 0f, AlcoveCenterZ);
    }
}
