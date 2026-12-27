using UnityEngine;

namespace Badminton.Battle
{
    /// <summary>
    /// Holds direct Unity prefab references to the 7 authentic original Battle & Tutorial UI prefabs
    /// (stored cleanly under Assets/Badminton/Prefabs/UI/Battle/ and Prefabs/Gameplay/).
    /// Loaded via Resources.Load&lt;OriginalBattleUIRegistry&gt;("OriginalBattleUIRegistry") so both
    /// Unity Editor and Douyin/WebGL builds automatically bundle and resolve them with zero scene edits.
    /// </summary>
    [CreateAssetMenu(fileName = "OriginalBattleUIRegistry", menuName = "Badminton/Original Battle UI Registry")]
    public class OriginalBattleUIRegistry : ScriptableObject
    {
        [Header("In-Battle HUD & Animation Prefabs (Original)")]
        public GameObject gameCanvasPrefab;
        public GameObject scoreScreenPrefab;
        public GameObject serveCanvasPrefab;
        public GameObject messageScreenPrefab;
        public GameObject feedbackMessagePrefab;

        [Header("Tutorial UI & Gesture Animation Prefabs (Original)")]
        public GameObject swipeTutoScreenPrefab;
        public GameObject tutorialUIPrefab;

        private static OriginalBattleUIRegistry _cached;

        public static OriginalBattleUIRegistry Load()
        {
            if (_cached != null) return _cached;
            _cached = Resources.Load<OriginalBattleUIRegistry>("OriginalBattleUIRegistry");
            if (_cached == null)
            {
                _cached = CreateInstance<OriginalBattleUIRegistry>();
            }
            _cached.EnsureEditorFallbackLoaded();
            return _cached;
        }

        public void EnsureEditorFallbackLoaded()
        {
#if UNITY_EDITOR
            if (gameCanvasPrefab == null)
                gameCanvasPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/GameCanvas.prefab");
            if (scoreScreenPrefab == null)
                scoreScreenPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/ScoreScreen.prefab");
            if (serveCanvasPrefab == null)
                serveCanvasPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/ServeCanvas.prefab");
            if (messageScreenPrefab == null)
                messageScreenPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/MessageScreen.prefab");
            if (feedbackMessagePrefab == null)
                feedbackMessagePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/Gameplay/FeedbackMessage.prefab");
            if (swipeTutoScreenPrefab == null)
                swipeTutoScreenPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/SwipeTutoScreen.prefab");
            if (tutorialUIPrefab == null)
                tutorialUIPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Badminton/Prefabs/UI/Battle/TutorialUI.prefab");
#endif
        }
    }
}
