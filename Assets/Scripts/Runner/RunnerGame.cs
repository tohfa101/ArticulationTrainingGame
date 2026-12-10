using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>
/// The forest runner. The player runs down an endless road with something chasing behind.
/// Animals come the other way. Saying an animal's name with good enough accuracy makes the player
/// jump over it and earns a point. Saying it wrong, or not in time, means the animal knocks the
/// player down and the chaser catches them.
/// Put this on one empty GameObject in the scene. It builds everything else when the game starts.
/// </summary>
public class RunnerGame : MonoBehaviour
{
    [System.Serializable]
    public class AnimalEntry
    {
        [Tooltip("Untick to leave this animal out of the game without deleting it.")]
        public bool enabled = true;
        [Tooltip("The word the player has to say.")]
        public string word = "fox";
        [Tooltip("Optional. Your animal model (a prefab, or the model file itself). Empty = placeholder block.")]
        public GameObject prefab;
        [Tooltip("Optional. The animation to play so it runs on the spot (e.g. a 'run' or 'walk' clip). " +
                 "Without one, the animal does a simple gallop bounce.")]
        public AnimationClip runClip;
        [Tooltip("Optional, instead of Run Clip: the name of the run state in the model's own animator (e.g. 'Run').")]
        public string runState;
        [Tooltip("Optional, instead of Run Clip: floats to set on the model's own animator, e.g. 'Vert=1,State=1'.")]
        public string runParameters;
        [Tooltip("Optional. Use this material on the whole model (for models that show up plain white or grey).")]
        public Material materialOverride;
        [Tooltip("Speed of the run animation (1 = normal).")]
        public float runAnimationSpeed = 1f;
        [Tooltip("Turns the model so it faces the player. Most models need 180. Try 0, 90 or -90 if it faces the wrong way.")]
        public float turn = 180f;
        [Tooltip("Height of the animal on the road, in metres. The model is scaled to fit.")]
        public float height = 1.4f;
        [Tooltip("Scale the model to Height automatically. Untick to keep the model's own size.")]
        public bool autoSize = true;
        public Color placeholderColor = new Color(0.9f, 0.45f, 0.1f);

        public AnimalEntry() { }
        public AnimalEntry(string w, Color c, float h) { word = w; placeholderColor = c; height = h; }
    }

    [Header("Speech")]
    public string language = "en-US";
    [Tooltip("The whole word's pronunciation score needed to jump.")]
    [Range(0, 100)] public float passAccuracy = 75f;
    [Tooltip("Also check each single sound, so a clearly wrong sound (e.g. 'wabbit' for rabbit) fails even when the word average is high.")]
    public bool everySoundMustPass = true;
    [Tooltip("When checking each sound: the lowest score any single sound may have. Lower = more forgiving.")]
    [Range(0, 100)] public float weakestSoundMinimum = 50f;
    [Tooltip("Show the animal's name above it (like the word in a typing game).")]
    public bool showWordAboveAnimal = true;
    [Tooltip("Show a bar at the top of the screen that shrinks while the player can speak.")]
    public bool showSpeakTimer = true;

