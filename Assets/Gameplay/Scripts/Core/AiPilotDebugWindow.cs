#if UNITY_EDITOR
using PirateGame.Gameplay.AI;
using UnityEditor;
using UnityEngine;

namespace PirateGame.Gameplay
{
    internal sealed class AiPilotDebugWindow : EditorWindow
    {
        [SerializeField] private Vector2 target;
        private AiPilotDriver pilot;

        [MenuItem("Tools/Gameplay/Enemy AI Debug")]
        private static void Open() => GetWindow<AiPilotDebugWindow>("Enemy AI Debug");

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            target = EditorGUILayout.Vector2Field("World target",target);
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying))
            {
                if (GUILayout.Button("Bind Enemy Pilot"))
                {
                    var field = FindFirstObjectByType<BattleSessionBootstrap>();
                    if (field && field.TryBindEnemyPilot(out pilot))
                    {
                        AiPilotGameView.Show(pilot);
                        target = pilot.ShipApproach;
                    }
                }
                var brain = pilot ? pilot.GetComponent<EnemyAiBrain>() : null;
                if (brain)
                {
                    if (brain.enabled && GUILayout.Button("Take Manual Control"))
                    {
                        brain.enabled = false;
                        pilot.Cancel();
                    }
                    else if (!brain.enabled && GUILayout.Button("Resume Enemy AI"))
                    {
                        pilot.Cancel();
                        brain.ResetAfterManualControl();
                        brain.enabled = true;
                    }
                    EditorGUILayout.LabelField("Brain", $"{brain.Goal} / {brain.CurrentStep}");
                    EditorGUILayout.LabelField("Budget / utility", $"{brain.ObservedGold} G / {brain.Utility:F1}");
                    if (!string.IsNullOrEmpty(brain.LastFailure)) EditorGUILayout.LabelField("Last failure", brain.LastFailure);
                }
                using (new EditorGUI.DisabledScope(!pilot || !pilot.CanAct || brain && brain.enabled))
                {
                    if (GUILayout.Button("Move To Target")) pilot.TryRun(AiPilotAction.Move,target);
                    if (GUILayout.Button("Dock To HQ")) pilot.TryRun(AiPilotAction.Dock);
                    if (GUILayout.Button("Undock")) pilot.TryRun(AiPilotAction.Undock);
                    if (GUILayout.Button("Navigate Around Obstacle")) pilot.TryRun(AiPilotAction.Move,target);
                }
                using (new EditorGUI.DisabledScope(!pilot || pilot.State != AiPilotState.Running))
                    if (GUILayout.Button("Cancel Current Action")) pilot.Cancel();
            }
            if (pilot) EditorGUILayout.HelpBox(AiPilotGameView.Status(pilot),MessageType.Info);
        }
    }

    public sealed class AiPilotGameView : MonoBehaviour
    {
        private AiPilotDriver pilot;

        public static void Show(AiPilotDriver pilot)
        {
            if (!pilot.TryGetComponent<AiPilotGameView>(out var overlay))
                overlay = pilot.gameObject.AddComponent<AiPilotGameView>();
            overlay.pilot = pilot;
        }

        internal static string Status(AiPilotDriver pilot) =>
            $"{pilot.Team}  •  {pilot.State}  •  {pilot.Action}\n" +
            $"Target {pilot.Target:F2}   Distance {pilot.Distance:F2}\n" +
            $"Time {pilot.Elapsed:F2}s   Retries {pilot.Retries}   Plans {pilot.PlanCount}" +
            (pilot.FailureReason == null ? "" : "\n" + pilot.FailureReason);

        private void OnGUI()
        {
            if (!pilot || Camera.main == null) return;
            GUI.Box(new Rect(18,76,330,92),"");
            GUI.Label(new Rect(30,83,310,78),"Enemy AI Pilot\n" + Status(pilot));
            if (pilot.State != AiPilotState.Running || pilot.Path.Count == 0) return;
            var camera = Camera.main;
            var previous = ToGui(camera,pilot.transform.position);
            var oldColor = GUI.color;
            GUI.color = new Color(1,.8f,.25f,.8f);
            foreach (var point in pilot.Path)
            {
                var next = ToGui(camera,point);
                Line(previous,next);
                previous = next;
            }
            GUI.color = oldColor;
        }

        private static Vector2 ToGui(Camera camera,Vector2 world)
        {
            Vector3 screen = camera.WorldToScreenPoint(world);
            return new Vector2(screen.x,Screen.height - screen.y);
        }

        private static void Line(Vector2 from,Vector2 to)
        {
            Matrix4x4 matrix = GUI.matrix;
            Vector2 delta = to - from;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y,delta.x) * Mathf.Rad2Deg,from);
            GUI.DrawTexture(new Rect(from.x,from.y,delta.magnitude,2),Texture2D.whiteTexture);
            GUI.matrix = matrix;
        }
    }
}
#endif
