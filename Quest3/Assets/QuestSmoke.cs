#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEditor;
using Nemesis.Boxing;
using TouchPad = UnityEngine.XR.OpenXR.Features.Interactions.MetaQuestTouchPlusControllerProfile.QuestTouchPlusController;

// Batch-only simulated devices. This does not replace the physical headset test.
public sealed class QuestSmoke : MonoBehaviour
{
    public static void Run()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Phase6_NemesisArena.unity");
        EditorApplication.delayCall += EditorApplication.EnterPlaymode;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (System.Environment.GetCommandLineArgs().Contains("QuestSmoke.Run"))
            new GameObject("Quest test").AddComponent<QuestSmoke>();
    }

    float elapsed;
    void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        if (elapsed > 25) EditorApplication.Exit(2);
    }
    static void Check(bool condition,string label)
    {
        if (!condition) { Debug.LogError("QUEST FAIL " + label); EditorApplication.Exit(1); }
        else Debug.Log("QUEST OK " + label);
    }
    static void Set<T>(InputControl<T> control, T value) where T : struct
    {
        using (StateEvent.From(control.device, out var ev))
        {
            control.WriteValueIntoEvent(value, ev);
            InputSystem.QueueEvent(ev);
        }
    }

    IEnumerator Start()
    {
        yield return null;
        var match = Object.FindAnyObjectByType<MatchManager>();
        var hmd = InputSystem.AddDevice<XRHMD>();
        InputSystem.RegisterLayout<TouchPad>();
        var left = InputSystem.AddDevice<TouchPad>();
        var right = InputSystem.AddDevice<TouchPad>();
        InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);
        InputSystem.SetDeviceUsage(right,CommonUsages.RightHand);
        yield return null;
        Set(hmd.isTracked,1f); yield return null;
        Set(hmd.trackingState,3); yield return null;
        Set(hmd.centerEyeRotation,Quaternion.identity); yield return null;
        Set(hmd.centerEyePosition,new Vector3(.05f,1.45f,.02f)); yield return null;
        foreach (var hand in new[]{left,right})
        {
            Set(hand.isTracked,1f); yield return null;
            Set(hand.deviceRotation,Quaternion.identity); yield return null;
            Set(hand.devicePosition,new Vector3(.1f,1.3f,.2f)); yield return null;
        }
        Debug.Log($"DEVICES {hmd.isTracked.ReadValue()} {hmd.centerEyeRotation.ReadValue()} {left.isTracked.ReadValue()} {right.isTracked.ReadValue()}");
        yield return new WaitForSecondsRealtime(.3f);
        Check(match.cameraController.IsFpp && !match.cameraController.enabled && GameObject.Find("Left glove") && GameObject.Find("Right glove"),"FPP and tracked gloves");
        Check(!QuestRing.UseServer && !match.aiClient.autoConnect && GameObject.Find("Instructions"), "offline title");
        float before = Camera.main.transform.position.y;
        Check(Mathf.Abs(before-1.64f)<.02f,"initial title calibration");
        Set(hmd.centerEyePosition,new Vector3(.05f,1.56f,.02f)); yield return null;
        yield return null;
        Check(Mathf.Abs(Camera.main.transform.position.y-before-.11f)<.02f,"headset movement");
        Set(left.primaryButton,1f); yield return null;
        yield return null;
        Check(Mathf.Abs(Camera.main.transform.position.y-1.64f)<.02f,"X centers");
        Set(left.primaryButton,0f); yield return null;
        Set(right.primaryButton,1f); yield return null;
        yield return null; yield return null;
        Check(match.InIntro,"A starts");
        Set(right.primaryButton,0f); yield return null;
        yield return new WaitForSecondsRealtime(3f);
        Check(match.CombatActive && match.blueInput.inputEnabled,"round");
        Check(Mathf.Abs(Camera.main.transform.position.y-1.64f)<.02f,"height");
        Set(left.grip,1f); yield return null;
        yield return null;
        Check(match.blueInput.DefenseAction=="D_BLK_HI","guard");
        Set(right.thumbstick,Vector2.down); yield return null;
        yield return null;
        Check(match.blueInput.DefenseAction=="D_BLK_LO","low guard");
        Set(right.thumbstick,Vector2.zero); yield return null;
        Set(left.grip,0f); yield return null;
        Set(left.triggerPressed,1f); yield return null;
        yield return null;
        Check(match.blueInput.Peek=="A_JAB" || match.LastBlueAction=="A_JAB","trigger");
        Set(left.isTracked,0f); yield return null;
        yield return null;
        Check(Time.timeScale==0,"tracking loss pauses");
        Set(left.isTracked,1f); yield return null;
        Set(right.primaryButton,1f); yield return null;
        yield return null;
        Check(Time.timeScale>0,"resume");
        Set(right.primaryButton,0f); yield return null;
        Set(left.thumbstick,Vector2.up); yield return null;
        yield return null;
        Check(QuestRing.Move.y > .4f,"stick advances");
        Set(left.thumbstick,Vector2.zero); yield return null;
        yield return new WaitForSecondsRealtime(1.2f);
        Check(match.red.State.pos.x < 1.19f && !match.ServerUp, "local rival approaches");
        Set(right.devicePosition,new Vector3(.1f,1.3f,.55f)); yield return null;
        yield return null;
        Check(match.blueInput.Peek=="A_CRS" || match.LastBlueAction=="A_CRS","motion cross");
        Set(right.secondaryButton,1f); yield return null;
        yield return null;
        Check(Time.timeScale==0,"B pauses");
        Set(left.secondaryButton,1f); yield return null;
        yield return null;
        Check(Time.timeScale>0 && match.InIntro,"Y restarts");
        Debug.Log("QUEST PLAY PASS");
        EditorApplication.Exit(0);
    }
}
#endif
