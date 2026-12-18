using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// TOKO di Menu Utama - SIMULASI PEMBAYARAN via MIDTRANS SANDBOX (tidak ada uang sungguhan).
/// Item yang dibeli (ItemToko: Jimat, Detektor, Sepatu Senyap, Senter LED, Botol Minum, Warna Senter)
/// benar-benar aktif di dalam game. Edisi Premium TIDAK dijual di sini (hanya di itch.io).
/// Terpasang otomatis: tombol "TOKO" disisipkan di atas tombol KELUAR di Menu Utama.
public class TokoSimulasi : MonoBehaviour
{
    const string URL_ITCH = "https://flevbel.itch.io/the-lab-nightmare";

    // ------------------------------------------------------------------ konfigurasi Midtrans Sandbox
    const string MIDTRANS_KEY_NAME = "brian";
    const string MIDTRANS_SERVER_KEY = "SB-Mid-server-Gbt32HBjPGOm_GQt2~VBMWGn";
    const string MIDTRANS_SNAP_URL = "https://app.sandbox.midtrans.com/snap/v1/transactions";
    const string MIDTRANS_STATUS_URL = "https://api.sandbox.midtrans.com/v2/{0}/status";
    const string MIDTRANS_SIMULATOR_URL = "https://simulator.sandbox.midtrans.com/";

    // ------------------------------------------------------------------ pemasangan otomatis
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Daftar()
    {
        SceneManager.sceneLoaded -= SaatSceneDimuat; SceneManager.sceneLoaded += SaatSceneDimuat;
        Pasang();
    }
    static void SaatSceneDimuat(Scene s, LoadSceneMode m) { Pasang(); }

    static void Pasang()
    {
        var keluar = GameObject.Find("Tombol_KELUAR");
        if (!keluar || GameObject.Find("Tombol_TOKO")) return;
        if (UnityEngine.Object.FindAnyObjectByType<MainMenu>() == null) return; // hanya di Menu Utama
        var toko = new GameObject("Toko_Simulasi").AddComponent<TokoSimulasi>();

        var rK = keluar.GetComponent<RectTransform>();
        var baru = Instantiate(keluar, keluar.transform.parent);
        baru.name = "Tombol_TOKO";
        baru.transform.SetSiblingIndex(keluar.transform.GetSiblingIndex());
        baru.GetComponent<RectTransform>().anchoredPosition = rK.anchoredPosition;
        rK.anchoredPosition += new Vector2(0, -92f);
        var label = baru.GetComponentInChildren<TMP_Text>(true);
        if (label) { label.text = "TOKO"; label.richText = true; }
        var b = baru.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent(); // buang aksi KELUAR hasil salinan
        b.onClick.AddListener(toko.Buka);
        var bK = keluar.GetComponent<Button>();
        var atas = bK.navigation.selectOnUp;
        var nB = b.navigation; nB.mode = Navigation.Mode.Explicit; nB.selectOnUp = atas; nB.selectOnDown = bK; b.navigation = nB;
        var nK = bK.navigation; nK.selectOnUp = b; bK.navigation = nK;
        if (atas) { var nA = atas.navigation; nA.selectOnDown = b; atas.navigation = nA; }
        toko._label = label;
    }

