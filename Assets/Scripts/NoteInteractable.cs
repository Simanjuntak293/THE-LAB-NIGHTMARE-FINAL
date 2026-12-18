using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class NoteInteractable : MonoBehaviour, IInteractable
{
    [Header("Prompt Settings")]
    [SerializeField] private string interactPrompt = "Tekan E untuk Membaca Catatan";

    [Header("Isi Catatan / Log Medis")]
    [SerializeField] private string judulCatatan = "Catatan Log Medis #01";
    [TextArea(4, 10)]
    [SerializeField] private string isiCatatan = "Pukul 02:14 - Mahasiswa ditemukan kolaps akibat kelelahan di meja Lab Komputer. Kode akses ruang server: 0214.";

    [Header("Referensi UI Panel")]
    [SerializeField] private GameObject noteUIPanel;
    [SerializeField] private TextMeshProUGUI judulText;
    [SerializeField] private TextMeshProUGUI isiText;

    private bool isReading = false;
    private float waktuBuka = 0f;
    // script Player yang dimatikan selama membaca (gerak, lihat sekitar, lari, dll.) lalu dihidupkan lagi saat ditutup
    private readonly List<Behaviour> dibekukan = new List<Behaviour>();

    /// true selama ada catatan yang sedang dibaca (dipakai Interactor untuk menyembunyikan teks prompt "Tekan E")
    public static bool SedangMembaca { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatis() { SedangMembaca = false; _frameTutup = -10; }   // aman walau Domain Reload dimatikan

    private static int _frameTutup = -10;
    /// true selama catatan dibaca atau baru ditutup di frame ini -> PauseMenu tidak membuka menu pause saat Esc dipakai menutup catatan
    public static bool MenahanEsc { get { return SedangMembaca || _frameTutup >= Time.frameCount - 1; } }
    [Tooltip("Petunjuk menutup yang ditampilkan di bawah isi catatan (kosongkan jika tidak perlu)")]
    [SerializeField] private string petunjukTutup = "<size=80%><color=#BBBBBB><i>[E] / [Esc] Tutup catatan</i></color></size>";

    public string GetInteractPrompt()
    {
        return isReading ? "Tekan E untuk Menutup Catatan" : interactPrompt;
    }

    public void Interact()
    {
        if (!isReading && Time.timeScale > 0f)   // tidak membuka catatan saat game di-pause
        {
            OpenNote();
        }
    }

    private void Update()
    {
        // tertangkap satpam / ending saat sedang membaca: tutup catatan tanpa menghidupkan Player lagi
        if (isReading && GameManager.SudahBerakhir) { TutupTanpaLanjut(); return; }

        // Tekan E (atau Esc) untuk menutup catatan (diberi jeda 0.2 detik agar tidak langsung tertutup saat baru dibuka)
        if (isReading && Time.unscaledTime - waktuBuka > 0.2f && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape)))
        {
            CloseNote();
        }
    }

    public void OpenNote()
    {
        if (noteUIPanel == null) return;

        isReading = true;
        waktuBuka = Time.unscaledTime;

        if (judulText != null) judulText.text = judulCatatan;
        if (isiText != null) isiText.text = string.IsNullOrEmpty(petunjukTutup) ? isiCatatan : isiCatatan + "\n\n" + petunjukTutup;
        SedangMembaca = true;

        noteUIPanel.SetActive(true);
        BekukanPemain();

        // Munculkan kursor jika pemain ingin mengklik tombol Tutup di layar
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDisable()
    {
        if (isReading) { isReading = false; SedangMembaca = false; LepaskanPemain(); }
    }

    // Player diam selama catatan terbuka (tidak bisa jalan, lari, lompat, atau menoleh)
    private void BekukanPemain()
    {
        dibekukan.Clear();
        var pemain = GameObject.FindWithTag("Player");
        if (pemain == null) return;
        foreach (var b in pemain.GetComponentsInChildren<Behaviour>(true))
        {
            if (b == null || !b.enabled) continue;
            var t = b.GetType();
            string ns = t.Namespace ?? "";
            // komponen bawaan Unity (Camera, AudioSource, Light, Cinemachine) tetap jalan, kecuali input mouse Cinemachine
            if (ns.StartsWith("Unity") && !t.Name.Contains("InputAxisController")) continue;
            b.enabled = false;
            dibekukan.Add(b);
        }
    }

    private void LepaskanPemain()
    {
        if (!GameManager.SudahBerakhir)
            foreach (var b in dibekukan) if (b != null) b.enabled = true;
        dibekukan.Clear();
    }

    private void TutupTanpaLanjut()
    {
        isReading = false;
        SedangMembaca = false;
        _frameTutup = Time.frameCount;
        if (noteUIPanel != null) noteUIPanel.SetActive(false);
        dibekukan.Clear();
    }

    public void CloseNote()
    {
        if (noteUIPanel == null) return;

        isReading = false;
        SedangMembaca = false;
        _frameTutup = Time.frameCount;
        noteUIPanel.SetActive(false);
        LepaskanPemain();

        // Kembalikan kursor ke mode gameplay FPS
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }
}