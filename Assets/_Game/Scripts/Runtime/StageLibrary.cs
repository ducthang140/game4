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
        /// <summary>366 daily stages, indexed by DailySchedule.DayIndex (same stage for a date every year).</summary>
        public List<StageData> Daily = new List<StageData>();
    }
}