    // ------------------------------------------------------------------ data
    class Metode
    {
        public string nama, ket; public float cashback; public bool qr, poin;
        public Metode(string nama, string ket, float cashback, bool qr = false, bool poin = false)
        { this.nama = nama; this.ket = ket; this.cashback = cashback; this.qr = qr; this.poin = poin; }
    }
    static readonly Metode[] METODE =
    {
        new Metode("Tukar Poin Nightmare", "Bayar pakai poin (didapat gratis dari Hadiah Harian & menamatkan game)", 0f, poin: true),
        new Metode("QRIS (Midtrans Sandbox)", "Bayar lewat Midtrans Sandbox · Cashback 10%", 0.10f, qr: true),
        new Metode("Dompet Digital (Midtrans Sandbox)", "GoPay / ShopeePay Sandbox · Cashback 10%", 0.10f),
        new Metode("Transfer Bank / Virtual Account", "BCA / BNI / BRI / Mandiri Sandbox · Cashback 5%", 0.05f),
        new Metode("Bayar di Minimarket (Midtrans Sandbox)", "Indomaret / Alfamart Sandbox · Cashback 5%", 0.05f),
    };
    static readonly Dictionary<string, float> KODE = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase)
    { { "ITK2026", 0.5f }, { "LABNIGHTMARE", 0.3f }, { "MAHASISWA", 1.0f } };

    const int HARGA_BUNDEL = 15000, POIN_BUNDEL = 3500, POIN_HARIAN = 250, POIN_SAMBUTAN = 1000;

    // ------------------------------------------------------------------ status
    enum Tab { Toko, Tasku, Hadiah }
    enum Layar { Tutup, Daftar, Metode, Ringkasan, Proses, Berhasil }
    Tab _tab = Tab.Toko; Layar _layar = Layar.Tutup;
    string _pesanan = ""; // id item, atau "bundel"
    int _metode = -1;
    string _kode = "", _kodeAktif = "", _pesanKode = "", _noTrx = "";
    string _redirectUrl = "", _statusMidtrans = "";
    bool _sedangMemuat = false, _midtransError = false;
    EventSystem _es; TMP_Text _label;
    bool Bundel => _pesanan == "bundel";

    void Start()
    {
        if (PlayerPrefs.GetInt("TokoSambutan", 0) == 0) { PlayerPrefs.SetInt("TokoSambutan", 1); ItemToko.Poin += POIN_SAMBUTAN; }
        PerbaruiLabel();
    }
    void PerbaruiLabel() { if (_label) _label.text = AdaHadiah ? "TOKO <color=#E02020>●</color>" : "TOKO"; }

    public void Buka()
    {
        _tab = Tab.Toko; _layar = Layar.Daftar; _pesanan = ""; _metode = -1; _kode = _kodeAktif = _pesanKode = "";
        if (_es == null) _es = EventSystem.current;
        if (_es) _es.enabled = false; // menu di belakang tidak bisa diklik
    }
    void Tutup() { StopAllCoroutines(); _sedangMemuat = false; _layar = Layar.Tutup; if (_es) _es.enabled = true; PerbaruiLabel(); }

    void Update()
    {
        if (_layar == Layar.Tutup) return;
        if (Input.GetKeyDown(KeyCode.Escape)) Mundur();
    }
    void Mundur()
    {
        if (_layar == Layar.Daftar || _layar == Layar.Berhasil) Tutup();
        else if (_layar == Layar.Metode) _layar = Layar.Daftar;
        else if (_layar == Layar.Ringkasan) _layar = Layar.Metode;
        else if (_layar == Layar.Proses && !_sedangMemuat) { StopAllCoroutines(); _layar = Layar.Ringkasan; }
    }

    // ------------------------------------------------------------------ harga (menguntungkan pemain)
    static int NormalBundel { get { int n = 0; foreach (var id in ItemToko.BUNDEL) n += ItemToko.Cari(id).normal; return n; } }
    static int HargaItem(ItemToko.Info i) => i.id == ItemToko.PromoHariIni ? i.promo / 2 : i.promo;
    static int PoinItem(ItemToko.Info i) => i.id == ItemToko.PromoHariIni ? i.poin / 2 : i.poin;
    int Normal => Bundel ? NormalBundel : ItemToko.Cari(_pesanan).normal;
    int Harga => Bundel ? HARGA_BUNDEL : HargaItem(ItemToko.Cari(_pesanan));
    int PoinHarga => Bundel ? POIN_BUNDEL : PoinItem(ItemToko.Cari(_pesanan));
    float DiskonKode { get { float d; return KODE.TryGetValue(_kodeAktif, out d) ? d : 0f; } }
    bool PakaiPoin => _metode >= 0 && METODE[_metode].poin;
    int Total => PakaiPoin ? 0 : Mathf.Max(0, Harga - Mathf.RoundToInt(Harga * DiskonKode));
    int Cashback => _metode < 0 || PakaiPoin ? 0 : Mathf.RoundToInt(Total * METODE[_metode].cashback);
    int BonusPoin => PakaiPoin ? 0 : Mathf.Max(200, Normal / 50);
    int Hemat => Normal - Total + Cashback;
    string NamaPesanan => Bundel ? "BUNDEL SURVIVAL (6 item)" : ItemToko.Cari(_pesanan).nama;

    static string Rp(int x) => "Rp" + x.ToString("#,0").Replace(',', '.');
    static string P(int x) => x.ToString("#,0").Replace(',', '.') + " poin";
    static string Hari => DateTime.Now.ToString("yyyyMMdd");
    static bool AdaHadiah => PlayerPrefs.GetString("TokoHadiahHarian", "") != Hari;
    static int JumlahPunya() { int n = 0; foreach (var i in ItemToko.SEMUA) if (ItemToko.Punya(i.id)) n++; return n; }

    void Pesan(string id) { _pesanan = id; _metode = -1; _kodeAktif = _kode = _pesanKode = ""; _layar = Layar.Metode; }

    void Selesai()
    {
        if (PakaiPoin) ItemToko.Poin -= PoinHarga;
        if (Bundel) foreach (var id in ItemToko.BUNDEL) ItemToko.Berikan(id);
        else ItemToko.Berikan(_pesanan);
        ItemToko.Poin += BonusPoin;
        _layar = Layar.Berhasil;
    }

    // ------------------------------------------------------------------ integrasi Midtrans Sandbox API
    string BuatHeaderAuth()
    {
        return "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes(MIDTRANS_SERVER_KEY.Trim() + ":"));
    }

    IEnumerator BuatTransaksiMidtrans()
    {
        _sedangMemuat = true;
        _midtransError = false;
        _redirectUrl = "";
        _statusMidtrans = "Menghubungkan ke Midtrans Sandbox...";

        string namaAman = NamaPesanan.Length > 50 ? NamaPesanan.Substring(0, 50) : NamaPesanan;

        var payload = new MidtransSnapReq
        {
            transaction_details = new MidtransTrxDetail
            {
                order_id = _noTrx,
                gross_amount = Total
            },
            item_details = new MidtransItemDetail[]
            {
                new MidtransItemDetail
                {
                    id = string.IsNullOrEmpty(_pesanan) ? "ITEM-01" : _pesanan,
                    price = Total,
                    quantity = 1,
                    name = namaAman
                }
            },
            customer_details = new MidtransCustomerDetail
            {
                first_name = MIDTRANS_KEY_NAME,
                email = "player@thelabnightmare.test"
            }
        };

        byte[] bodyRaw = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

        using (var req = new UnityWebRequest(MIDTRANS_SNAP_URL, "POST"))
        {
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Authorization", BuatHeaderAuth());
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Accept", "application/json");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var res = JsonUtility.FromJson<MidtransSnapRes>(req.downloadHandler.text);
                if (!string.IsNullOrEmpty(res.redirect_url))
                {
                    _redirectUrl = res.redirect_url;
                    _statusMidtrans = "Halaman pembayaran Midtrans Sandbox sudah dibuka di browser.\n" +
                                      "1. Pilih metode & selesaikan di halaman Midtrans / Simulator.\n" +
                                      "2. Kembali ke game lalu klik tombol CEK STATUS PEMBAYARAN.";
                    Application.OpenURL(_redirectUrl);
                }
                else
                {
                    _midtransError = true;
                    _statusMidtrans = "Gagal menerima tautan pembayaran dari Midtrans.";
                }
            }
            else
            {
                _midtransError = true;
                Debug.LogError($"[TokoSimulasi - Midtrans Error {req.responseCode}] {req.error} | {req.downloadHandler.text}");
                _statusMidtrans = $"Gagal menghubungi Midtrans Sandbox (HTTP {req.responseCode}).\n" +
                                  "Pastikan internet aktif dan API Key Sandbox masih valid. Cek Console Unity untuk detail.";
            }
        }

        _sedangMemuat = false;
    }

    IEnumerator CekStatusMidtrans()
    {
        if (string.IsNullOrEmpty(_noTrx)) yield break;

        _sedangMemuat = true;
        _statusMidtrans = "Mengecek status pembayaran ke Midtrans Sandbox...";

        string url = string.Format(MIDTRANS_STATUS_URL, _noTrx);
        using (var req = UnityWebRequest.Get(url))
        {
            req.SetRequestHeader("Authorization", BuatHeaderAuth());
            req.SetRequestHeader("Accept", "application/json");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                var res = JsonUtility.FromJson<MidtransStatusRes>(req.downloadHandler.text);
                string st = res.transaction_status ?? "";

                if (st == "settlement" || st == "capture")
                {
                    _sedangMemuat = false;
                    Selesai();
                    yield break;
                }
                else if (st == "pending")
                {
                    _statusMidtrans = "Status masih PENDING.\nSelesaikan dulu pembayaran menggunakan nomor VA / QR di Simulator Midtrans, lalu cek lagi.";
                }
                else if (st == "expire" || st == "cancel" || st == "deny")
                {
                    _statusMidtrans = "Transaksi dibatalkan / kedaluwarsa (" + st + "). Silakan kembali dan buat pesanan baru.";
                }
                else
                {
                    _statusMidtrans = "Status saat ini: " + (string.IsNullOrEmpty(st) ? "Belum dipilih di halaman Snap." : st);
                }
            }
            else
            {
                Debug.LogWarning($"[TokoSimulasi - Status {req.responseCode}] {req.downloadHandler.text}");
                _statusMidtrans = "Transaksi belum diproses di halaman Midtrans (kode " + req.responseCode + ").\n" +
                                  "Pastikan kamu sudah memilih metode pembayaran di browser terlebih dahulu.";
            }
        }

        _sedangMemuat = false;
    }

    [Serializable] class MidtransTrxDetail { public string order_id; public int gross_amount; }
    [Serializable] class MidtransItemDetail { public string id; public int price; public int quantity; public string name; }
    [Serializable] class MidtransCustomerDetail { public string first_name; public string email; }
    [Serializable] class MidtransSnapReq { public MidtransTrxDetail transaction_details; public MidtransItemDetail[] item_details; public MidtransCustomerDetail customer_details; }
    [Serializable] class MidtransSnapRes { public string token; public string redirect_url; }
    [Serializable] class MidtransStatusRes { public string transaction_status; public string status_code; }

    // ------------------------------------------------------------------ gaya (OnGUI, acuan 1920x1080)
    GUIStyle sJudul, sTeks, sKecil, sTombol, sTombolAktif, sKotak, sHarga, sCoret, sMerah, sHijau, sEmas, sTengah, sIkon;
    Texture2D tGelap, tKartu, tMerah, tPutih, tHitam, tHijau, tEmas;
    static readonly Color MERAH = new Color(0.86f, 0.12f, 0.12f), HIJAU = new Color(0.3f, 0.85f, 0.45f), EMAS = new Color(1f, 0.8f, 0.25f);
    static Texture2D W(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

    void Gaya()
    {
        if (sJudul != null) return;
        tGelap = W(new Color(0, 0, 0, 0.85f)); tKartu = W(new Color(0.08f, 0.08f, 0.1f, 0.98f));
        tMerah = W(MERAH); tPutih = W(Color.white); tHitam = W(Color.black); tHijau = W(new Color(0.1f, 0.42f, 0.2f)); tEmas = W(new Color(0.45f, 0.32f, 0.04f));
        sJudul = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold }; sJudul.normal.textColor = MERAH;
        sTeks = new GUIStyle(GUI.skin.label) { fontSize = 25, wordWrap = true, richText = true }; sTeks.normal.textColor = new Color(0.88f, 0.88f, 0.9f);
        sKecil = new GUIStyle(sTeks) { fontSize = 20 }; sKecil.normal.textColor = new Color(0.64f, 0.64f, 0.68f);
        sHarga = new GUIStyle(sTeks) { fontSize = 32, fontStyle = FontStyle.Bold, wordWrap = false }; sHarga.normal.textColor = Color.white;
        sCoret = new GUIStyle(sKecil) { wordWrap = false };
        sMerah = new GUIStyle(sTeks) { fontStyle = FontStyle.Bold }; sMerah.normal.textColor = MERAH;
        sHijau = new GUIStyle(sTeks) { fontStyle = FontStyle.Bold }; sHijau.normal.textColor = HIJAU;
        sEmas = new GUIStyle(sTeks) { fontStyle = FontStyle.Bold }; sEmas.normal.textColor = EMAS;
        sTengah = new GUIStyle(sKecil) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false }; sTengah.normal.textColor = Color.white;
        sIkon = new GUIStyle(GUI.skin.label) { fontSize = 50, alignment = TextAnchor.MiddleCenter }; sIkon.normal.textColor = EMAS;
        sTombol = new GUIStyle(GUI.skin.button) { fontSize = 23, fontStyle = FontStyle.Bold, richText = true };
        sTombol.normal.background = W(new Color(0.18f, 0.18f, 0.21f)); sTombol.hover.background = tMerah; sTombol.active.background = tMerah;
        sTombol.normal.textColor = sTombol.hover.textColor = sTombol.active.textColor = Color.white;
        sTombolAktif = new GUIStyle(sTombol); sTombolAktif.normal.background = tMerah;
        sKotak = new GUIStyle(GUI.skin.box); sKotak.normal.background = W(new Color(0.13f, 0.13f, 0.16f));
    }

    void OnGUI()
    {
        if (_layar == Layar.Tutup) return;
        Gaya();
        GUI.depth = -50;
        float s = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), tGelap);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1920 * s) / 2, (Screen.height - 1080 * s) / 2, 0), Quaternion.identity, new Vector3(s, s, 1));

        var k = new Rect(200, 60, 1520, 960);
        GUI.DrawTexture(k, tKartu); GUI.DrawTexture(new Rect(k.x, k.y, k.width, 6), tMerah);
        GUI.Label(new Rect(k.x + 50, k.y + 22, 200, 64), "TOKO", sJudul);
        GUI.Label(new Rect(k.x + 230, k.y + 38, 600, 40), "<color=#FFCC40>◆ " + P(ItemToko.Poin) + "</color>", sTeks);
        var pita = new Rect(k.xMax - 600, k.y + 30, 550, 44); GUI.DrawTexture(pita, tMerah);
        GUI.Label(pita, "MIDTRANS SANDBOX · simulasi pembayaran", sTengah);

        if (_layar == Layar.Daftar)
        {
            string[] nama = { "TOKO", "TASKU (" + JumlahPunya() + ")", "HADIAH" + (AdaHadiah ? "  ●" : "") };
            for (int i = 0; i < 3; i++)
                if (GUI.Button(new Rect(k.x + 50 + i * 270, k.y + 95, 255, 52), nama[i], (int)_tab == i ? sTombolAktif : sTombol)) _tab = (Tab)i;
        }
        var isi = new Rect(k.x + 50, k.y + 165, k.width - 100, k.height - 255);
        switch (_layar)
        {
            case Layar.Daftar: if (_tab == Tab.Toko) Katalog(isi); else if (_tab == Tab.Tasku) Tasku(isi); else Hadiah(isi); break;
            case Layar.Metode: PilihMetode(isi); break;
            case Layar.Ringkasan: Ringkasan(isi); break;
            case Layar.Proses: Proses(isi); break;
            case Layar.Berhasil: Berhasil(isi); break;
        }
        var bawah = new Rect(k.x + 50, k.yMax - 76, 240, 54);
        if (_layar != Layar.Proses && GUI.Button(bawah, _layar == Layar.Daftar || _layar == Layar.Berhasil ? "TUTUP" : "KEMBALI", sTombol)) Mundur();
        GUI.Label(new Rect(bawah.xMax + 30, bawah.y + 14, 1100, 30), "Esc = kembali  ·  Item TOKO aktif di dalam game  ·  Edisi Premium asli hanya di itch.io", sKecil);
        GUI.matrix = Matrix4x4.identity;
    }

    void Coret(Rect r, string teks)
    {
        GUI.Label(r, teks, sCoret);
        GUI.DrawTexture(new Rect(r.x, r.y + r.height / 2, sCoret.CalcSize(new GUIContent(teks)).x, 2), tPutih);
    }

    // ------------------------------------------------------------------ tab TOKO
    void Katalog(Rect r)
    {
        var promo = ItemToko.Cari(ItemToko.PromoHariIni);
        var sp = new Rect(r.x, r.y, r.width, 118);
        GUI.DrawTexture(sp, tEmas);
        GUI.Label(new Rect(sp.x + 25, sp.y + 10, 900, 40), "★ BUNDEL SURVIVAL - semua 6 item sekaligus", sEmas);
        Coret(new Rect(sp.x + 25, sp.y + 64, 140, 32), Rp(NormalBundel));
        GUI.Label(new Rect(sp.x + 165, sp.y + 54, 520, 50), Rp(HARGA_BUNDEL) + "  <color=#7CF09A>(-" + Mathf.RoundToInt(100f - 100f * HARGA_BUNDEL / NormalBundel) + "%)</color>", sHarga);
        GUI.Label(new Rect(sp.x + 600, sp.y + 62, 400, 40), "atau tukar " + P(POIN_BUNDEL), sKecil);
        bool semua = true; foreach (var id in ItemToko.BUNDEL) if (!ItemToko.Punya(id)) semua = false;
        if (semua) GUI.Label(new Rect(sp.xMax - 320, sp.y + 38, 300, 44), "Sudah lengkap ✓", sHijau);
        else if (GUI.Button(new Rect(sp.xMax - 320, sp.y + 30, 295, 58), "AMBIL BUNDEL", sTombolAktif)) Pesan("bundel");

        GUI.Label(new Rect(r.x, r.y + 128, r.width, 34), "» PROMO HARI INI: <b>" + promo.nama + "</b> diskon tambahan 50% (berganti setiap hari)", sHijau);

        float w = (r.width - 40) / 3f, h = 250;
        for (int n = 0; n < ItemToko.SEMUA.Length; n++)
        {
            var i = ItemToko.SEMUA[n];
            var c = new Rect(r.x + (n % 3) * (w + 20), r.y + 172 + (n / 3) * (h + 14), w, h);
            bool promoIni = i.id == promo.id;
            GUI.Box(c, GUIContent.none, sKotak);
            GUI.DrawTexture(new Rect(c.x, c.y, 5, c.height), promoIni ? tEmas : tMerah);
            GUI.Label(new Rect(c.x + 10, c.y + 8, 70, 70), i.ikon, sIkon);
            GUI.Label(new Rect(c.x + 85, c.y + 12, c.width - 210, 34), i.nama, sMerah);
            GUI.Label(new Rect(c.x + 85, c.y + 44, c.width - 210, 26), i.kategori + (promoIni ? "  · <color=#FFCC40>PROMO HARI INI</color>" : ""), sKecil);
            GUI.Label(new Rect(c.x + 18, c.y + 80, c.width - 36, 96), i.isi, sKecil);
            int harga = HargaItem(i);
            Coret(new Rect(c.x + 18, c.y + 178, 150, 28), Rp(i.normal));
            GUI.Label(new Rect(c.x + 18, c.y + 200, 220, 44), harga == 0 ? "GRATIS" : Rp(harga), sHarga);
            if (i.poin > 0) GUI.Label(new Rect(c.x + 170, c.y + 178, 200, 28), "/ " + P(PoinItem(i)), sKecil);
            var lencana = new Rect(c.xMax - 120, c.y + 14, 106, 34);
            GUI.DrawTexture(lencana, promoIni ? tEmas : tHijau);
            GUI.Label(lencana, harga == 0 ? "GRATIS" : "-" + Mathf.RoundToInt(100f - 100f * harga / i.normal) + "%", sTengah);
            if (ItemToko.Punya(i.id)) GUI.Label(new Rect(c.xMax - 190, c.y + 202, 180, 40), "Dimiliki ✓", sHijau);
            else if (GUI.Button(new Rect(c.xMax - 196, c.y + 192, 180, 48), harga == 0 ? "KLAIM" : "BELI", promoIni ? sTombolAktif : sTombol))
            {
                if (harga == 0) ItemToko.Berikan(i.id); else Pesan(i.id);
            }
        }
    }

    // ------------------------------------------------------------------ alur bayar
    void PilihMetode(Rect r)
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 40), "Pilih metode pembayaran untuk: <b>" + NamaPesanan + "</b>", sTeks);
        for (int i = 0; i < METODE.Length; i++)
        {
            var m = METODE[i];
            var b = new Rect(r.x, r.y + 56 + i * 98, r.width, 86);
            bool cukup = !m.poin || ItemToko.Poin >= PoinHarga;
            GUI.enabled = cukup;
            if (GUI.Button(b, GUIContent.none, sTombol)) { _metode = i; _layar = Layar.Ringkasan; }
            GUI.enabled = true;
            GUI.Label(new Rect(b.x + 28, b.y + 8, 900, 38), m.nama, m.poin ? sEmas : sMerah);
            string ket = m.ket;
            if (m.poin) ket = cukup ? "Butuh " + P(PoinHarga) + " · kamu punya " + P(ItemToko.Poin)
                                    : "Poin belum cukup (" + P(ItemToko.Poin) + " / " + P(PoinHarga) + ") · klaim Hadiah Harian & tamatkan game";
            GUI.Label(new Rect(b.x + 28, b.y + 46, 1100, 32), ket, sKecil);
            if (m.poin) GUI.Label(new Rect(b.xMax - 300, b.y + 24, 280, 40), "Rp0 sama sekali!", sHijau);
        }
        if (GUI.Button(new Rect(r.x, r.y + 56 + METODE.Length * 98, r.width, 58), "Lihat Edisi Premium ASLI di itch.io (kebal jatuh, kebal satpam, APAR 2x)", sTombol)) Application.OpenURL(URL_ITCH);
    }

    void Ringkasan(Rect r)
    {
        var m = METODE[_metode];
        GUI.Label(new Rect(r.x, r.y, r.width, 40), "Ringkasan - <b>" + NamaPesanan + "</b> via " + m.nama, sTeks);
        float y = r.y + 56;
        Action<string, string, GUIStyle> Baris = (a, b, st) =>
        {
            GUI.Label(new Rect(r.x, y, 650, 38), a, sTeks);
            GUI.Label(new Rect(r.x + 650, y, 560, 40), b, st ?? sTeks); y += 44;
        };
        Baris("Harga normal", Rp(Normal), null);
        if (m.poin)
        {
            Baris("Dibayar dengan poin", "- " + P(PoinHarga), sEmas);
            Baris("Sisa poin setelah ini", P(ItemToko.Poin - PoinHarga), null);
        }
        else
        {
            string ketDiskon = Bundel ? "Diskon bundel" : (_pesanan == ItemToko.PromoHariIni ? "Diskon promo + PROMO HARI INI" : "Diskon promo peluncuran");
            Baris(ketDiskon, "- " + Rp(Normal - Harga), sHijau);
            Baris("Kode promo" + (_kodeAktif != "" ? " (" + _kodeAktif.ToUpper() + ")" : ""), "- " + Rp(Harga - Total), sHijau);
            Baris("Biaya admin", "Rp0", sHijau);
        }
        GUI.DrawTexture(new Rect(r.x, y + 4, 1210, 2), tMerah); y += 16;
        Baris("TOTAL DIBAYAR (Sandbox)", Rp(Total), sHarga);
        if (!m.poin)
        {
            Baris("Cashback (simulasi)", "+ " + Rp(Cashback), sHijau);
            Baris("Bonus Poin Nightmare", "+ " + P(BonusPoin), sEmas);
        }
        Baris("Kamu hemat", Rp(Hemat), sHijau);

        if (!m.poin)
        {
            GUI.Label(new Rect(r.x, y + 18, 220, 40), "Kode promo:", sTeks);
            _kode = GUI.TextField(new Rect(r.x + 190, y + 12, 320, 48), _kode, 20, new GUIStyle(GUI.skin.textField) { fontSize = 25 });
            if (GUI.Button(new Rect(r.x + 530, y + 12, 180, 48), "PAKAI", sTombol))
            {
                if (KODE.ContainsKey(_kode.Trim())) { _kodeAktif = _kode.Trim(); _pesanKode = "Diterima: potong " + Mathf.RoundToInt(DiskonKode * 100) + "% lagi!"; }
                else _pesanKode = "Coba: ITK2026, LABNIGHTMARE, MAHASISWA";
            }
            GUI.Label(new Rect(r.x + 730, y + 18, 600, 40), _pesanKode, _kodeAktif != "" ? sHijau : sKecil);
        }
        string lbl = m.poin ? "TUKAR " + P(PoinHarga) : Total == 0 ? "KLAIM GRATIS" : "BAYAR " + Rp(Total);
        if (GUI.Button(new Rect(r.xMax - 440, r.yMax - 30, 440, 64), lbl, sTombolAktif))
        {
            _noTrx = "TLN-" + DateTimeOffset.UtcNow.ToUnixTimeSeconds() + "-" + UnityEngine.Random.Range(100, 999);
            if (m.poin || Total == 0)
            {
                Selesai();
            }
            else
            {
                _layar = Layar.Proses;
                StopAllCoroutines();
                StartCoroutine(BuatTransaksiMidtrans());
            }
        }
    }

    void Proses(Rect r)
    {
        var m = METODE[_metode];
        GUI.Label(new Rect(r.x, r.y, r.width, 44), "Pembayaran Midtrans Sandbox (Key: " + MIDTRANS_KEY_NAME + ")", sMerah);

        var kotak = new Rect(r.x, r.y + 56, r.width, 320);
        GUI.Box(kotak, GUIContent.none, sKotak);

        GUI.Label(new Rect(kotak.x + 30, kotak.y + 24, 900, 38), "Order ID : <b>" + _noTrx + "</b>", sTeks);
        GUI.Label(new Rect(kotak.x + 30, kotak.y + 68, 900, 38), "Pesanan  : " + NamaPesanan + " (" + m.nama + ")", sTeks);
        GUI.Label(new Rect(kotak.x + 30, kotak.y + 114, 900, 48), "Total    : " + Rp(Total), sHarga);
        GUI.Label(new Rect(kotak.x + 30, kotak.y + 178, kotak.width - 60, 120), _statusMidtrans, _midtransError ? sMerah : sHijau);

        GUI.enabled = !_sedangMemuat;
        float btnY = kotak.yMax + 34;

        if (!string.IsNullOrEmpty(_redirectUrl))
        {
            if (GUI.Button(new Rect(r.x, btnY, 440, 64), "CEK STATUS PEMBAYARAN", sTombolAktif))
            {
                StartCoroutine(CekStatusMidtrans());
            }
            if (GUI.Button(new Rect(r.x + 460, btnY, 390, 64), "BUKA LAGI HALAMAN BAYAR", sTombol))
            {
                Application.OpenURL(_redirectUrl);
            }
            if (GUI.Button(new Rect(r.x + 870, btnY, 350, 64), "BUKA SIMULATOR MIDTRANS", sTombol))
            {
                Application.OpenURL(MIDTRANS_SIMULATOR_URL);
            }
            if (GUI.Button(new Rect(r.x, btnY + 84, 240, 56), "BATAL", sTombol))
            {
                StopAllCoroutines();
                _layar = Layar.Ringkasan;
            }
        }
        else if (_midtransError)
        {
            if (GUI.Button(new Rect(r.x, btnY, 300, 64), "COBA LAGI", sTombolAktif))
            {
                StartCoroutine(BuatTransaksiMidtrans());
            }
            if (GUI.Button(new Rect(r.x + 320, btnY, 240, 64), "KEMBALI", sTombol))
            {
                _layar = Layar.Ringkasan;
            }
        }
        else
        {
            GUI.Label(new Rect(r.x, btnY + 12, 600, 40), "Memproses permintaan ke server Midtrans...", sKecil);
        }

        GUI.enabled = true;
    }

    void Berhasil(Rect r)
    {
        var m = METODE[_metode];
        GUI.Label(new Rect(r.x, r.y, r.width, 50), "BERHASIL! Item sudah masuk ke TASKU", new GUIStyle(sHijau) { fontSize = 34 });
        var st = new Rect(r.x, r.y + 64, 760, 470);
        GUI.Box(st, GUIContent.none, sKotak);
        float y = st.y + 20;
        Action<string, string, GUIStyle> B = (a, b, gs) =>
        {
            GUI.Label(new Rect(st.x + 25, y, 330, 34), a, sKecil);
            GUI.Label(new Rect(st.x + 350, y, 400, 36), b, gs ?? sTeks); y += 42;
        };
        B("No. transaksi", _noTrx, null);
        B("Tanggal", DateTime.Now.ToString("dd-MM-yyyy HH:mm"), null);
        B("Pesanan", NamaPesanan, null);
        B("Metode", m.nama, null);
        B("Total", m.poin ? P(PoinHarga) : Rp(Total), sHarga);
        if (!m.poin) { B("Cashback", "+ " + Rp(Cashback), sHijau); B("Bonus poin", "+ " + P(BonusPoin), sEmas); }
        B("Kamu hemat", Rp(Hemat), sHijau);
        GUI.Label(new Rect(st.x + 25, st.yMax - 48, 720, 34), "STRUK MIDTRANS SANDBOX · simulasi pembayaran", sMerah);

        var kanan = new Rect(st.xMax + 40, st.y, r.width - 800, 290);
        GUI.Label(kanan, "Item langsung aktif saat kamu bermain.\nAtur nyala/mati di tab TASKU.\n\n" +
            "<color=#9A9AA2>Transaksi ini menggunakan Midtrans Sandbox (simulasi). Edisi Premium asli tetap dijual di itch.io.</color>", sTeks);
        if (GUI.Button(new Rect(kanan.x, st.y + 300, 440, 60), "LIHAT TASKU", sTombolAktif)) { _layar = Layar.Daftar; _tab = Tab.Tasku; }
        if (GUI.Button(new Rect(kanan.x, st.y + 372, 440, 60), "BELANJA LAGI", sTombol)) { _layar = Layar.Daftar; _tab = Tab.Toko; }
    }

    // ------------------------------------------------------------------ tab TASKU (inventori)
    void Tasku(Rect r)
    {
        GUI.Label(new Rect(r.x, r.y, r.width, 36), "Item milikmu. Nyalakan / lepas sebelum bermain.", sKecil);
        float y = r.y + 46; int ada = 0;
        foreach (var i in ItemToko.SEMUA)
        {
            if (!ItemToko.Punya(i.id)) continue; ada++;
            var b = new Rect(r.x, y, r.width, 84);
            GUI.Box(b, GUIContent.none, sKotak);
            GUI.Label(new Rect(b.x + 10, b.y + 8, 70, 70), i.ikon, sIkon);
            GUI.Label(new Rect(b.x + 90, b.y + 8, 700, 36), i.nama, sMerah);
            GUI.Label(new Rect(b.x + 90, b.y + 44, 860, 32), i.isi, sKecil);
            bool on = ItemToko.Dipakai(i.id);
            if (i.id == ItemToko.WARNA && on &&
                GUI.Button(new Rect(b.xMax - 520, b.y + 16, 290, 52), "◀ " + ItemToko.NAMA_WARNA[ItemToko.PilihanWarna] + " ▶", sTombol))
                ItemToko.PilihanWarna = (ItemToko.PilihanWarna + 1) % ItemToko.NAMA_WARNA.Length;
            if (GUI.Button(new Rect(b.xMax - 210, b.y + 16, 190, 52), on ? "<color=#7CF09A>DIPAKAI</color>" : "DILEPAS", sTombol))
                ItemToko.SetPakai(i.id, !on);
            y += 94;
        }
        if (ada == 0) GUI.Label(new Rect(r.x, y + 20, r.width, 80), "Belum punya item. Klaim WARNA SENTER gratis di tab TOKO, atau ambil hadiah di tab HADIAH lalu tukarkan poinnya!", sTeks);
    }

    // ------------------------------------------------------------------ tab HADIAH
    void Hadiah(Rect r)
    {
        var a = new Rect(r.x, r.y, r.width, 150);
        GUI.Box(a, GUIContent.none, sKotak);
        GUI.Label(new Rect(a.x + 25, a.y + 15, 900, 44), "◆ HADIAH HARIAN: +" + POIN_HARIAN + " Poin Nightmare", sEmas);
        GUI.Label(new Rect(a.x + 25, a.y + 62, 1000, 60), "Kembali setiap hari untuk klaim poin gratis, lalu tukarkan dengan item tanpa bayar sepeser pun.", sKecil);
        if (AdaHadiah)
        {
            if (GUI.Button(new Rect(a.xMax - 300, a.y + 46, 270, 60), "KLAIM +" + POIN_HARIAN, sTombolAktif))
            { PlayerPrefs.SetString("TokoHadiahHarian", Hari); ItemToko.Poin += POIN_HARIAN; }
        }
        else GUI.Label(new Rect(a.xMax - 330, a.y + 56, 320, 40), "Sudah diklaim hari ini ✓", sHijau);

        float y = a.yMax + 24;
        GUI.Label(new Rect(r.x, y, r.width, 40), "Cara lain mendapat Poin Nightmare (gratis):", sTeks); y += 50;
        string[] cara =
        {
            "★ Bonus sambutan pertama kali membuka game: +" + POIN_SAMBUTAN + " poin",
            "★ Setiap mencapai ending (Victory, Game Over / Plot Twist, atau ending lain): +300 poin",
            "★ Setiap pembelian simulasi dengan uang: bonus minimal +200 poin",
            "★ Harga poin: Botol 600 · Senter 800 · Sepatu 1.000 · Detektor 1.200 · Jimat 1.500 · Bundel 3.500",
            "★ PROMO HARI INI juga memotong harga poin 50%",
        };
        foreach (var c in cara) { GUI.Label(new Rect(r.x + 10, y, r.width - 20, 36), c, sKecil); y += 40; }
    }
}