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
            EditorGUILayout.LabelField($"{(MechanicSet)s.Set}   {s.Mechanics}   difficulty {s.Difficulty:0.00}");
            EditorGUILayout.LabelField($"X/S ratio {s.Ratio:0.00} (target {s.TargetRatio:0.00})   walls {s.WallCount}  specials {s.SpecialCount}  empty {s.EmptyCount}  rewards {s.CountOf(CellType.Reward)}");
            EditorGUILayout.LabelField($"decoys {s.DecoyCount}  decisions {s.DecisionPoints}/{s.Solution.Length}  forced {s.ForcedRatio:P0}  solutions {(s.SolutionCount >= 50 || s.SolutionCount < 0 ? "50+" : s.SolutionCount.ToString())}");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button($"Play stage {preview + 1}", GUILayout.Height(26))) PlayStage(preview);
                if (GUILayout.Button("Play from stage 1", GUILayout.Height(26))) PlayStage(0);
            }
            var style = new GUIStyle(EditorStyles.textArea) { font = Font.CreateDynamicFontFromOSFont("Consolas", 14), fontSize = 14 };
            EditorGUILayout.TextArea(s.ToAscii(), style);

            // The difficulty curve, one row per stage.
            EditorGUILayout.LabelField("Difficulty curve", EditorStyles.boldLabel);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            for (int i = 0; i < lib.Stages.Count; i++)
            {
                var st = lib.Stages[i];
                var r = EditorGUILayout.GetControlRect(false, 16);
                if (GUI.Button(new Rect(r.x, r.y, 40, r.height), (i + 1).ToString(), i == preview ? EditorStyles.miniButtonMid : EditorStyles.miniButton)) preview = i;
                var bar = new Rect(r.x + 44, r.y + 2, (r.width - 300) * st.Difficulty, r.height - 4);
                EditorGUI.DrawRect(bar, Color.Lerp(new Color(0.2f, 0.7f, 0.5f), new Color(0.9f, 0.35f, 0.2f), st.Difficulty));
                GUI.Label(new Rect(r.xMax - 250, r.y, 250, r.height), $"{st.Difficulty:0.00}  r {st.Ratio:0.00}  {st.Mechanics}  empty {st.EmptyCount}", EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>Testing only: starts Play mode on the given stage (GameController loads the saved stage index).</summary>
        static void PlayStage(int index)
        {
            PlayerPrefs.SetInt(GameController.SaveKey, index);
            PlayerPrefs.Save();
            if (EditorApplication.isPlaying)
            {
                var gc = Object.FindAnyObjectByType<GameController>();
                if (gc != null) gc.LoadStage(index);
            }
            else EditorApplication.isPlaying = true;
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
                if (StageValidator.Validate(s) != null) invalid++;
                lib.Stages.Add(s);
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log($"Stage Baker: {count} stages in {sw.Elapsed.TotalSeconds:0.0}s, {invalid} invalid.");
            return lib;
        }
    }
}
