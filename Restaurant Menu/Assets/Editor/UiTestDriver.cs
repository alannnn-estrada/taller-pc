using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Editor-only helper for checking the UI in play mode with real pointer input: it queues mouse events on the
/// Input System, so clicks travel through the EventSystem exactly like touches would.
/// Steps: "tap:Parent/Name", "drag:x0,y0,x1,y1", "wait:seconds".
/// </summary>
public static class UiTestDriver
{
    public static string Log = "";

    /// <summary>Runs the steps as a coroutine on any scene MonoBehaviour.</summary>
    public static void Run(MonoBehaviour runner, params string[] steps)
    {
        Log = "";
        runner.StartCoroutine(Play(steps));
    }

    static IEnumerator Play(IEnumerable<string> steps)
    {
        foreach (var step in steps)
        {
            var parts = step.Split(new[] { ':' }, 2);
            switch (parts[0])
            {
                case "wait":
                    yield return new WaitForSecondsRealtime(float.Parse(parts[1]));
                    break;
                case "tap":
                    var target = Find(parts[1]);
                    if (target == null) { Log += $"MISSING {parts[1]}; "; break; }
                    var rt = (RectTransform)target.transform;
                    var pos = (Vector2)rt.TransformPoint(rt.rect.center);
                    yield return Press(pos, pos);
                    Log += $"tapped {parts[1]} at {pos}; ";
                    yield return new WaitForSecondsRealtime(0.45f);
                    break;
                case "drag":
                    var n = parts[1].Split(',').Select(float.Parse).ToArray();
                    yield return Press(new Vector2(n[0], n[1]), new Vector2(n[2], n[3]));
                    Log += "dragged; ";
                    yield return new WaitForSecondsRealtime(0.3f);
                    break;
            }
        }
        Log += "DONE";
    }

    static Selectable Find(string path)
    {
        string leaf = path.Substring(path.LastIndexOf('/') + 1);
        foreach (var s in Selectable.allSelectablesArray)
        {
            if (s.name != leaf || !s.gameObject.activeInHierarchy || !s.interactable) continue;
            var full = Path(s.transform);
            if (full.EndsWith(path)) return s;
        }
        return null;
    }

    static string Path(Transform t)
    {
        var names = new List<string>();
        for (; t != null; t = t.parent) names.Add(t.name);
        names.Reverse();
        return string.Join("/", names);
    }

    static IEnumerator Press(Vector2 from, Vector2 to)
    {
        var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = from });
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = from }.WithButton(MouseButton.Left));
        yield return null;
        const int steps = 8;
        for (int i = 1; i <= steps; i++)
        {
            var p = Vector2.Lerp(from, to, i / (float)steps);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = p, delta = (to - from) / steps }.WithButton(MouseButton.Left));
            yield return null;
        }
        InputSystem.QueueStateEvent(mouse, new MouseState { position = to });
        yield return null;
    }
}