    [Header("Animals")]
    public List<AnimalEntry> animals = new List<AnimalEntry>
    {
        new AnimalEntry("fox", new Color(0.92f, 0.45f, 0.12f), 1.1f),
        new AnimalEntry("deer", new Color(0.65f, 0.45f, 0.28f), 1.8f),
        new AnimalEntry("bear", new Color(0.35f, 0.22f, 0.12f), 2.0f),
        new AnimalEntry("wolf", new Color(0.55f, 0.55f, 0.6f), 1.4f),
        new AnimalEntry("rabbit", new Color(0.9f, 0.9f, 0.88f), 0.8f),
        new AnimalEntry("squirrel", new Color(0.75f, 0.35f, 0.15f), 0.8f),
        new AnimalEntry("frog", new Color(0.35f, 0.75f, 0.25f), 0.7f),
        new AnimalEntry("hedgehog", new Color(0.45f, 0.38f, 0.3f), 0.7f),
        new AnimalEntry("badger", new Color(0.3f, 0.3f, 0.3f), 1.0f),
        new AnimalEntry("moose", new Color(0.4f, 0.28f, 0.18f), 2.2f),
        new AnimalEntry("snake", new Color(0.4f, 0.6f, 0.2f), 0.6f),
        new AnimalEntry("lizard", new Color(0.3f, 0.65f, 0.5f), 0.6f),
    };
    [Tooltip("How fast animals run toward the player (0 = they run on the spot).")]
    public float animalRunSpeed = 4f;
    [Tooltip("Every animal is at least this tall, in metres (the player is about 2).")]
    public float minimumAnimalHeight = 2.3f;
    [Tooltip("Makes every animal bigger or smaller than the height in its entry.")]
    public float animalSizeMultiplier = 1.5f;
    [Tooltip("How far ahead an animal appears.")]
    public float spawnDistance = 85f;
    [Tooltip("The microphone starts listening when the animal is this close.")]
    public float speakDistance = 70f;
    [Tooltip("Seconds of plain running between animals (random between x and y).")]
    public Vector2 pauseBetweenAnimals = new Vector2(1.0f, 2.5f);

    [Header("Your art (optional: placeholders are used when empty)")]
    [Tooltip("The player character (a prefab or model).")]
    public GameObject playerModelPrefab;
    [Tooltip("Its animator: triggers Run and Jump, bool Dead (made by Tools > Forest Run > Use Unity-chan and Pumpkin King).")]
    public RuntimeAnimatorController playerAnimator;
    [Tooltip("The player model is scaled to this height in metres (0 = keep its own size).")]
    public float playerHeight = 1.9f;
    [Tooltip("What chases the player (a prefab or model).")]
    public GameObject chaserPrefab;
    [Tooltip("Optional. The chaser's animator controller.")]
    public RuntimeAnimatorController chaserAnimator;
    [Tooltip("State in the chaser's animator to play while chasing.")]
    public string chaserRunState = "run";
    [Tooltip("State in the chaser's animator to play when it catches the player.")]
    public string chaserCatchState = "grab";
    [Tooltip("State in the chaser's animator to play after the catch.")]
    public string chaserIdleState = "idle";
    [Tooltip("Optional. Use this material on the whole chaser (for models that show up plain white).")]
    public Material chaserMaterial;
    [Tooltip("The chaser is scaled to this height in metres (0 = keep its own size).")]
    public float chaserHeight = 3.6f;
    [Tooltip("The chaser stays this far behind the player and catches them when they stop.")]
    public float chaserDistance = 14f;

    [Header("Camera")]
    [Tooltip("How high above the road the camera sits.")]
    public float cameraHeight = 7.5f;
    [Tooltip("How far behind the player the camera sits.")]
    public float cameraDistance = 7f;
    [Tooltip("The camera aims this far in front of the player. Smaller values look down more steeply.")]
    public float cameraLookAhead = 6f;
    [Tooltip("How far to the side of the road the camera sits (0 = straight behind).")]
    public float cameraSide = 0f;
    [Tooltip("When the player is caught, the camera moves this far in front of them to show their face.")]
    public float loseCameraDistance = 2.6f;
    [Tooltip("Seconds into the lose animation to hold the pose (Unity-chan turns away later in it). 0 = don't hold.")]
    public float holdLosePoseAt = 1.3f;

