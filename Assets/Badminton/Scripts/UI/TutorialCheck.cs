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
        // In a -verifyTutorial build the save is in memory only. Use the same
        // isolation to check actual stage transitions, home and gameplay cameras.
        IEnumerator CheckArenas(MatchController match)
        {
            var save = SaveManager.Data;
            save.ftueBattleDone = save.ftueUpgradeDone = true;
            save.totalMatchesPlayed = 2;
            save.musicMuted = save.soundMuted = true;
            match.audioManager?.UpdateMute();
            var camera = match.cameraController;
            var cam = camera.GetComponent<Camera>();
            bool motion = Environment.GetCommandLineArgs().Contains("-verifyArenaMotion");
            bool sweep = Environment.GetCommandLineArgs().Contains("-verifyArenaSweep");
            bool inspect = Environment.GetCommandLineArgs().Contains("-verifyVenue3D");
            var folder = System.IO.Directory.CreateDirectory(
                Screen.width > Screen.height ? "Logs/ArenaCheck/Landscape" : "Logs/ArenaCheck").FullName;
            void Capture(int number, string view)
            {
                // A hidden Windows player may skip presentation, so never depend
                // on its swap chain. Render the game camera (no overlay UI) to an RT.
                if (inspect)
                {
                    var active = match.arenas[number - 1].GetComponent<YMArenaSky>();
                    var sky = cam.GetComponent<Skybox>();
                    bool outdoor = number != 5 && number != 10;
                    if (!active || !active.isActiveAndEnabled || (bool)active.picture != outdoor ||
                        cam.clearFlags != (outdoor ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor) ||
                        (outdoor ? !sky || !sky.enabled || sky.material != active.picture : sky && sky.enabled))
                    {
                        Application.Quit(1);
                        throw new InvalidOperationException($"[ArenaCheck] Incorrect camera sky {number}/{view}");
                    }
                }
                var previous = RenderTexture.active;
                var oldTarget = cam.targetTexture;
                var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24, RenderTextureFormat.ARGB32,
                    RenderTextureReadWrite.Default, 4);
                var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                try
                {
                    cam.targetTexture = target;
                    cam.Render();
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    if (image.GetPixelBilinear(.5f,.15f) == image.GetPixelBilinear(.5f,.85f)
                        && image.GetPixelBilinear(.2f,.66f) == image.GetPixelBilinear(.5f,.15f))
                    {
                        Application.Quit(1);
                        throw new InvalidOperationException($"Empty capture: {number} {view}");
                    }
                    var png = image.EncodeToPNG();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, $"YM_{number:00}_{view}.png"), png);
                }
                finally
                {
                    cam.targetTexture = oldTarget;
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(target);
                    Destroy(image);
                }
            }
            bool IsActive(int i) => match.CurrentArenaIndex == i && match.arenas[i].activeInHierarchy
                && match.arenas.Count(a => a && a.activeInHierarchy) == 1;
            var stages = new[] { 1, 6, 11, 16, 21, 26, 31, 36, 41, 5, 46 };
            for (int i = 0; i < stages.Length; i++)
            {
                save.currentStage = stages[i];
                match.EnterHomeMenu();
                yield return null;
                yield return null;
                if (!IsActive(i)) { Debug.LogError("[ArenaCheck] Home " + i); Application.Quit(1); yield break; }
                Capture(i + 1, "Home");
                match.StartStageMatch(stages[i]);
                yield return null;
                yield return null;
                if (!IsActive(i) || !match.arenas[i].name.Equals($"YM_Scene_{i + 1:00}"))
                {
                    Debug.LogError("[ArenaCheck] Match " + i);
                    Application.Quit(1);
                    yield break;
                }
                Capture(i + 1, "Match");
                Debug.Log($"[ArenaCheck] {match.CurrentStage.stageTitle} => {match.arenas[i].name} {cam.transform.position}");
                // Exercise limits of the moving camera, without adjusting live framing.
                camera.enabled = false;
                if (inspect)
                {
                    // These oblique inspection views are only in the test build.
                    // They reveal missing sides and false flat backgrounds.
                    var scene = match.arenas[i].transform.Find("Venue3D");
                    if (!scene || scene.childCount < 4 || !scene.gameObject.activeInHierarchy)
                    {
                        Debug.LogError("[ArenaCheck] Missing geometry " + i);
                        Application.Quit(1);
                        yield break;
                    }
                    var pose = cam.transform.position;
                    var rotation = cam.transform.rotation;
                    var fov = cam.fieldOfView;
                    cam.fieldOfView = cam.aspect >= 1 ? 56 : 70;
                    foreach (int side in new[] { -1, 1 })
                    {
                        cam.transform.position = new Vector3(3.16f * side, 2.33f, 3.51f);
                        cam.transform.LookAt(new Vector3(0, 2.55f, 11.67f));
                        Capture(i + 1, side < 0 ? "InspectLeft" : "InspectRight");
                    }
                    cam.transform.position = new Vector3(-3.22f, 5.86f, -3.69f);
                    cam.transform.LookAt(new Vector3(.08f, 1.4f, 8.8f));
                    Capture(i + 1, "Overview");

                    // Unlike the fixed corner stress views, move the actual player
                    // and shuttle, then let the gameplay camera frame its targets.
                    // Exercise the two pitch endpoints without waiting on damping.
                    var player = match.playerOne.transform;
                    var shuttle = match.shuttlecock.transform;
                    var oldPlayer = player.position;
                    var oldShuttle = shuttle.position;
                    var pitch = camera.initialPitch;
                    var bounds = match.config.GetCourtBounds(PlayerType.PlayerOne);
                    try
                    {
                        foreach (int side in new[] { -1, 1 })
                        {
                            var at = new Vector3(side * (bounds.extents.x + .45f), 0, bounds.min.z - .45f);
                            player.position = at;
                            shuttle.position = new Vector3(at.x, side < 0 ? camera.rotateMaxHeight : 1.6f, -.52f);
                            camera.initialPitch = side < 0 ? camera.highLobTargetPitch : pitch;
                            camera.SetGameplayView();
                            var feet = cam.WorldToViewportPoint(at);
                            var head = cam.WorldToViewportPoint(at + Vector3.up * 1.78f);
                            if (feet.z <= 0 || head.z <= 0 || feet.x < .05f || feet.x > .95f ||
                                head.x < .05f || head.x > .95f || feet.y < .02f || head.y > .98f)
                            {
                                Application.Quit(1);
                                throw new InvalidOperationException($"[ArenaCheck] Player not in frame: {i+1} {side} {feet} {head}");
                            }
                            Debug.Log($"[ArenaCheck] follow {i+1:00} side={side} camera={cam.transform.position} feet={feet} head={head}");
                            Capture(i + 1, side < 0 ? "FollowLeft" : "FollowRight");
                        }
                    }
                    finally
                    {
                        camera.initialPitch = pitch;
                        player.position = oldPlayer;
                        shuttle.position = oldShuttle;
                        camera.SetGameplayView();
                    }
                    cam.fieldOfView = fov;
                    cam.transform.SetPositionAndRotation(pose, rotation);
                }
                if (sweep)
                {
                    // Repeat the same lateral move at fixed height and pitch. Large
                    // steps reveal layers sliding apart that subpixel tests miss.
                    var pose = cam.transform.position;
                    var rotation = cam.transform.rotation;
                    Debug.Log($"[ArenaCheck] sweep {i + 1:00} fov={cam.fieldOfView} aspect={cam.aspect} vsync={QualitySettings.vSyncCount}");
                    for (int frame = 0; frame <= 8; ++frame)
                    {
                        cam.transform.SetPositionAndRotation(new Vector3((frame - 4) * .6f, 5.3f, -11.8f),
                            Quaternion.Euler(20, 0, 0));
                        Capture(i + 1, "Sweep" + frame);
                    }
                    // Stress the nearest visible floor and highest visible wall
                    // at the back of the player's allowed movement range.
                    var court = match.config.GetCourtBounds(PlayerType.PlayerOne);
                    float distance = camera.maxDistance;
                    float height = (2f * camera.screenY - 1f) * distance * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f);
                    foreach (int side in new[] { -1, 1 })
                    {
                        var tilt = Quaternion.Euler(side < 0 ? camera.highLobTargetPitch : camera.initialPitch, 0, 0);
                        var corner = new Vector3(side * 3.5f, 0, court.min.z - .5f);
                        cam.transform.SetPositionAndRotation(corner + tilt * new Vector3(0, height, -distance), tilt);
                        Capture(i + 1, side < 0 ? "CornerLob" : "Corner");
                    }
                    cam.transform.SetPositionAndRotation(pose, rotation);
                }
                if (motion)
                {
                    // Subpixel motion over an otherwise identical frame exposes
                    // z-fighting at the floor join, seating and court markings.
                    var pose = cam.transform.position;
                    for (int frame = 0; frame < 5; ++frame)
                    {
                        cam.transform.position = pose + Vector3.right * (.002f * frame);
                        Capture(i + 1, "Pan" + frame);
                    }
                }
                cam.transform.SetPositionAndRotation(new Vector3(2.4f, 5.82f, -14f), Quaternion.Euler(20, 0, 0));
                yield return null;
                yield return null;
                Capture(i + 1, "Wide");
                cam.transform.SetPositionAndRotation(new Vector3(-2, 3.9f, -12f), Quaternion.Euler(8, 0, 0));
                yield return null;
                yield return null;
                Capture(i + 1, "Lob");
                camera.enabled = true;
            }
            Debug.Log("[ArenaCheck] PASS 11 home and match transitions");
            Application.Quit(0);
        }

        IEnumerator Start()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            var m = FindObjectOfType<MatchController>();
            if (Environment.GetCommandLineArgs().Contains("-verifyArenas"))
            {
                yield return CheckArenas(m);
                yield break;
            }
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
