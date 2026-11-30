using UnityEngine;

[DefaultExecutionOrder(-1000)]
public class GameAudioClips : MonoBehaviour
{
    private static GameAudioClips instance;
    private static BackgroundMusicController musicController;

    [Header("Player")]
    [SerializeField] private AudioClip[] footsteps;
    [SerializeField, Range(0f, 1f)] private float footstepsVolume = 1f;
    [SerializeField] private AudioClip falling;
    [SerializeField, Range(0f, 1f)] private float fallingVolume = 1f;
    [SerializeField] private AudioClip climbing;
    [SerializeField, Range(0f, 1f)] private float climbingVolume = 1f;
    [SerializeField] private AudioClip pickup;
    [SerializeField, Range(0f, 1f)] private float pickupVolume = 1f;
    [SerializeField] private AudioClip drop;
    [SerializeField, Range(0f, 1f)] private float dropVolume = 1f;
    [SerializeField] private AudioClip water;
    [SerializeField, Range(0f, 1f)] private float waterVolume = 1f;
    [SerializeField] private AudioClip respawn;
    [SerializeField, Range(0f, 1f)] private float respawnVolume = 1f;

    [Header("Interactions")]
    [SerializeField] private AudioClip platePressed;
    [SerializeField, Range(0f, 1f)] private float platePressedVolume = 1f;
    [SerializeField] private AudioClip plateReleased;
    [SerializeField, Range(0f, 1f)] private float plateReleasedVolume = 1f;
    [SerializeField] private AudioClip buttonPressed;
    [SerializeField, Range(0f, 1f)] private float buttonPressedVolume = 1f;
    [SerializeField] private AudioClip buttonReleased;
    [SerializeField, Range(0f, 1f)] private float buttonReleasedVolume = 1f;

    [Header("Laser")]
    [SerializeField] private AudioClip laserLoop;
    [SerializeField, Range(0f, 1f)] private float laserLoopVolume = 1f;
    [SerializeField] private AudioClip laserReceived;
    [SerializeField, Range(0f, 1f)] private float laserReceivedVolume = 1f;

    [Header("Environment")]
    [SerializeField] private AudioClip floorMovement;
    [SerializeField, Range(0f, 1f)] private float floorMovementVolume = 1f;
    [SerializeField] private AudioClip doorOpening;
    [SerializeField, Range(0f, 1f)] private float doorOpeningVolume = 1f;
    [SerializeField] private AudioClip flaskClosing;
    [SerializeField, Range(0f, 1f)] private float flaskClosingVolume = 1f;
    [SerializeField] private AudioClip flaskOpening;
    [SerializeField, Range(0f, 1f)] private float flaskOpeningVolume = 1f;
    [SerializeField] private AudioClip rebuilding;
    [SerializeField, Range(0f, 1f)] private float rebuildingVolume = 1f;

    [Header("Music")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private BackgroundMusicTrack mainMenuMusic = new BackgroundMusicTrack();
    [SerializeField, Min(0f)] private float levelMusicStartDelay;
    [SerializeField, Min(0f)] private float levelMusicPause = 10f;
    [SerializeField] private BackgroundMusicTrack[] levelMusic;

    public static GameAudioClips Instance
    {
        get
        {
            if (instance == null)
                instance = FindFirstObjectByType<GameAudioClips>();

            return instance;
        }
    }

    public AudioClip[] Footsteps => footsteps;
    public float FootstepsVolume => SafeVolume(footstepsVolume);
    public AudioClip Falling => falling;
    public float FallingVolume => SafeVolume(fallingVolume);
    public AudioClip Climbing => climbing;
    public float ClimbingVolume => SafeVolume(climbingVolume);
    public AudioClip Pickup => pickup;
    public float PickupVolume => SafeVolume(pickupVolume);
    public AudioClip Drop => drop;
    public float DropVolume => SafeVolume(dropVolume);
    public AudioClip Water => water;
    public float WaterVolume => SafeVolume(waterVolume);
    public AudioClip Respawn => respawn;
    public float RespawnVolume => SafeVolume(respawnVolume);
    public AudioClip PlatePressed => platePressed;
    public float PlatePressedVolume => SafeVolume(platePressedVolume);
    public AudioClip PlateReleased => plateReleased;
    public float PlateReleasedVolume => SafeVolume(plateReleasedVolume);
    public AudioClip ButtonPressed => buttonPressed;
    public float ButtonPressedVolume => SafeVolume(buttonPressedVolume);
    public AudioClip ButtonReleased => buttonReleased;
    public float ButtonReleasedVolume => SafeVolume(buttonReleasedVolume);
    public AudioClip LaserLoop => laserLoop;
    public float LaserLoopVolume => SafeVolume(laserLoopVolume);
    public AudioClip LaserReceived => laserReceived;
    public float LaserReceivedVolume => SafeVolume(laserReceivedVolume);
    public AudioClip FloorMovement => floorMovement;
    public float FloorMovementVolume => SafeVolume(floorMovementVolume);
    public AudioClip DoorOpening => doorOpening;
    public float DoorOpeningVolume => SafeVolume(doorOpeningVolume);
    public AudioClip FlaskClosing => flaskClosing;
    public float FlaskClosingVolume => SafeVolume(flaskClosingVolume);
    public AudioClip FlaskOpening => flaskOpening;
    public float FlaskOpeningVolume => SafeVolume(flaskOpeningVolume);
    public AudioClip Rebuilding => rebuilding;
    public float RebuildingVolume => SafeVolume(rebuildingVolume);
    public string MainMenuSceneName => string.IsNullOrWhiteSpace(mainMenuSceneName)
        ? "MainMenu"
        : mainMenuSceneName.Trim();
    public BackgroundMusicTrack MainMenuMusic => mainMenuMusic;
    public float LevelMusicStartDelay => float.IsNaN(levelMusicStartDelay) ||
                                         float.IsInfinity(levelMusicStartDelay)
        ? 0f
        : Mathf.Clamp(levelMusicStartDelay, 0f, 600f);
    public float LevelMusicPause => float.IsNaN(levelMusicPause) ||
                                    float.IsInfinity(levelMusicPause)
        ? 10f
        : Mathf.Clamp(levelMusicPause, 0f, 600f);
    public BackgroundMusicTrack[] LevelMusic => levelMusic;

    private void Awake()
    {
        instance = this;
        // Audio settings are authored on the player, which belongs to this scene.
        if (musicController == null)
        {
            var musicRoot = new GameObject("Background Music");
            DontDestroyOnLoad(musicRoot);
            musicController = musicRoot.AddComponent<BackgroundMusicController>();
        }
        musicController.Configure(this);
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private static float SafeVolume(float value)
    {
        if (float.IsNaN(value) || float.IsInfinity(value))
            return 1f;

        return Mathf.Clamp01(value);
    }
}
