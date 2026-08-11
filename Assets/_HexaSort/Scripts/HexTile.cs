using System.Collections.Generic;
using UnityEngine;

namespace HexaSort
{
    /// <summary>
    /// Tracks the material and hexagon stack of a tile for sorting gameplay.
    /// Attached to both track tiles and the target tile.
    /// </summary>
    public class HexTile : MonoBehaviour
    {
        [System.NonSerialized]
        public Material tileMaterial;

        private readonly List<GameObject> _hexagons = new List<GameObject>();

        public int HexagonCount => _hexagons.Count;

        public void AddHexagon(GameObject hex)
        {
            _hexagons.Add(hex);
        }

        public GameObject RemoveTopHexagon()
        {
            if (_hexagons.Count == 0) return null;
            var hex = _hexagons[_hexagons.Count - 1];
            _hexagons.RemoveAt(_hexagons.Count - 1);
            return hex;
        }
    }
}
