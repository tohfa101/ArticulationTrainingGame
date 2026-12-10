#if UNITY_WEBGL && !UNITY_EDITOR
// Web builds: the browser listens with Microsoft's Speech SDK for JavaScript (Plugins/WebGL/SpeechBridge.jslib).
// The page gets a short-lived token from its own server (web/api/token), so no key is inside the game.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AOT;

public partial class SpeechJudge
{
    delegate void ResultCallback(int id, string reason, string text, string json, string error);

    [DllImport("__Internal")] static extern void SpeechBridge_Init(string language);
    [DllImport("__Internal")] static extern void SpeechBridge_Judge(int id, string word, ResultCallback callback);
    [DllImport("__Internal")] static extern void SpeechBridge_Stop();

    static readonly Dictionary<int, (TaskCompletionSource<Judgement> done, string word)> Pending =
        new Dictionary<int, (TaskCompletionSource<Judgement>, string)>();
    static int _nextId;
    bool _disposed;

    public bool IsListening => Pending.Count > 0;

    public SpeechJudge(SpeechSettings settings, string language)
    {
        SpeechBridge_Init(language); // loads the speech library and asks for the microphone
    }

    public Task<Judgement> Judge(string targetWord)
    {
        if (_disposed) return Task.FromResult(new Judgement { Error = "stopped" });
        int id = ++_nextId;
        var done = new TaskCompletionSource<Judgement>();
        Pending[id] = (done, targetWord);
        SpeechBridge_Judge(id, targetWord, OnResult);
        return done.Task;
    }

    [MonoPInvokeCallback(typeof(ResultCallback))]
    static void OnResult(int id, string reason, string text, string json, string error)
    {
        if (!Pending.TryGetValue(id, out var p)) return;
        Pending.Remove(id);
        Judgement j;
        if (reason == "ok")
        {
            j = Score(p.word, json);
            j.Heard = text;
            j.SaidSomething = !string.IsNullOrWhiteSpace(text);
        }
        else if (reason == "error") j = new Judgement { Error = string.IsNullOrEmpty(error) ? "speech error" : error };
        else j = new Judgement(); // silence or noise
        p.done.TrySetResult(j);
    }

    /// <summary>Stops the microphone until the next Judge (e.g. when the player is caught).</summary>
    public void StopListening()
    {
        SpeechBridge_Stop();
        foreach (var p in Pending.Values) p.done.TrySetResult(new Judgement { Error = "stopped" });
        Pending.Clear();
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        SpeechBridge_Stop();
        foreach (var p in Pending.Values) p.done.TrySetResult(new Judgement { Error = "stopped" });
        Pending.Clear();
    }
}
#endif