    [Header("Sky and fog")]
    [Tooltip("Optional. A skybox material (for example from a sky pack). Leave empty for a plain sky colour.")]
    public Material skybox;
    [Tooltip("Plain sky colour, used when there is no skybox.")]
    public Color skyColor = new Color(0.55f, 0.7f, 0.62f);
    public bool fog = true;
    [Tooltip("Colour of the mist the forest fades into. Match it to the sky's horizon so the road melts into the distance.")]
    public Color fogColor = new Color(0.55f, 0.7f, 0.62f);
    [Tooltip("Distance where the fog starts.")]
    public float fogStart = 35f;
    [Tooltip("Distance where everything has faded completely into the fog.")]
    public float fogEnd = 120f;
    [Tooltip("Overall colour of the light in the shadows. Darker or bluer feels more magical.")]
    public Color ambientLight = new Color(0.45f, 0.5f, 0.5f);

    [Header("Sounds (optional)")]
    public AudioClip pointSound;
    public AudioClip deathSound;
    [Tooltip("Played after each wrong try, so the player knows to try again.")]
    public AudioClip wrongSound;

    [Header("Music")]
    [Tooltip("Background music, looped for the whole game. Leave empty for no music.")]
    public AudioClip backgroundMusic;
    [Tooltip("Background music loudness (0 = silent, 1 = full).")]
    [Range(0, 1)] public float backgroundMusicVolume = 0.18f;
    [Tooltip("How loud the music stays (as a share of its normal volume) while a game sound plays.")]
    [Range(0, 1)] public float musicVolumeDuringSounds = 0.3f;
    [SerializeField, HideInInspector] bool _musicDefaulted;

    enum State { Ready, Running, Dead }

    State _state = State.Ready;
    int _score, _best, _runId;
    float _pauseTimer, _deadAt, _listenStartGap = 1f;
    Texture2D _white;
    string _lastWord;
    readonly List<AnimalEntry> _deck = new List<AnimalEntry>();
    string _problem;
    SpeechSettings _settings;
    SpeechJudge _judge;
    PlayerRunner _player;
    RoadGenerator _road;
    Transform _chaser, _cam;
    Animator _chaserAnimator;
    bool _chaserCaught;
    float _caughtAt;
    PlayableGraph _chaserGraph;
    float _chaserJumpT = -1f, _chaserJumpHeight;
    AnimalObstacle _hitBy;
    float _playerEyeHeight = 1.7f;
    AudioSource _audio, _music;
    float _duckUntil;
    AnimalObstacle _current;
    readonly List<AnimalObstacle> _animals = new List<AnimalObstacle>();
    GUIStyle _big, _label, _word, _small;

    // ---------------------------------------------------------------- setup

    void Awake()
    {
        _best = PlayerPrefs.GetInt("bestScore", 0);
        _settings = SpeechSettings.Load();

        _road = GetComponentInChildren<RoadGenerator>();
        if (_road == null) _road = new GameObject("Road").AddComponent<RoadGenerator>();
        _road.transform.SetParent(transform, false);

        var player = new GameObject("Player");
        _player = player.AddComponent<PlayerRunner>();
        if (playerModelPrefab != null)
        {
            var model = SetUpCharacter(playerModelPrefab, player.transform, playerHeight, playerAnimator, null);
            _player.animator = model.GetComponentInChildren<Animator>();
        }
        else Placeholder.Player(player.transform);
        _playerEyeHeight = (playerModelPrefab != null && playerHeight > 0 ? playerHeight : 1.9f) * 0.9f;

        if (chaserPrefab != null)
        {
            var holder = new GameObject("Chaser").transform;
            var model = SetUpCharacter(chaserPrefab, holder, chaserHeight, chaserAnimator, chaserMaterial);
            _chaserAnimator = model.GetComponentInChildren<Animator>();
            _chaser = holder;
        }
        else _chaser = Placeholder.Chaser(null).transform;
        _chaser.name = "Chaser";

        var cam = Camera.main;
        if (cam == null) cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
        _cam = cam.transform;
        ApplySky();

        _audio = gameObject.AddComponent<AudioSource>();
        _audio.priority = 0; // game sounds never get cut off
        if (pointSound == null) pointSound = Placeholder.Chime();
        if (deathSound == null) deathSound = Placeholder.Thud();
        if (wrongSound == null) wrongSound = Placeholder.Buzz();
        if (backgroundMusic != null)
        {
            _music = gameObject.AddComponent<AudioSource>();
            _music.clip = backgroundMusic;
            _music.loop = true;
            _music.volume = backgroundMusicVolume;
            _music.Play();
        }

        if (_settings.IsValid)
        {
            try { _judge = new SpeechJudge(_settings, language); }
            catch (System.Exception e) { _problem = "Speech couldn't start: " + e.Message; Debug.LogException(e); }
        }
        else _problem = "No Azure key found. Put it in " + SpeechSettings.ConfigPath;

        ResetWorld();
    }

