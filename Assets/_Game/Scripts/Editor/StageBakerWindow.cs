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

        int count = 500;
        int seed = 1;
        int preview;
        Vector2 scroll;

        [MenuItem("Tools/Grid Puzzle/Stage Baker")]
        static void Open() => GetWindow<StageBakerWindow>("Stage Baker");

        void OnGUI()
        {
            EditorGUILayout.LabelField("Generate stages into " + LibraryPath, EditorStyles.boldLabel);
            count = EditorGUILayout.IntSlider("Stage count", count, 1, 1000);
            seed = EditorGUILayout.IntField("Seed", seed);
            if (GUILayout.Button("Bake + curate", GUILayout.Height(30))) Bake(count, seed);
            EditorGUILayout.HelpBox(
                $"Curation regenerates any stage with more than {StageCurator.MaxSolutions}→{StageCurator.MaxSolutionsHard} solutions or fewer than " +
                $"{StageCurator.MinDecisionFraction:P0}→{StageCurator.MinDecisionFractionHard:P0} decision steps (easy→hard, min {StageCurator.MinDecisions}), " +
                "rewards that give the route away (they mark the right turn at a choice, or sit in a row), or a layout that nearly matches an " +
                "earlier stage after mirroring or rotating 180°.\n" +
                $"Also bakes {DailySchedule.Days} daily stages (one per calendar date, seeded by month + day), curated the same way and never matching a campaign stage.", MessageType.None);

            var lib = AssetDatabase.LoadAssetAtPath<StageLibrary>(LibraryPath);
            if (lib == null || lib.Stages.Count == 0) { EditorGUILayout.HelpBox("No stages baked yet.", MessageType.Info); return; }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"{lib.Stages.Count} stages (seed {lib.BakeSeed})", EditorStyles.boldLabel);
            preview = EditorGUILayout.IntSlider("Preview stage", preview + 1, 1, lib.Stages.Count) - 1;
            var s = lib.Stages[preview];
            EditorGUILayout.LabelField($"{(MechanicSet)s.Set}   {s.Mechanics}   difficulty {s.Difficulty:0.00}");
            EditorGUILayout.LabelField($"X/S ratio {s.Ratio:0.00} (target {s.TargetRatio:0.00})   walls {s.WallCount}  specials {s.SpecialCount}  empty {s.EmptyCount}  rewards {s.CountOf(CellType.Reward)}");
            EditorGUILayout.LabelField($"rewards: {s.RewardHints} hints, {s.RewardTrail} trail links, {s.RewardLures} lures");
            EditorGUILayout.LabelField($"decoys {s.DecoyCount}  decisions {s.DecisionPoints}/{s.Solution.Length}  forced {s.ForcedRatio:P0}  solutions {(s.SolutionCount >= 50 || s.SolutionCount < 0 ? "50+" : s.SolutionCount.ToString())}");
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button($"Play stage {preview + 1}", GUILayout.Height(26))) PlayStage(preview);
                if (GUILayout.Button("Play from stage 1", GUILayout.Height(26))) PlayStage(0);
            }
            if (lib.Daily.Count == DailySchedule.Days)
            {
                var sb = new System.Text.StringBuilder($"{lib.Daily.Count} daily stages. Weekly rhythm (mean difficulty / X:S):  ");
                for (int c = 0; c < 7; c++)
                {
                    float d = 0, r = 0; int n = 0;
                    for (int i = c; i < lib.Daily.Count; i += 7) { d += lib.Daily[i].Difficulty; r += lib.Daily[i].Ratio; n++; }
                    sb.Append($"{c + 1}: {d / n:0.00}/{r / n:0.00}  ");
                }
                EditorGUILayout.LabelField(sb.ToString(), EditorStyles.miniLabel);
            }
            else EditorGUILayout.HelpBox("No daily stages baked yet (the game will generate them at runtime). Re-bake.", MessageType.Warning);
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
            var gc = EditorApplication.isPlaying ? Object.FindAnyObjectByType<GameController>() : null;
            if (gc != null) gc.LoadStage(index);
            else
            {
                PlayerPrefs.SetInt(GameController.EditorAutoStartKey, 1);
                if (!EditorApplication.isPlaying) EditorApplication.isPlaying = true;
            }
            PlayerPrefs.Save();
        }

        /// <summary>Generates, curates and saves the library; also callable from scripts. Returns null if cancelled.</summary>
        public static StageLibrary Bake(int count, int seed)
        {
            int done = 0;
            bool cancel = false;
            var report = new StageCurator.Report();
            var sw = Stopwatch.StartNew();
            var task = Task.Run(() => StageCurator.Build(count, seed, report,
                n => System.Threading.Volatile.Write(ref done, n), () => System.Threading.Volatile.Read(ref cancel)));
            try
            {
                while (!task.IsCompleted)
                {
                    int d = System.Threading.Volatile.Read(ref done);
                    if (EditorUtility.DisplayCancelableProgressBar("Stage Baker", $"Generating and curating: {d} generated for {count} stages", Mathf.Clamp01((float)d / count)))
                        System.Threading.Volatile.Write(ref cancel, true);
                    task.Wait(50);
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            var stages = task.Result;
            StageData[] daily = null;
            var dailyReport = new StageCurator.Report();
            if (!cancel && !System.Array.Exists(stages, x => x == null))
            {
                done = 0;
                var dtask = Task.Run(() => StageCurator.BuildDaily(seed, stages, dailyReport,
                    n => System.Threading.Volatile.Write(ref done, n), () => System.Threading.Volatile.Read(ref cancel)));
                try
                {
                    while (!dtask.IsCompleted)
                    {
                        int d = System.Threading.Volatile.Read(ref done);
                        if (EditorUtility.DisplayCancelableProgressBar("Stage Baker", $"Daily stages: {d} generated for {DailySchedule.Days} days", Mathf.Clamp01((float)d / DailySchedule.Days)))
                            System.Threading.Volatile.Write(ref cancel, true);
                        dtask.Wait(50);
                    }
                }
                finally { EditorUtility.ClearProgressBar(); }
                daily = dtask.Result;
            }
            if (cancel || System.Array.Exists(stages, x => x == null) || daily == null || System.Array.Exists(daily, x => x == null))
            {
                UnityEngine.Debug.LogWarning("Stage Baker: cancelled, library not changed.");
                return null;
            }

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
            lib.Daily.Clear();
            int dailyInvalid = 0;
            foreach (var s in daily)
            {
                if (StageValidator.Validate(s) != null) dailyInvalid++;
                lib.Daily.Add(s);
            }
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            UnityEngine.Debug.Log($"Stage Baker: {count} stages + {daily.Length} daily in {sw.Elapsed.TotalSeconds:0.0}s, {invalid} + {dailyInvalid} invalid; curation {report}; daily curation {dailyReport}.");
            return lib;
        }
    }
}
