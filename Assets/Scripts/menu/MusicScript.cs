using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MusicScript : MonoBehaviour
{
    private static MusicScript activePlayer;

    [SerializeField] private AudioClip[] songs;

    private AudioSource musicSource;
    private int currentSongIndex = -1;

    public static MusicScript ActivePlayer => activePlayer;

    private void Awake()
    {
        musicSource = GetComponent<AudioSource>();
        if (activePlayer != null && activePlayer != this)
        {
            enabled = false;
            return;
        }

        activePlayer = this;
        DontDestroyOnLoad(gameObject);
        musicSource.loop = false;
        SetVolume(GameAudioSettings.MusicVolume);
    }

    private void Start()
    {
        if (activePlayer != this)
        {
            return;
        }

        PlayNextSong();
    }

    private void Update()
    {
        if (activePlayer != this)
        {
            return;
        }

        if (!musicSource.isPlaying)
        {
            PlayNextSong();
        }
    }

    private void OnDestroy()
    {
        if (activePlayer == this)
        {
            activePlayer = null;
        }
    }

    public void SetVolume(float volume)
    {
        if (activePlayer != null && activePlayer != this)
        {
            activePlayer.SetVolume(volume);
            return;
        }

        if (musicSource != null)
        {
            musicSource.volume = Mathf.Clamp01(volume);
        }
    }

    public void SkipSong()
    {
        if (activePlayer != null && activePlayer != this)
        {
            activePlayer.SkipSong();
            return;
        }

        PlayNextSong();
    }

    public void PlayPreviousSong()
    {
        if (activePlayer != null && activePlayer != this)
        {
            activePlayer.PlayPreviousSong();
            return;
        }

        PlaySong(-1);
    }

    private void PlayNextSong()
    {
        PlaySong(1);
    }

    private void PlaySong(int direction)
    {
        if (songs == null || songs.Length == 0)
        {
            Debug.LogWarning("No background songs have been assigned.", this);
            enabled = false;
            return;
        }

        if (direction < 0 && currentSongIndex < 0)
        {
            currentSongIndex = 0;
        }

        for (int i = 0; i < songs.Length; i++)
        {
            currentSongIndex = (currentSongIndex + direction + songs.Length) % songs.Length;
            if (songs[currentSongIndex] == null)
            {
                continue;
            }

            musicSource.clip = songs[currentSongIndex];
            musicSource.Play();
            return;
        }

        Debug.LogWarning("The background song list contains no valid audio clips.", this);
        enabled = false;
    }
}
