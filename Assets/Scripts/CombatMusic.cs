using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class CombatMusic : MonoBehaviour {
    [SerializeField] private WaveSpawner waves;
    [SerializeField] private AudioClip battleLoop;
    private AudioSource music;
    void Awake() {
        music = GetComponent<AudioSource>();
        music.playOnAwake = false;
        music.Stop();
        music.loop = true;
        music.spatialBlend = 0f;
        music.volume = 0.23f;
        music.clip = battleLoop;
    }
    void Update() {
        var gm = GameManager.Instance;
        if (!waves || !waves.enabled || !battleLoop || !gm || gm.IsGameOver || waves.IsPreparing) {
            if (music.isPlaying || (music.clip && music.timeSamples != 0)) music.Stop();
            return;
        }
        if (gm.IsPaused) { if (music.isPlaying) music.Pause(); return; }
        if (!music.isPlaying) {
            music.UnPause();
            if (!music.isPlaying) music.Play();
        }
    }
}
