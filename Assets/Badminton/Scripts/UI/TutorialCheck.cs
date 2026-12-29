#if BADMINTON_TUTORIAL_TEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Badminton.Battle
{
    public class TutorialCheck : MonoBehaviour
    {
        public static readonly bool Enabled = Environment.GetCommandLineArgs().Contains("-verifyTutorial");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Enabled) new GameObject("TutorialCheck").AddComponent<TutorialCheck>();
        }
        static string PathOf(GameObject obj)
        {
            return obj == null ? "-" : string.Join("/", obj.GetComponentsInParent<Transform>().Reverse().Select(t=>t.name));
        }
        static GameObject Hit(PointerEventData data, bool log)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            if (log) Debug.Log("[Check] " + data.position + " hit=" + string.Join(" | ", hits.Take(6).Select(h=>PathOf(h.gameObject))));
            return hits.Count == 0 ? null : hits[0].gameObject;
        }
        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            var m = FindObjectOfType<MatchController>();
            var ui = m.tutorialOverlay;
            var ball = m.shuttlecock;
            var gm = FindObjectOfType<BattleDebugPanel>();
            var swipe = typeof(SwipeInputController).GetMethod("DispatchSwipe", BindingFlags.NonPublic | BindingFlags.Instance);
            var until = Time.realtimeSinceStartup + 55;
            int clicks = 0, shots = 0;
            bool attempted = false;
            string state = null;
            ball.OnShuttleHitFloor += (outside, pos, side) => Debug.Log($"[Check] floor {side} {pos} out={outside}");
            while (Time.realtimeSinceStartup < until)
            {
                string current = $"state={m.CurrentPhase} modal={ui.IsModalOpen} pause={ball.IsTutorialPaused} input={m.swipeInput.InputEnabled} clock={Time.timeScale}";
                if (current != state) {state = current; Debug.Log("[Check] "+state);}
                if (ui.IsModalOpen)
                {
                    yield return new WaitForSecondsRealtime(0.85f);
                    var button = GameObject.Find("Orig_TutorialUI").GetComponentsInChildren<Button>().First(b=>b.name=="OkButton");
                    var rect = (RectTransform)button.transform;
                    var point = RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
                    var data = new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
                    Debug.Log($"[Check] {button.transform.parent.name} interactable={button.IsInteractable()} module={EventSystem.current.currentInputModule?.GetType().Name} screen={Screen.width}x{Screen.height}");
                    if (clicks == 1)
                    {
                        gm.toggleButton.onClick.Invoke();
                        if (Time.timeScale != 0f) break;
                        gm.toggleButton.onClick.Invoke();
                        Debug.Log($"[Check] GM closed during tutorial, clock={Time.timeScale}");
                    }
                    var target = Hit(data,true);
                    var handler = target ? ExecuteEvents.GetEventHandler<IPointerClickHandler>(target) : null;
                    Debug.Log("[Check] handler="+PathOf(handler));
                    if (handler != button.gameObject) break;
                    ExecuteEvents.ExecuteHierarchy(target,data,ExecuteEvents.pointerDownHandler);
                    yield return new WaitForSecondsRealtime(0.08f);
                    ExecuteEvents.Execute(handler,data,ExecuteEvents.pointerUpHandler);
                    if (ExecuteEvents.GetEventHandler<IPointerClickHandler>(Hit(data,false)) != handler) break;
                    ExecuteEvents.Execute(handler,data,ExecuteEvents.pointerClickHandler);
                    clicks++;
                    yield return new WaitForSecondsRealtime(0.15f);
                    if (ui.IsModalOpen || Time.timeScale==0f) { Debug.Log($"[Check] stalled modal={ui.IsModalOpen} clock={Time.timeScale}"); break; }
                }
                else if (ui.IsTutorialRunning && m.CurrentPhase==MatchPhase.Playing && ball.LastShooter==PlayerType.PlayerTwo)
                {
                    if (!attempted && m.swipeInput.InputEnabled && ball.IsGoingDown && ball.transform.position.z<0 && ball.transform.position.y<=3.2f &&
                        ShotZoneEvaluator.FindShotZone(m.playerOne.transform,ball.transform.position,m.config,false)==ShotZone.Up)
                    {
                        attempted=true;
                        var offset = clicks==2 ? (shots==2 ? -36f : 36f) : 0f;
                        var delta = new Vector2(offset, clicks==3 ? -245f : 245f);
                        var ray=new PointerEventData(EventSystem.current){position=new Vector2(Screen.width*.5f,Screen.height*.36f)};
                        Hit(ray,true);
                        swipe.Invoke(m.swipeInput,new object[]{delta,0.15f});
                        Debug.Log($"[Check] swipe {delta} shot={ball.LastShooter} target={ball.PredictedTargetPoint}");
                        if (ball.LastShooter==PlayerType.PlayerOne) shots++;
                    }
                }
                else if(!ui.IsTutorialRunning && SaveManager.Data.ftueBattleDone && m.CurrentPhase==MatchPhase.WaitingForServe)
                {
                    Debug.Log($"[Check] PASS clicks={clicks} shots={shots} stage={m.CurrentStage.stageNumber} server={m.CurrentServer}");
                    Application.Quit(0); yield break;
                }
                else attempted=false;
                yield return null;
            }
            Debug.LogError($"[Check] FAIL clicks={clicks} shots={shots} state={m.CurrentPhase}"); Application.Quit(1);
        }
    }
}
#endif
