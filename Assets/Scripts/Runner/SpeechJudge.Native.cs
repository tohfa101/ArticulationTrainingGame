#if UNITY_EDITOR || !UNITY_WEBGL
// Desktop and the Unity editor: Azure Speech SDK for C#.
// (Web builds use SpeechJudge.Web.cs instead.)
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.CognitiveServices.Speech.PronunciationAssessment;
using UnityEngine;

/// <summary>
/// Listens for one spoken attempt at a word and scores its pronunciation (0-100).
/// Keeps one recognizer and connection open so each attempt starts quickly.
/// </summary>
public partial class SpeechJudge
{
    readonly SpeechRecognizer _recognizer;
    readonly AudioConfig _audio;
    readonly Connection _connection;
    readonly SemaphoreSlim _lock = new SemaphoreSlim(1, 1);
    readonly object _gate = new object();
    bool _disposeRequested, _disposed;

    public bool IsListening { get; private set; }

    /// <param name="audio">Leave null for the default microphone (a WAV file input is handy for testing).</param>
    public SpeechJudge(SpeechSettings settings, string language, AudioConfig audio = null)
    {
        var config = SpeechConfig.FromSubscription(settings.key, settings.region);
        config.SpeechRecognitionLanguage = language;
        // Keep listening while the animal approaches (the game decides when time is up).
        config.SetProperty(PropertyId.SpeechServiceConnection_InitialSilenceTimeoutMs, "10000");
        // A short pause ends an attempt, so a wrong try gets its buzz quickly and the player can try again.
        // Not too short, or a slowly spoken word gets cut in half.
        config.SetProperty(PropertyId.Speech_SegmentationSilenceTimeoutMs, "500");

        _audio = audio ?? AudioConfig.FromDefaultMicrophoneInput();
        _recognizer = new SpeechRecognizer(config, _audio);
        _connection = Connection.FromRecognizer(_recognizer);
        _connection.Open(false); // warm up the connection for single-word turns
    }

    public async Task<Judgement> Judge(string targetWord)
    {
        // ConfigureAwait(false): carry on off Unity's main thread, so an attempt can still finish and
        // clean up after Play mode has stopped.
        await _lock.WaitAsync().ConfigureAwait(false);
        lock (_gate)
        {
            if (_disposeRequested)
            {
                _lock.Release();
                return new Judgement { Error = "stopped" };
            }
            IsListening = true;
        }
        try
        {
            var pa = new PronunciationAssessmentConfig(
                targetWord, GradingSystem.HundredMark, Granularity.Phoneme, enableMiscue: true);
            pa.ApplyTo(_recognizer);

            var result = await _recognizer.RecognizeOnceAsync().ConfigureAwait(false);

            switch (result.Reason)
            {
                case ResultReason.RecognizedSpeech:
                    var json = result.Properties.GetProperty(PropertyId.SpeechServiceResponse_JsonResult);
                    var j = Score(targetWord, json);
                    j.Heard = result.Text;
                    j.SaidSomething = !string.IsNullOrWhiteSpace(result.Text);
                    return j;
                case ResultReason.Canceled:
                    var c = CancellationDetails.FromResult(result);
                    return new Judgement { Error = c.Reason + ": " + c.ErrorDetails };
                default: // NoMatch: silence or noise
                    return new Judgement();
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            return new Judgement { Error = e.Message };
        }
        finally
        {
            bool disposeNow;
            lock (_gate)
            {
                IsListening = false;
                disposeNow = _disposeRequested;
            }
            if (disposeNow) DisposeNow(); // Dispose() was called while we were listening
            _lock.Release();
        }
    }

    /// <summary>Nothing to do here: each attempt already ends on its own after a pause.</summary>
    public void StopListening() { }

    /// <summary>Safe to call at any time: if a word is still being listened for, cleanup waits until that attempt ends.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _disposeRequested = true;
            if (IsListening) return;
        }
        DisposeNow();
    }

    void DisposeNow()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
        }
        _connection?.Dispose();
        _recognizer?.Dispose();
        _audio?.Dispose();
    }
}
#endif
