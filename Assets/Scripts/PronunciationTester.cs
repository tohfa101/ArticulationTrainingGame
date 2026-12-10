#if UNITY_EDITOR || !UNITY_WEBGL
// Desktop and editor only (uses the Azure Speech SDK for C#). The web game uses SpeechJudge.Web.cs.
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.CognitiveServices.Speech.PronunciationAssessment;
using UnityEngine;

/// <summary>
/// First test of pronunciation scoring: shows a target word, records one
/// utterance from the default microphone, and shows Azure's scores for the
/// word and for each sound (phoneme) in it.
/// </summary>
public class PronunciationTester : MonoBehaviour
{
    [Tooltip("Words to practise. Edit in the Inspector.")]
    public List<string> targetWords = new List<string>
    {
        "rabbit", "sun", "ship", "thumb", "lion", "yellow", "rocket", "zebra"
    };

    [Tooltip("Speech language, e.g. en-US or en-GB.")]
    public string language = "en-US";

    int _index;
    bool _listening;
    string _status = "Press Speak, then say the word.";
    PronunciationAssessmentResult _scores;
    List<WordDetail> _words = new List<WordDetail>();
    SpeechSettings _settings;
    Vector2 _scroll;

    void Awake()
    {
        _settings = SpeechSettings.Load();
        if (!_settings.IsValid)
            _status = "No Azure key yet. Put your key and region in:\n" + SpeechSettings.ConfigPath;
    }

    async void Speak()
    {
        if (_listening || !_settings.IsValid) return;
        _listening = true;
        _scores = null;
        _words.Clear();
        _status = "Listening... say: " + targetWords[_index];

        try
        {
            var speechConfig = SpeechConfig.FromSubscription(_settings.key, _settings.region);
            speechConfig.SpeechRecognitionLanguage = language;

            var paConfig = new PronunciationAssessmentConfig(
                targetWords[_index],
                GradingSystem.HundredMark,
                Granularity.Phoneme,
                enableMiscue: true);

            using var audioConfig = AudioConfig.FromDefaultMicrophoneInput();
            using var recognizer = new SpeechRecognizer(speechConfig, audioConfig);
            paConfig.ApplyTo(recognizer);

            var result = await recognizer.RecognizeOnceAsync();

            if (result.Reason == ResultReason.RecognizedSpeech)
            {
                _scores = PronunciationAssessmentResult.FromResult(result);
                var json = result.Properties.GetProperty(PropertyId.SpeechServiceResponse_JsonResult);
                _words = ParseWords(json);
                _status = "Heard: \"" + result.Text + "\"";
            }
            else if (result.Reason == ResultReason.NoMatch)
            {
                _status = "Didn't catch that. Try again a bit louder.";
            }
            else if (result.Reason == ResultReason.Canceled)
            {
                var c = CancellationDetails.FromResult(result);
                _status = "Cancelled: " + c.Reason + "\n" + c.ErrorDetails;
            }
        }
        catch (Exception e)
        {
            _status = "Error: " + e.Message;
            Debug.LogException(e);
        }
        finally
        {
            _listening = false;
        }
    }

    void OnGUI()
    {
        GUI.skin.label.fontSize = 22;
        GUI.skin.button.fontSize = 22;
        GUILayout.BeginArea(new Rect(20, 20, Screen.width - 40, Screen.height - 40));

        var big = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold };
        GUILayout.Label("Say this word:");
        GUILayout.Label(targetWords[_index], big);

        GUILayout.BeginHorizontal();
        GUI.enabled = !_listening;
        if (GUILayout.Button("< Prev", GUILayout.Width(140), GUILayout.Height(50)))
            Step(-1);
        GUI.enabled = !_listening && _settings.IsValid;
        if (GUILayout.Button(_listening ? "Listening..." : "Speak", GUILayout.Width(220), GUILayout.Height(50)))
            Speak();
        GUI.enabled = !_listening;
        if (GUILayout.Button("Next >", GUILayout.Width(140), GUILayout.Height(50)))
            Step(1);
        GUI.enabled = true;
        GUILayout.EndHorizontal();

        GUILayout.Space(10);
        GUILayout.Label(_status);

        if (_scores != null)
        {
            GUILayout.Space(10);
            GUILayout.Label($"Overall: {_scores.PronunciationScore:0}   Accuracy: {_scores.AccuracyScore:0}   " +
                            $"Fluency: {_scores.FluencyScore:0}   Completeness: {_scores.CompletenessScore:0}");

            _scroll = GUILayout.BeginScrollView(_scroll);
            foreach (var w in _words)
            {
                var a = w.PronunciationAssessment;
                GUILayout.Label($"{w.Word}: {a.AccuracyScore:0}  ({a.ErrorType})");
                if (w.Phonemes == null) continue;
                var sb = new StringBuilder("   sounds: ");
                foreach (var p in w.Phonemes)
                    sb.Append($"/{p.Phoneme}/ {p.PronunciationAssessment.AccuracyScore:0}   ");
                GUILayout.Label(sb.ToString());
            }
            GUILayout.EndScrollView();
        }

        GUILayout.EndArea();
    }

    void Step(int d)
    {
        _index = (_index + d + targetWords.Count) % targetWords.Count;
        _scores = null;
        _words.Clear();
        _status = _settings.IsValid ? "Press Speak, then say the word." : _status;
    }

    // ---- JSON shapes of the detailed result (NBest[0].Words[].Phonemes[]) ----

    [Serializable] class DetailedResult { public NBest[] NBest; }
    [Serializable] class NBest { public WordDetail[] Words; }
    [Serializable] public class WordDetail
    {
        public string Word;
        public Assessment PronunciationAssessment;
        public PhonemeDetail[] Phonemes;
    }
    [Serializable] public class PhonemeDetail
    {
        public string Phoneme;
        public Assessment PronunciationAssessment;
    }
    [Serializable] public class Assessment
    {
        public float AccuracyScore;
        public string ErrorType;
    }

    static List<WordDetail> ParseWords(string json)
    {
        var list = new List<WordDetail>();
        if (string.IsNullOrEmpty(json)) return list;
        var r = JsonUtility.FromJson<DetailedResult>(json);
        if (r?.NBest != null && r.NBest.Length > 0 && r.NBest[0].Words != null)
            list.AddRange(r.NBest[0].Words);
        return list;
    }
}
#endif
