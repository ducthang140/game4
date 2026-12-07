using System.Diagnostics;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace GridPuzzle.EditorTools
{
    /// <summary>Tools > Grid Puzzle > Stage Baker: generates stages and saves them into the StageLibrary asset.</summary>
    public class StageBakerWindow : EditorWindow
    {
        public const string LibraryPath = "Assets/_Game/Resources/StageLibrary.asset";

        int count = 100;
        int seed = 1;
        int preview;
        Vector2 scroll;

        [MenuItem("Tools/Grid Puzzle/Stage Baker")]
        static void Open() => GetWindow<StageBakerWindow>("Stage Baker");

        void OnGUI()
        {
            EditorGUILayout.LabelField("Generate stages into " + LibraryPath, EditorStyles.boldLabel);
            count = EditorGUILayout.IntSlider("Stage count", count, 1, 500);
            seed = EditorGUILayout.IntField("Seed", seed);
            if (GUILayout.Button("Bake", GUILayout.Height(30))) Bake(count, seed);

            var lib = AssetDatabase.LoadAssetAtPath<StageLibrary>(LibraryPath);
            if (lib == null || lib.Stages.Count == 0) { EditorGUILayout.HelpBox("No stages baked yet.", MessageType.Info); return; }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"{lib.Stages.Count} stages (seed {lib.BakeSeed})", EditorStyles.boldLabel);
            preview = EditorGUILayout.IntSlider("Preview stage", preview + 1, 1, lib.Stages.Count) - 1;
            var s = lib.Stages[preview];
            EditorGUILayout.LabelField($"{s.Mechanics}  rewards {s.CountOf(CellType.Reward)}  walls {s.WallCount}  decoys {s.DecoyCount}  forced {s.ForcedRatio:P0}  solutions {(s.SolutionCount >= 50 ? "50+" : s.SolutionCount.ToString())}");
            scroll = EditorGUILayout.BeginScrollView(scroll);
            var style = new GUIStyle(EditorStyles.textArea) { font = Font.CreateDynamicFontFromOSFont("Consolas", 14), fontSize = 14 };
            EditorGUILayout.TextArea(s.ToAscii(), style);
            EditorGUILayout.EndScrollView();
        }

        /// <summary>Bakes the library; also callable from the command line / scripts.</summary>
        public static StageLibrary Bake(int count, int seed)
        {
            var stages = new StageData[count];
            int done = 0;
            var sw = Stopwatch.StartNew();
            var task = Task.Run(() => Parallel.For(0, count, i =>
            {
                stages[i] = StageGenerator.Generate(i, seed * 100_000 + i);
                System.Threading.Interlocked.Increment(ref done);
            }));
            try
            {
                while (!task.IsCompleted)
                {
                    if (EditorUtility.DisplayCancelableProgressBar("Stage Baker", $"Generating {done}/{count}", (float)done / count)) break;
                    task.Wait(50);
                }
                task.Wait();
            }
            finally { EditorUtility.ClearProgressBar(); }

            var lib = AssetDatabase.LoadAssetAtPath<StageLibrary>(LibraryPath);
            if (lib == null)
            {
                System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LibraryPath));
                lib = CreateInstance<StageLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.BakeSeed = seed;
            lib.Stages.Clear();
            int invalid = 0;
            foreach (var s in stages)
            {
                if (StageValidator.Validate(s, 9) != null) invalid++;
                lib.Stages.Add(s);
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log($"Stage Baker: {count} stages in {sw.Elapsed.TotalSeconds:0.0}s, {invalid} invalid.");
            return lib;
        }
    }
}
