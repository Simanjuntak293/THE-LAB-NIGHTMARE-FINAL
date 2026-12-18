using UnityEngine;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(BoxCollider))]
public class SuaraRuangKelas : MonoBehaviour
{
    [Header("Pengaturan Suara Jam Kelas")]
    [Range(0f, 1f)] public float volumeMaksimal = 0.85f;
    public float kecepatanFade = 3f;
    public float jarakDengarMaksimal = 12f; // Jarak maksimal detak jam terdengar di dalam kelas

    private AudioSource _audioSource;
    private float _targetVolume = 0f;

    void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _audioSource.spatialBlend = 1f; // Full 3D agar arah suara jam terasa dari dinding kelas
        _audioSource.rolloffMode = AudioRolloffMode.Linear;
        _audioSource.minDistance = 1f;
        _audioSource.maxDistance = jarakDengarMaksimal;
        _audioSource.loop = true;
        _audioSource.playOnAwake = false;
        _audioSource.volume = 0f;

        BoxCollider col = GetComponent<BoxCollider>();
        col.isTrigger = true;
    }

    void Update()
    {
        // Ubah volume secara halus agar tidak kaget saat melewati ambang pintu
        _audioSource.volume = Mathf.MoveTowards(_audioSource.volume, _targetVolume, kecepatanFade * Time.deltaTime);

        if (_audioSource.volume > 0.01f && !_audioSource.isPlaying)
        {
            _audioSource.Play();
        }
        else if (_audioSource.volume <= 0.01f && _targetVolume == 0f && _audioSource.isPlaying)
        {
            _audioSource.Stop();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            _targetVolume = volumeMaksimal;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            _targetVolume = 0f;
        }
    }
}