    void OnDestroy()
    {
        _judge?.Dispose();
        if (_chaserGraph.IsValid()) _chaserGraph.Destroy();
    }

    // Lets you tweak the sky and fog in the Inspector during Play and see it change straight away.
    // (Changes made during Play are still lost when you stop, so note down values you like.)
    void OnValidate()
    {
        if (Application.isPlaying && _cam != null) ApplySky();
        if (_music != null) _music.volume = backgroundMusicVolume;
#if UNITY_EDITOR
        // Pick up the forest music track once, so it plays without setting it by hand.
        if (!_musicDefaulted && !Application.isPlaying)
        {
            _musicDefaulted = true;
            if (backgroundMusic == null)
                backgroundMusic = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Casual & Relaxing Game Music/Forest.wav");
        }
#endif
    }

    void ApplySky()
    {
        RenderSettings.fog = fog;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = fogStart;
        RenderSettings.fogEndDistance = fogEnd;
        RenderSettings.fogColor = fogColor;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambientLight;
        RenderSettings.skybox = skybox;

        var cam = _cam.GetComponent<Camera>();
        cam.clearFlags = skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        cam.backgroundColor = skyColor;
        cam.farClipPlane = Mathf.Max(cam.farClipPlane, fogEnd + 50f);
    }

    void ResetWorld()
    {
        _runId++;
        foreach (var a in _animals) if (a != null) Destroy(a.gameObject);
        _animals.Clear();
        _current = null;
        _score = 0;
        _pauseTimer = 2f;
        _player.ResetRunner();
        _road.ResetRoad();
        _road.UpdateRoad(0f);
        _chaser.position = new Vector3(0, 0, -chaserDistance);
        _chaserCaught = false;
        _chaserJumpT = -1f;
        if (_hitBy != null) Destroy(_hitBy.gameObject);
        _hitBy = null;
        if (_player.animator != null) _player.animator.speed = 1f;
        PlayChaser(chaserRunState, 0f); // frozen mid-stride until the run starts
        SnapCamera();
    }

    void StartRun()
    {
        ResetWorld();
        _state = State.Running;
        _player.StartRunning();
        PlayChaser(chaserRunState, 1f);
    }

    // ---------------------------------------------------------------- game loop

    // Plays a game sound and turns the music down while it plays, so the sound is easy to hear.
    void PlayEffect(AudioClip clip)
    {
        if (clip == null) return;
        _audio.PlayOneShot(clip);
        _duckUntil = Mathf.Max(_duckUntil, Time.unscaledTime + clip.length + 0.15f);
    }

    void UpdateMusicVolume()
    {
        if (_music == null) return;
        float target = backgroundMusicVolume * (Time.unscaledTime < _duckUntil ? musicVolumeDuringSounds : 1f);
        // Dip quickly, come back gently.
        float speed = target < _music.volume ? 4f : 1f;
        _music.volume = Mathf.MoveTowards(_music.volume, target, speed * backgroundMusicVolume * Time.unscaledDeltaTime);
    }

