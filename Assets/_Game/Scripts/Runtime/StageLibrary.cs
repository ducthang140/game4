using System.Collections.Generic;
using UnityEngine;

namespace GridPuzzle
{
    /// <summary>Pre-baked stages, written by Tools > Grid Puzzle > Stage Baker.</summary>
    [CreateAssetMenu(menuName = "Grid Puzzle/Stage Library", fileName = "StageLibrary")]
    public class StageLibrary : ScriptableObject
    {
        public int BakeSeed;
        public List<StageData> Stages = new List<StageData>();
    }
}
