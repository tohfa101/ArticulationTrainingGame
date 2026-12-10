// Browser side of SpeechJudge.Web.cs: Microsoft's Speech SDK for JavaScript with pronunciation assessment.
// The Azure key never comes to the browser: the page asks its own server (api/token) for a 10-minute token.
//
// While an animal approaches, the microphone listens continuously for its name, so a second or third try is
// heard straight away. Each try the player says is handed to the game as one result.
var SpeechBridgeLib = {
  $SB: {
    sdkUrl: 'https://cdn.jsdelivr.net/npm/microsoft-cognitiveservices-speech-sdk@1.53.0/distrib/browser/microsoft.cognitiveservices.speech.sdk.bundle-min.js',
    tokenUrl: 'api/token',
    lang: 'en-US',
    sdk: null,
    token: null,
    tokenAt: 0,
    mic: null,       // the raw microphone stream
    session: null,   // { word, rec, queue: [], ready: Promise }
    pending: null,   // { id, cb }: the game is waiting for the next try
    idleTimer: 0,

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
        return t;
      });
    },

    // The browser normally cleans up microphone sound for calls (echo cancelling, noise removal, volume
    // levelling). That smears the sounds of a word and lowers pronunciation scores, so ask for the raw sound.
    getMic: function () {
      if (SB.mic && SB.mic.getAudioTracks().some(function (t) { return t.readyState === 'live'; }))
        return Promise.resolve(SB.mic);
      return navigator.mediaDevices.getUserMedia({
        audio: { echoCancellation: false, noiseSuppression: false, autoGainControl: false, channelCount: 1 }
      }).then(function (s) { SB.mic = s; return s; });
    },

    startSession: function (word) {
      console.log('[speech] listening for', word);
      SB.stopSession();
      var session = { word: word, rec: null, queue: [] };
      SB.session = session;
      session.ready = SB.loadSdk().then(function (S) {
        return Promise.all([SB.getToken(), SB.getMic()]).then(function (got) {
          if (SB.session !== session) return; // a newer word took over meanwhile
          var t = got[0];
          var cfg = S.SpeechConfig.fromAuthorizationToken(t.token, t.region);
          cfg.speechRecognitionLanguage = SB.lang;
          // A short pause ends one try, so a wrong try gets its buzz quickly; not too short, or a slowly
          // spoken word gets cut in half.
          cfg.setProperty(S.PropertyId.Speech_SegmentationSilenceTimeoutMs, '500');
          var rec = new S.SpeechRecognizer(cfg, S.AudioConfig.fromStreamInput(got[1]));
          new S.PronunciationAssessmentConfig(word, S.PronunciationAssessmentGradingSystem.HundredMark,
                                              S.PronunciationAssessmentGranularity.Phoneme, true).applyTo(rec);
          rec.recognized = function (s, e) {
            if (SB.session !== session) return;
            var r = e.result;
            // A stretch of noise can come back as recognised speech with no words in it ("."): that's not a try.
            if (r.reason === S.ResultReason.RecognizedSpeech && /[a-z]/i.test(r.text || ''))
              SB.push({ reason: 'ok', text: r.text, json: r.properties.getProperty(S.PropertyId.SpeechServiceResponse_JsonResult) });
            else
              SB.push({ reason: 'nomatch' });
          };
          rec.canceled = function (s, e) {
            if (SB.session !== session) return;
            if (e.reason === S.CancellationReason.Error) {
              SB.push({ reason: 'error', error: e.errorDetails || 'Speech was cancelled' });
              SB.stopSession();
            }
          };
          session.rec = rec;
          rec.sessionStarted = function () { console.log('[speech] session started'); };
          rec.startContinuousRecognitionAsync(function () { }, function (err) {
            if (SB.session !== session) return;
            SB.push({ reason: 'error', error: String(err) });
            SB.stopSession();
          });
        });
      }).catch(function (e) {
        console.warn('[speech] could not start listening:', e);
        if (SB.session !== session) return;
        SB.push({ reason: 'error', error: String((e && e.message) || e) });
        SB.stopSession();
      });
    },

    stopSession: function () {
      var s = SB.session;
      SB.session = null;
      if (s && s.rec) {
        var rec = s.rec;
        try { rec.stopContinuousRecognitionAsync(function () { rec.close(); }, function () { rec.close(); }); }
        catch (e) { try { rec.close(); } catch (e2) { } }
      }
    },

    push: function (item) {
      console.log('[speech] result', item.reason, item.text || item.error || '');
      if (SB.session) SB.session.queue.push(item);
      else if (item.reason === 'error') SB.lastError = item; // session already gone: still tell the game
      SB.deliver();
    },

    deliver: function () {
      if (!SB.pending) return;
      var item = null;
      if (SB.session && SB.session.queue.length) item = SB.session.queue.shift();
      else if (SB.lastError) { item = SB.lastError; SB.lastError = null; }
      if (!item) return;
      var p = SB.pending;
      SB.pending = null;
      SB.reply(p.cb, p.id, item.reason, item.text, item.json, item.error);
      // The game asks again straight away after a wrong try. If it doesn't, the animal has gone:
      // stop listening so the free speech quota isn't used up on nothing.
      clearTimeout(SB.idleTimer);
      SB.idleTimer = setTimeout(function () { if (!SB.pending) SB.stopSession(); }, 2000);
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
    // Load the library, get a token and ask for the microphone now, rather than when the first animal arrives.
    SB.loadSdk().then(SB.getToken).then(SB.getMic)
      .catch(function (e) { console.warn('Speech warm-up failed:', e); });
  },

  SpeechBridge_Judge: function (id, wordPtr, cb) {
    var word = UTF8ToString(wordPtr);
    console.log('[speech] judge', id, word);
    clearTimeout(SB.idleTimer);
    if (SB.pending) SB.reply(SB.pending.cb, SB.pending.id, 'error', '', '', 'replaced'); // shouldn't happen
    SB.pending = { id: id, cb: cb };
    if (!SB.session || SB.session.word !== word) SB.startSession(word);
    SB.deliver();
  },

  SpeechBridge_Stop: function () {
    clearTimeout(SB.idleTimer);
    SB.pending = null;
    SB.stopSession();
  }
};

autoAddDeps(SpeechBridgeLib, '$SB');
mergeInto(LibraryManager.library, SpeechBridgeLib);