    void Update()
    {
        UpdateMusicVolume();
        float dt = Time.deltaTime;
        float pz = _player.transform.position.z;

        if (_state == State.Running)
        {
            _road.UpdateRoad(pz);
            UpdateAnimals(pz, dt);
            float cz = pz - chaserDistance, cy = 0f;
            // The chaser jumps over each animal too, once it reaches him.
            if (_chaserJumpT < 0f)
                foreach (var a in _animals)
                {
                    float g = a.transform.position.z - cz;
                    if (!a.ChaserJumped && g > -1f && g <= (_player.Speed + animalRunSpeed) * _player.jumpDuration * 0.5f)
                    {
                        a.ChaserJumped = true;
                        _chaserJumpT = 0f;
                        _chaserJumpHeight = Mathf.Max(2.2f, a.Height + 0.6f);
                        break;
                    }
                }
            if (_chaserJumpT >= 0f)
            {
                _chaserJumpT += dt / _player.jumpDuration;
                if (_chaserJumpT >= 1f) _chaserJumpT = -1f;
                else cy = 4f * _chaserJumpHeight * _chaserJumpT * (1f - _chaserJumpT);
            }
            _chaser.position = new Vector3(0, cy, cz);
        }
        else if (_state == State.Dead)
        {
            // The chaser catches up with the player who stopped.
            _chaser.position = Vector3.MoveTowards(_chaser.position, new Vector3(0, 0, pz - 1.6f), 9f * dt);
            // The animal that knocked her down runs off into the forest.
            if (_hitBy != null)
            {
                var t = _hitBy.transform;
                var away = new Vector3(_hitBy.FleeSide, 0f, -0.6f).normalized;
                t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(away), 360f * dt);
                t.position += away * (animalRunSpeed + 5f) * dt;
            }
            if (!_chaserCaught && _chaser.position.z >= pz - 2.2f) { _chaserCaught = true; _caughtAt = Time.time; PlayChaser(chaserCatchState, 1f); }
            else if (_chaserCaught && _caughtAt > 0 && Time.time - _caughtAt > 1.1f) { _caughtAt = 0; PlayChaser(chaserIdleState, 1f); }
            // Hold the sad pose while she still faces the camera.
            var pa = _player.animator;
            if (pa != null && holdLosePoseAt > 0 && pa.speed > 0 && Time.time - _deadAt > holdLosePoseAt + 0.25f) pa.speed = 0f;
        }

