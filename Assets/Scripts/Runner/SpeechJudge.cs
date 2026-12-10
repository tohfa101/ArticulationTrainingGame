using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Listens for one spoken attempt at a word and scores its pronunciation (0-100).
/// The listening part is in SpeechJudge.Native.cs (desktop, editor) and SpeechJudge.Web.cs (browser).
/// </summary>
public partial class SpeechJudge : IDisposable
{
    public struct Judgement
    {
        public float WordScore;     // 0-100 for the whole target word; 0 if it wasn't said
        public float WeakestSound;  // 0-100 for its worst single sound
        public bool SaidSomething;  // false when the attempt was only silence or noise
        public string Heard;        // what the recognizer heard (for the Console only)
        public string Error;        // set when the service couldn't be reached
    }

    // For each target word, use the BEST attempt in what was heard, so "rapit... rabbit" said in one
    // breath counts the good "rabbit". A target word that wasn't said scores 0.
    static Judgement Score(string target, string json)
    {
        var result = new Judgement();
        var tokens = target.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length == 0 || string.IsNullOrEmpty(json)) return result;

        var parsed = JsonUtility.FromJson<Detailed>(json);
        var words = new List<WordEntry>();
        if (parsed?.NBest != null && parsed.NBest.Length > 0 && parsed.NBest[0].Words != null)
            words.AddRange(parsed.NBest[0].Words);

        float wordTotal = 0, weakest = 100;
        foreach (var token in tokens)
        {
            float bestWord = 0, bestWeakest = 0;
            foreach (var w in words)
            {
                if (w.Word == null || w.Word.ToLowerInvariant() != token) continue;
                if (w.PronunciationAssessment.ErrorType == "Omission") continue;
                float ws = w.PronunciationAssessment.AccuracyScore;
                float weak = ws;
                if (w.Phonemes != null)
                    foreach (var p in w.Phonemes) weak = Mathf.Min(weak, p.PronunciationAssessment.AccuracyScore);
                if (ws + weak > bestWord + bestWeakest) { bestWord = ws; bestWeakest = weak; }
            }
            wordTotal += bestWord;
            weakest = Mathf.Min(weakest, bestWeakest);
        }
        result.WordScore = wordTotal / tokens.Length;
        result.WeakestSound = weakest;
        return result;
    }

    [Serializable] class Detailed { public NBest[] NBest; }
    [Serializable] class NBest { public WordEntry[] Words; }
    [Serializable] class WordEntry { public string Word; public Assessment PronunciationAssessment; public PhonemeEntry[] Phonemes; }
    [Serializable] class PhonemeEntry { public string Phoneme; public Assessment PronunciationAssessment; }
    [Serializable] class Assessment { public float AccuracyScore; public string ErrorType; }

}
