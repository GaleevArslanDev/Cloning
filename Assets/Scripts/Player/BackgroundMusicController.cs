using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class BackgroundMusicController : MonoBehaviour
{
    private readonly AudioSource[] sources = new AudioSource[2];

    private string menuScene;
    private BackgroundMusicTrack menuTrack;
    private float levelStartDelay;
    private float levelPause;
    private BackgroundMusicTrack[] levelTracks;
    private int currentSourceIndex;
    private int outgoingSourceIndex = -1;
    private int playlistIndex = -1;
    private float fadeTime;
    private float fadeDuration;
    private float outgoingStartVolume;
    private float incomingTargetVolume;
    private float pauseTime;
    private float currentPauseDuration;
    private bool menuMode;
    private bool started;
    private bool fading;
    private bool fadingToSilence;
    private bool waitingForNextTrack;
    private int pendingPlaylistIndex = -1;
    private BackgroundMusicTrack currentTrack;

    private void Awake()
    {
        sources[0] = CreateSource();
        sources[1] = CreateSource();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Update()
    {
        if ((!started && !waitingForNextTrack) || AudioListener.pause)
            return;

        if (fading)
        {
            UpdateFade();
            return;
        }

        if (waitingForNextTrack)
        {
            UpdateTrackPause();
            return;
        }

        if (menuMode)
            return;

        AudioSource source = sources[currentSourceIndex];
        int nextIndex = FindPlayableTrack(playlistIndex + 1);

        if (nextIndex < 0)
        {
            StopMusic();
            return;
        }

        float remaining = source.clip != null
            ? Mathf.Max(0f, source.clip.length - source.time)
            : 0f;
        float fadeOutDuration = currentTrack != null
            ? currentTrack.TransitionDuration
            : 0f;

        if (!source.isPlaying || remaining <= fadeOutDuration)
            BeginTrackPause(nextIndex, fadeOutDuration, levelPause);
    }

    public void Configure(GameAudioClips newSettings)
    {
        if (newSettings == null)
            return;

        menuScene = newSettings.MainMenuSceneName;
        levelStartDelay = newSettings.LevelMusicStartDelay;
        levelPause = newSettings.LevelMusicPause;

        if (newSettings.MainMenuMusic?.Clip != null)
            menuTrack = newSettings.MainMenuMusic;

        if (newSettings.LevelMusic != null && newSettings.LevelMusic.Length > 0)
            levelTracks = newSettings.LevelMusic;

        ApplyScene(SceneManager.GetActiveScene());
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyScene(scene);
    }

    private void ApplyScene(Scene scene)
    {
        if (menuScene == null)
            return;

        bool shouldUseMenuMusic = string.Equals(
            scene.name,
            menuScene,
            System.StringComparison.OrdinalIgnoreCase
        );

        if ((started || waitingForNextTrack || fading) &&
            menuMode == shouldUseMenuMusic)
        {
            return;
        }

        menuMode = shouldUseMenuMusic;

        if (menuMode)
        {
            playlistIndex = -1;
            PlayTrack(menuTrack, true);
            return;
        }

        int firstTrack = FindPlayableTrack(0);

        if (firstTrack < 0)
        {
            Debug.LogWarning("BackgroundMusicController: плейлист уровней пуст", this);
            StopMusic();
            return;
        }

        BeginFirstTrack(firstTrack);
    }

    private void PlayLevelTrack(int index)
    {
        BackgroundMusicTrack[] tracks = levelTracks;

        if (tracks == null || index < 0 || index >= tracks.Length)
            return;

        playlistIndex = index;
        PlayTrack(tracks[index], false);
    }

    private void PlayTrack(BackgroundMusicTrack track, bool loop)
    {
        if (track == null || track.Clip == null)
        {
            if (menuMode)
                Debug.LogWarning("BackgroundMusicController: музыка главного меню не назначена", this);

            StopMusic();
            return;
        }

        PrepareInterruptedFade();

        AudioSource outgoing = started ? sources[currentSourceIndex] : null;
        int incomingIndex = started ? 1 - currentSourceIndex : currentSourceIndex;
        AudioSource incoming = sources[incomingIndex];
        incoming.Stop();
        incoming.clip = track.Clip;
        incoming.loop = loop;
        incoming.volume = 0f;
        incoming.Play();

        fadeDuration = track.TransitionDuration;
        incomingTargetVolume = track.Volume;
        currentTrack = track;
        fadeTime = 0f;
        outgoingSourceIndex = outgoing != null && outgoing.isPlaying
            ? currentSourceIndex
            : -1;
        outgoingStartVolume = outgoingSourceIndex >= 0
            ? sources[outgoingSourceIndex].volume
            : 0f;
        currentSourceIndex = incomingIndex;
        started = true;

        if (fadeDuration <= 0f)
        {
            FinishFade();
            return;
        }

        fading = true;
    }

    private void BeginFirstTrack(int firstTrack)
    {
        if (levelStartDelay <= 0f)
        {
            PlayLevelTrack(firstTrack);
            return;
        }

        if (started && sources[currentSourceIndex].isPlaying)
        {
            float fadeOutDuration = currentTrack != null
                ? currentTrack.TransitionDuration
                : 0f;
            BeginTrackPause(firstTrack, fadeOutDuration, levelStartDelay);
            return;
        }

        pendingPlaylistIndex = firstTrack;
        currentPauseDuration = levelStartDelay;
        pauseTime = 0f;
        waitingForNextTrack = true;
    }

    private void BeginTrackPause(
        int nextIndex,
        float duration,
        float pauseDuration
    )
    {
        pendingPlaylistIndex = nextIndex;
        currentPauseDuration = Mathf.Clamp(pauseDuration, 0f, 600f);
        fadeDuration = Mathf.Clamp(duration, 0f, 30f);
        fadeTime = 0f;
        outgoingSourceIndex = currentSourceIndex;
        outgoingStartVolume = sources[currentSourceIndex].volume;
        fadingToSilence = true;

        if (fadeDuration <= 0f)
        {
            FinishFadeToSilence();
            return;
        }

        fading = true;
    }

    private void UpdateFade()
    {
        fadeTime += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01(fadeTime / Mathf.Max(0.01f, fadeDuration));

        if (fadingToSilence)
        {
            sources[currentSourceIndex].volume = Mathf.Lerp(
                outgoingStartVolume,
                0f,
                progress
            );

            if (progress >= 1f)
                FinishFadeToSilence();

            return;
        }

        sources[currentSourceIndex].volume = Mathf.Lerp(
            0f,
            incomingTargetVolume,
            progress
        );

        if (outgoingSourceIndex >= 0)
        {
            sources[outgoingSourceIndex].volume = Mathf.Lerp(
                outgoingStartVolume,
                0f,
                progress
            );
        }

        if (progress >= 1f)
            FinishFade();
    }

    private void FinishFadeToSilence()
    {
        AudioSource source = sources[currentSourceIndex];
        source.Stop();
        source.clip = null;
        source.volume = 0f;
        fading = false;
        fadingToSilence = false;
        outgoingSourceIndex = -1;
        waitingForNextTrack = true;
        pauseTime = 0f;
    }

    private void UpdateTrackPause()
    {
        pauseTime += Time.unscaledDeltaTime;

        if (pauseTime < currentPauseDuration)
            return;

        int nextIndex = pendingPlaylistIndex;
        waitingForNextTrack = false;
        pendingPlaylistIndex = -1;
        pauseTime = 0f;
        currentPauseDuration = 0f;
        PlayLevelTrack(nextIndex);
    }

    private void FinishFade()
    {
        sources[currentSourceIndex].volume = incomingTargetVolume;

        if (outgoingSourceIndex >= 0)
        {
            sources[outgoingSourceIndex].Stop();
            sources[outgoingSourceIndex].clip = null;
            sources[outgoingSourceIndex].volume = 0f;
        }

        outgoingSourceIndex = -1;
        fading = false;
    }

    private void PrepareInterruptedFade()
    {
        waitingForNextTrack = false;
        pendingPlaylistIndex = -1;
        pauseTime = 0f;
        currentPauseDuration = 0f;

        if (!fading)
            return;

        if (fadingToSilence)
        {
            fading = false;
            fadingToSilence = false;
            outgoingSourceIndex = -1;
            return;
        }

        int louderSource = sources[0].volume >= sources[1].volume ? 0 : 1;
        int quieterSource = 1 - louderSource;
        sources[quieterSource].Stop();
        sources[quieterSource].clip = null;
        sources[quieterSource].volume = 0f;
        currentSourceIndex = louderSource;
        outgoingSourceIndex = -1;
        fading = false;
    }

    private int FindPlayableTrack(int startIndex)
    {
        BackgroundMusicTrack[] tracks = levelTracks;

        if (tracks == null || tracks.Length == 0)
            return -1;

        int normalizedStart = ((startIndex % tracks.Length) + tracks.Length) % tracks.Length;

        for (int offset = 0; offset < tracks.Length; offset++)
        {
            int index = (normalizedStart + offset) % tracks.Length;
            BackgroundMusicTrack track = tracks[index];

            if (track != null && track.Clip != null)
                return index;
        }

        return -1;
    }

    private void StopMusic()
    {
        foreach (AudioSource source in sources)
        {
            if (source == null)
                continue;

            source.Stop();
            source.clip = null;
            source.volume = 0f;
        }

        started = false;
        fading = false;
        fadingToSilence = false;
        waitingForNextTrack = false;
        outgoingSourceIndex = -1;
        playlistIndex = -1;
        pendingPlaylistIndex = -1;
        currentTrack = null;
        pauseTime = 0f;
        currentPauseDuration = 0f;
    }

    private AudioSource CreateSource()
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }
}
