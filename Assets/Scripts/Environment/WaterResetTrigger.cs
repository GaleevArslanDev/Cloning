using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class WaterResetTrigger : MonoBehaviour
{
    [SerializeField, Min(0f)] private float respawnSoundDelay = 0.25f;

    private AudioSource waterAudioSource;
    private AudioSource respawnAudioSource;
    private AudioClip waterSound;
    private AudioClip respawnSound;
    private float waterVolume = 1f;
    private float respawnVolume = 1f;

    private bool resetting;

    private void Awake()
    {
        waterAudioSource = PlayerAudioController.GetOneShotSource();
        respawnAudioSource = waterAudioSource;
        GameAudioClips audioClips = GameAudioClips.Instance;

        if (audioClips != null)
        {
            waterSound = audioClips.Water;
            respawnSound = audioClips.Respawn;
            waterVolume = audioClips.WaterVolume;
            respawnVolume = audioClips.RespawnVolume;
        }

        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryReset(other);
    }

    private void OnTriggerStay(Collider other)
    {
        // A rider can mount after the clone has already entered the trigger.
        TryReset(other);
    }

    private void TryReset(Collider other)
    {
        if (resetting)
            return;

        CloneRecorder recorder = other.GetComponentInParent<CloneRecorder>();

        if (recorder == null)
        {
            // Mounting disables the player's controller, so water may only see the clone.
            ClonePlayback clone = other.GetComponentInParent<ClonePlayback>();
            if (clone != null)
                recorder = clone.GetComponentInChildren<CloneRecorder>();
        }

        if (recorder == null)
            return;

        StartCoroutine(ResetPlayer(recorder));
    }

    private IEnumerator ResetPlayer(CloneRecorder recorder)
    {
        resetting = true;
        PlaySound(waterAudioSource, waterSound, waterVolume);
        recorder.FinishRecording();

        float delay = Mathf.Max(0f, respawnSoundDelay);

        if (delay > 0f)
            yield return new WaitForSeconds(delay);
        else
            yield return null;

        PlaySound(respawnAudioSource, respawnSound, respawnVolume);
        resetting = false;
    }

    private void OnDisable()
    {
        resetting = false;
    }

    private void PlaySound(AudioSource source, AudioClip clip, float volume)
    {
        if (source != null && clip != null)
            source.PlayOneShot(clip, volume);
    }
}
