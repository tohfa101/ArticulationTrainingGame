# Articulation Training Game

**Play it in your browser:** https://delightful-coast-09c1bb700.5.azurestaticapps.net

I made this game to practice articulation, which means saying each sound in a word clearly. You run down an endless forest
road while the Pumpkin King chases you, and animals keep running toward you. To jump over an animal, you have to say its
name, and say it well. Azure's pronunciation assessment scores every sound in the word. If you say "wabbit" instead
of "rabbit", you'll hear a buzz and can try again until the animal reaches you. Get it right and you hear a chime, jump
over the animal and score a point. Run out of time and you trip, and the Pumpkin King catches you.

I built it in Unity 6 with C#. The voice scoring uses Azure AI Speech (pronunciation assessment).

![Running from the Pumpkin King](docs/running.png)

## How to play

1. Allow the microphone when the browser asks.
2. Click **Start running**.
3. When an animal comes toward you, say its name. The bar under the word shows how much time you have left.

It works best in Chrome or Edge with a headset or a quiet room.

## Run it in your own Unity

### What you need
- **Unity 6000.6.12f1** (another Unity 6 version will probably work too).
- A free **Azure AI Speech** resource. In the Azure portal, create a "Speech service" with the Free F0 tier, then copy
  **Key 1** and the **Region** from "Keys and Endpoint".

### Get the project
1. Clone this repo and open the folder in Unity Hub (**Add > Add project from disk**).
2. Unity will report errors at first. That's expected, because the packs below aren't in the repo yet.

### Import the packs
I'm not allowed to share Asset Store packs or the Speech SDK as source files. So you need to import your own copies,
all of them free. Import each one into the project's `Assets` folder under its default name, and the scene will find
everything by itself.

| Folder in `Assets` | What it is | Where to get it |
|---|---|---|
| `SpeechSDK` | Microsoft Speech SDK for Unity **1.44** | [aka.ms/csspeech/unitypackage](https://aka.ms/csspeech/unitypackage) (1.44 was the last Unity release) |
| `FantasyEnvironments` | Fantasy Landscape (forest, road, trees) | Unity Asset Store |
| `unity-chan!` | Unity-chan! model (the player) | [unity-chan.com](https://unity-chan.com) or the Asset Store |
| `True_Horror` | True Horror - Pumpkin King (the chaser) | Unity Asset Store |
| `ithappy` | Animals FREE by ithappy | Unity Asset Store |
| `Quirky Series Ultimate` | Quirky Series - FREE Animals Pack | Unity Asset Store |
| `Animals`, `Tiger`, `Cartoon Cat` | Low-poly animal models | Unity Asset Store |
| `Casual & Relaxing Game Music` | Casual & Relaxing Game Music (Forest Whispers) | Unity Asset Store |

`Assets/Plugins/AzureCore` (Azure.Core 1.44.1 and its dependencies from NuGet, MIT licence) is already in the repo. The
Speech SDK 1.44 needs it.

If you leave out some animal packs, run **Tools > Forest Run > Use My Animal Models** afterwards. The game only uses
animals whose models exist. You can also re-run **Use Fantasy Landscape Pack** and **Use Unity-chan and Pumpkin King**
from the same menu.

### Add your Azure key
Copy `speech-config.example.json` to `speech-config.json` in the project folder, next to `Assets`, and fill it in:

```json
{ "key": "your Key 1", "region": "your region, e.g. eastus" }
```

`speech-config.json` is git-ignored, so your key never gets committed.

### Play
Open `Assets/Scenes/ForestRun.unity` and press Play. `Assets/Scenes/PronunciationTest.unity` is a little test scene that
shows the score for each sound in a word.

## Changing the game
Select the `ForestRun` object in the scene. Everything is on its `RunnerGame` component:
- **Speech:** `passAccuracy` (75), `everySoundMustPass`, `weakestSoundMinimum` (50), `language` (en-US).
- **Animals:** the word list, each with its own model, run animation, size and turn. `animalRunSpeed`, `speakDistance`
  (how far away the microphone starts listening), `minimumAnimalHeight`, `animalSizeMultiplier`.
- **Characters:** `playerHeight`, `chaserHeight`, `chaserDistance`, plus the chaser's run, catch and idle animations.
- **Camera:** `cameraHeight`, `cameraDistance`, `cameraSide`, `cameraLookAhead`, `loseCameraDistance`.
- **Sky, fog and sounds:** these change live while you play. `backgroundMusicVolume` is there too.

The scenery is on the `Road` child (`RoadGenerator`): prop layers for trees, rocks, flowers and so on.

## How the web version works
The Azure Speech SDK for Unity doesn't run in a browser, so the web build uses Microsoft's Speech SDK for JavaScript
instead (`Assets/Plugins/WebGL/SpeechBridge.jslib` and `Assets/Scripts/Runner/SpeechJudge.Web.cs`). Both versions give
the same pronunciation scores to the same C# code.

The key must never end up inside a web page, so the page asks a tiny Azure Function (`web/api/token`) for a speech
token that only lasts 10 minutes. The key lives only in the Static Web App's settings, as `SPEECH_KEY` and `SPEECH_REGION`.

To publish a new version:
1. In Unity, run **Tools > Forest Run > Build for Web**. The build goes to `web/site`.
2. Commit and push. The GitHub Action in `.github/workflows/publish-web.yml` deploys it to Azure Static Web Apps.

If you fork this, create your own Static Web App (the Free plan is enough), add its deployment token as the repo secret
`AZURE_STATIC_WEB_APPS_API_TOKEN`, and set `SPEECH_KEY` and `SPEECH_REGION` in its environment variables.

## Credits
- Unity-chan! model © Unity Technologies Japan/UCL, used under the [Unity-Chan License 2.0](https://unity-chan.com/contents/license_en/).
- True Horror - Pumpkin King, Fantasy Landscape, Animals FREE by ithappy, Quirky Series, the animal models and
  Casual & Relaxing Game Music come from their creators on the Unity Asset Store.
- Speech scoring by [Azure AI Speech](https://learn.microsoft.com/azure/ai-services/speech-service/how-to-pronunciation-assessment).