        UpdateCamera(dt);
    }

    void UpdateAnimals(float pz, float dt)
    {
        foreach (var a in _animals) a.transform.position += Vector3.back * animalRunSpeed * dt;

        if (_current == null)
        {
            _pauseTimer -= dt;
            if (_pauseTimer <= 0f) SpawnAnimal(pz + spawnDistance);
        }
        else
        {
            float gap = _current.transform.position.z - pz;

            if (_current.State == AnimalObstacle.Verdict.Waiting && gap <= speakDistance)
                Listen(_current);

            // Jump so the top of the arc lands right over the animal.
            float jumpGap = (_player.Speed + animalRunSpeed) * _player.jumpDuration * 0.5f;
            if (_current.State == AnimalObstacle.Verdict.Passed && gap <= jumpGap)
            {
                // jump high enough to clear even a big animal
                _player.jumpHeight = Mathf.Max(2.6f, _current.Height + 0.9f);
                _player.Jump();
            }

            if (_current.State == AnimalObstacle.Verdict.Passed)
            {
                if (gap <= 0f)
                {
                    _current.Crossed = true;
                    _current = null;
                    _pauseTimer = Random.Range(pauseBetweenAnimals.x, pauseBetweenAnimals.y);
                }
            }
            else if (gap <= _current.HalfLength + 0.35f)
            {
                // She runs into the animal and stops right in front of it.
                _current.Crossed = true;
                _hitBy = _current;
                _hitBy.FleeSide = Random.value < 0.5f ? -1f : 1f;
                Destroy(_hitBy.gameObject, 4f);
                _animals.Remove(_hitBy);
                _current = null;
                Die();
                return;
            }
        }

        for (int i = _animals.Count - 1; i >= 0; i--)
            if (_animals[i].transform.position.z < pz - 30f)
            {
                Destroy(_animals[i].gameObject);
                _animals.RemoveAt(i);
            }
    }

    void SpawnAnimal(float z)
    {
        var pool = animals.FindAll(e => e != null && e.enabled && !string.IsNullOrWhiteSpace(e.word));
        // Only animals that have a model. (Placeholder blocks are used only if no animal has a model at all.)
        if (pool.Exists(e => e.prefab != null)) pool.RemoveAll(e => e.prefab == null);
        if (pool.Count == 0) return;

        // Shuffled deck: every animal comes once before any comes again, never the same twice in a row.
        _deck.RemoveAll(e => !pool.Contains(e));
        if (_deck.Count == 0)
        {
            _deck.AddRange(pool);
            for (int i = _deck.Count - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (_deck[i], _deck[k]) = (_deck[k], _deck[i]); }
            if (_deck.Count > 1 && _deck[_deck.Count - 1].word == _lastWord) (_deck[0], _deck[_deck.Count - 1]) = (_deck[_deck.Count - 1], _deck[0]);
        }
        var entry = _deck[_deck.Count - 1];
        _deck.RemoveAt(_deck.Count - 1);
        _lastWord = entry.word;

        var root = new GameObject("Animal_" + entry.word);
        root.transform.position = new Vector3(0, 0, z);
        var a = root.AddComponent<AnimalObstacle>();
        a.Word = entry.word.Trim();
        float height = Mathf.Max(entry.height * animalSizeMultiplier, minimumAnimalHeight);
        a.Height = height;
        if (entry.prefab != null)
            a.SetModel(entry.prefab, height, entry.turn, entry.autoSize,
                       new AnimalObstacle.RunAnimation { Clip = entry.runClip, State = entry.runState,
                                                         Parameters = entry.runParameters, Speed = entry.runAnimationSpeed },
                       entry.materialOverride);
        else
            Placeholder.Animal(root.transform, entry.placeholderColor, height);
        _animals.Add(a);
        _current = a;
    }

    async void Listen(AnimalObstacle animal)
    {
        animal.State = AnimalObstacle.Verdict.Listening;
        _listenStartGap = Mathf.Max(1f, animal.transform.position.z - _player.transform.position.z);
        if (_judge == null) { animal.State = AnimalObstacle.Verdict.Failed; return; }

        // Keep listening until the word is said right or the animal arrives.
        // Each wrong try gets a buzz so the player knows to try again.
        int run = _runId;
        while (true)
        {
            var j = await _judge.Judge(animal.Word);
            if (this == null || run != _runId || animal == null || animal.Crossed || _state != State.Running) return;

            if (j.Error != null)
            {
                // A network problem shouldn't kill the player: let them through without a point.
                _problem = "Connection problem: " + j.Error;
                Debug.LogWarning(_problem);
                animal.State = AnimalObstacle.Verdict.Passed;
                return;
            }
            _problem = null;

            bool passed = j.WordScore >= passAccuracy &&
                          (!everySoundMustPass || j.WeakestSound >= weakestSoundMinimum);
            Debug.Log($"[{animal.Word}] heard \"{j.Heard}\"  word {j.WordScore:0}  weakest sound {j.WeakestSound:0}  -> " +
                      (passed ? "PASS" : j.SaidSomething ? "try again" : "silence"));

            if (passed)
            {
                animal.State = AnimalObstacle.Verdict.Passed;
                _score++;
                PlayEffect(pointSound);
                return;
            }
            if (j.SaidSomething) PlayEffect(wrongSound);
        }
    }

    void Die()
    {
        _state = State.Dead;
        _deadAt = Time.time;
        _player.Die();
        _judge?.StopListening();
        PlayEffect(deathSound);
        if (_score > _best)
        {
            _best = _score;
            PlayerPrefs.SetInt("bestScore", _best);
        }
    }

    // ---------------------------------------------------------------- camera

    Vector3 CamTarget => new Vector3(cameraSide, cameraHeight, _player.transform.position.z - cameraDistance);
    Vector3 CamLook => new Vector3(0, 1f, _player.transform.position.z + cameraLookAhead);

    void SnapCamera()
    {
        _cam.position = CamTarget;
        _cam.LookAt(CamLook);
    }

    void UpdateCamera(float dt)
    {
        Vector3 target, look;
        float speed = 8f;
        if (_state == State.Dead && Time.time - _deadAt > 0.5f)
        {
            // Swing round in front of the player to see her face; the chaser looms behind her.
            var p = _player.transform.position;
            target = new Vector3(p.x + 0.9f, _playerEyeHeight + 0.15f, p.z + loseCameraDistance);
            look = new Vector3(p.x, _playerEyeHeight - 0.25f, p.z);
            speed = 2.5f;
        }
        else
        {
            target = CamTarget;
            look = CamLook; // fixed height, so the view doesn't bob when the player jumps
        }
        float k = 1f - Mathf.Exp(-speed * dt);
        _cam.position = Vector3.Lerp(_cam.position, target, k);
        _cam.rotation = Quaternion.Slerp(_cam.rotation, Quaternion.LookRotation(look - _cam.position), k);
    }

    // ---------------------------------------------------------------- characters

    // Put a character model under parent, facing +Z, scaled to height, with the pack's own scripts
    // (input, cameras, physics) switched off. Hair and blinking scripts keep working.
    static GameObject SetUpCharacter(GameObject prefab, Transform parent, float height, RuntimeAnimatorController controller,
                                     Material material)
    {
        var model = Instantiate(prefab, parent);
        if (material != null)
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = material;
                r.sharedMaterials = mats;
            }
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        foreach (var m in model.GetComponentsInChildren<MonoBehaviour>(true))
        {
            string n = m.GetType().Name;
            if (!n.Contains("Spring") && !n.Contains("Blink")) m.enabled = false;
        }
        foreach (var c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true)) { rb.isKinematic = true; rb.useGravity = false; }
        foreach (var cam in model.GetComponentsInChildren<Camera>(true)) cam.gameObject.SetActive(false);
        foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true)) smr.updateWhenOffscreen = true;

        var animator = model.GetComponentInChildren<Animator>();
        if (animator != null)
        {
            if (controller != null) animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false; // the game moves it
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        if (height > 0)
        {
            var rs = model.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f)
                {
                    float k = height / b.size.y;
                    model.transform.localScale *= k;
                    float minY = parent.position.y + (b.min.y - parent.position.y) * k;
                    model.transform.position += Vector3.up * (parent.position.y - minY);
                }
            }
        }
        return model;
    }

    // Plays one of the chaser's animations by name and keeps playing only that one
    // (a demo controller would otherwise move on to its next animation by itself).
    void PlayChaser(string state, float speed)
    {
        if (_chaserAnimator == null || _chaserAnimator.runtimeAnimatorController == null || string.IsNullOrEmpty(state)) return;
        AnimationClip clip = null;
        foreach (var c in _chaserAnimator.runtimeAnimatorController.animationClips)
            if (c != null && string.Equals(c.name, state, System.StringComparison.OrdinalIgnoreCase)) { clip = c; break; }
        if (clip == null)
        {
            _chaserAnimator.speed = speed;
            _chaserAnimator.Play(state, 0, 0f);
            return;
        }
        if (_chaserGraph.IsValid()) _chaserGraph.Destroy();
        var playable = AnimationPlayableUtilities.PlayClip(_chaserAnimator, clip, out _chaserGraph);
        playable.SetSpeed(speed);
    }

    // ---------------------------------------------------------------- UI

    void OnGUI()
    {
        if (_big == null)
        {
            _big = new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _label = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _word = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
        }

        float w = Screen.width, h = Screen.height;

        if (_state != State.Ready)
        {
            Shadowed(new Rect(20, 15, 300, 50), "Score  " + _score, new GUIStyle(_word) { alignment = TextAnchor.MiddleLeft });
            Shadowed(new Rect(20, 60, 300, 30), "Best  " + _best, new GUIStyle(_small) { fontSize = 20 });
        }

        if (_state == State.Running && showWordAboveAnimal)
        {
            var cam = _cam.GetComponent<Camera>();
            foreach (var a in _animals)
            {
                if (a.Crossed || a.State == AnimalObstacle.Verdict.Passed) continue;
                var sp = cam.WorldToScreenPoint(a.transform.position + Vector3.up * (a.Height + 0.8f));
                if (sp.z <= 0) continue;
                Shadowed(new Rect(sp.x - 150, h - sp.y - 25, 300, 50), a.Word, _word);
            }
            DrawSpeakTimer(w);
        }

        if (_state == State.Ready)
        {
            Shadowed(new Rect(0, h * 0.22f, w, 80), "Forest Run", _big);
            Shadowed(new Rect(w * 0.2f, h * 0.36f, w * 0.6f, 90),
                "Something is chasing you, so never stop running! When an animal runs at you, say its name clearly to jump over it.", _label);
            GUI.enabled = _judge != null;
            if (GUI.Button(new Rect(w / 2 - 120, h * 0.55f, 240, 64), "Start running", new GUIStyle(GUI.skin.button) { fontSize = 26 }))
                StartRun();
            GUI.enabled = true;
        }
        else if (_state == State.Dead && Time.time - _deadAt > 2.5f)
        {
            // Low on the screen, so the player's sad face stays visible.
            float top = h - 250;
            GUI.Box(new Rect(w / 2 - 220, top - 10, 440, 230), GUIContent.none);
            Shadowed(new Rect(0, top, w, 70), "Caught!", _big);
            Shadowed(new Rect(0, top + 75, w, 40), "Score " + _score + "    Best " + _best, _label);
            if (GUI.Button(new Rect(w / 2 - 120, top + 135, 240, 60), "Run again", new GUIStyle(GUI.skin.button) { fontSize = 24 }))
                StartRun();
        }

        if (!string.IsNullOrEmpty(_problem))
            Shadowed(new Rect(20, h - 70, w - 40, 60), _problem, _small);
    }

    // A bar across the top of the screen that shrinks while the player can speak, and runs out
    // when the animal reaches them. It goes from green to yellow to red, and disappears once the
    // word has been judged.
    void DrawSpeakTimer(float screenWidth)
    {
        if (!showSpeakTimer || _current == null || _current.State != AnimalObstacle.Verdict.Listening) return;

        float gap = _current.transform.position.z - _player.transform.position.z;
        float left = Mathf.Clamp01(gap / _listenStartGap);
        if (_white == null) { _white = new Texture2D(1, 1); _white.SetPixel(0, 0, Color.white); _white.Apply(); }

        float bw = screenWidth * 0.5f, bh = 22f, x = (screenWidth - bw) / 2f, y = 22f;
        var old = GUI.color;
        GUI.color = new Color(0, 0, 0, 0.45f);
        GUI.DrawTexture(new Rect(x - 3, y - 3, bw + 6, bh + 6), _white);
        GUI.color = left > 0.5f ? Color.Lerp(Color.yellow, new Color(0.3f, 0.9f, 0.35f), (left - 0.5f) * 2f)
                                : Color.Lerp(new Color(0.95f, 0.25f, 0.2f), Color.yellow, left * 2f);
        float fill = bw * left;
        GUI.DrawTexture(new Rect(x + (bw - fill) / 2f, y, fill, bh), _white); // shrinks toward the centre
        GUI.color = old;
    }

    static void Shadowed(Rect r, string text, GUIStyle style)
    {
        var c = style.normal.textColor;
        style.normal.textColor = new Color(0, 0, 0, 0.75f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, style);
        style.normal.textColor = Color.white;
        GUI.Label(r, text, style);
        style.normal.textColor = c;
    }
}
