// Browser side of SpeechJudge.Web.cs: Microsoft's Speech SDK for JavaScript with pronunciation assessment.
// The Azure key never comes to the browser: the page asks its own server (api/token) for a 10-minute token.
var SpeechBridgeLib = {
  $SB: {
    sdkUrl: 'https://cdn.jsdelivr.net/npm/microsoft-cognitiveservices-speech-sdk@1.53.0/distrib/browser/microsoft.cognitiveservices.speech.sdk.bundle-min.js',
    tokenUrl: 'api/token',
    lang: 'en-US',
    sdk: null,
    token: null,
    tokenAt: 0,
    rec: null,

    loadSdk: function () {
      if (!SB.sdk) SB.sdk = new Promise(function (resolve, reject) {
        if (window.SpeechSDK) { resolve(window.SpeechSDK); return; }
        var s = document.createElement('script');
        s.src = SB.sdkUrl;
        s.onload = function () { resolve(window.SpeechSDK); };
        s.onerror = function () { SB.sdk = null; reject(new Error('Could not load the speech library')); };
        document.head.appendChild(s);
      });
      return SB.sdk;
    },

    getToken: function () {
      // Tokens last 10 minutes: get a fresh one after 8.
      if (SB.token && Date.now() - SB.tokenAt < 8 * 60 * 1000) return Promise.resolve(SB.token);
      return fetch(SB.tokenUrl, { cache: 'no-store' }).then(function (r) {
        if (!r.ok) throw new Error('Speech token service answered ' + r.status);
        return r.json();
      }).then(function (t) {
        SB.token = t;
        SB.tokenAt = Date.now();
        if (SB.rec) SB.rec.authorizationToken = t.token;
        return t;
      });
    },

    recognizer: function () {
      return SB.loadSdk().then(function (S) {
        return SB.getToken().then(function (t) {
          if (SB.rec) return SB.rec;
          var cfg = S.SpeechConfig.fromAuthorizationToken(t.token, t.region);
          cfg.speechRecognitionLanguage = SB.lang;
          // Keep listening while the animal approaches (the game decides when time is up),
          // and let a short pause end an attempt so a wrong try gets its buzz quickly.
          cfg.setProperty(S.PropertyId.SpeechServiceConnection_InitialSilenceTimeoutMs, '10000');
          cfg.setProperty(S.PropertyId.Speech_SegmentationSilenceTimeoutMs, '500');
          SB.rec = new S.SpeechRecognizer(cfg, S.AudioConfig.fromDefaultMicrophoneInput());
          try { S.Connection.fromRecognizer(SB.rec).openConnection(); } catch (e) { }
          return SB.rec;
        });
      });
    },

    drop: function () {
      if (SB.rec) { try { SB.rec.close(); } catch (e) { } }
      SB.rec = null;
    },

    toPtr: function (s) {
      s = s || '';
      var n = lengthBytesUTF8(s) + 1;
      var p = _malloc(n);
      stringToUTF8(s, p, n);
      return p;
    },

    reply: function (cb, id, reason, text, json, error) {
      var a = [SB.toPtr(reason), SB.toPtr(text), SB.toPtr(json), SB.toPtr(error)];
      try { {{{ makeDynCall('viiiii', 'cb') }}}(id, a[0], a[1], a[2], a[3]); }
      finally { for (var i = 0; i < a.length; i++) _free(a[i]); }
    }
  },

  SpeechBridge_Init: function (langPtr) {
    SB.lang = UTF8ToString(langPtr) || 'en-US';
    // Ask for the microphone now, at the start, rather than when the first animal arrives.
    if (navigator.mediaDevices && navigator.mediaDevices.getUserMedia)
      navigator.mediaDevices.getUserMedia({ audio: true })
        .then(function (s) { s.getTracks().forEach(function (t) { t.stop(); }); })
        .catch(function (e) { console.warn('Microphone not allowed:', e); });
    SB.recognizer().catch(function (e) { console.warn('Speech warm-up failed:', e); });
  },

  SpeechBridge_Judge: function (id, wordPtr, cb) {
    var word = UTF8ToString(wordPtr);
    SB.recognizer().then(function (rec) {
      var S = window.SpeechSDK;
      var pa = new S.PronunciationAssessmentConfig(word, S.PronunciationAssessmentGradingSystem.HundredMark,
                                                   S.PronunciationAssessmentGranularity.Phoneme, true);
      pa.applyTo(rec);
      rec.recognizeOnceAsync(function (r) {
        if (r.reason === S.ResultReason.RecognizedSpeech) {
          SB.reply(cb, id, 'ok', r.text, r.properties.getProperty(S.PropertyId.SpeechServiceResponse_JsonResult), '');
        } else if (r.reason === S.ResultReason.Canceled) {
          var c = S.CancellationDetails.fromResult(r);
          SB.drop(); // start fresh next time (e.g. after an expired token or a dropped connection)
          SB.reply(cb, id, 'error', '', '', c.errorDetails || 'Speech was cancelled');
        } else {
          SB.reply(cb, id, 'nomatch', '', '', '');
        }
      }, function (err) {
        SB.drop();
        SB.reply(cb, id, 'error', '', '', String(err));
      });
    }).catch(function (e) {
      SB.reply(cb, id, 'error', '', '', String((e && e.message) || e));
    });
  },

  SpeechBridge_Stop: function () {
    SB.drop();
  }
};

autoAddDeps(SpeechBridgeLib, '$SB');
mergeInto(LibraryManager.library, SpeechBridgeLib);
