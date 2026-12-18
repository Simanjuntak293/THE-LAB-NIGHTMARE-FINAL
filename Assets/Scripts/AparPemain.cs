using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// APAR yang sedang dibawa pemain: model di tangan kanan, tahan KLIK KIRI untuk menyemprot.
/// APAR dari dinding KOSONG - hanya bisa diisi cairan dari erlenmeyer (ErlenmeyerItem) yang tersebar di Lab Terpadu 2.
/// Erlenmeyer yang diambil disimpan (stok) dan otomatis dituang ke APAR selama masih muat.
/// Satpam (SatpamAI) yang terkena semprotan dalam jangkauan & di depan pemain akan lumpuh beberapa detik.
/// Dibuat otomatis saat pemain mengambil APAR pertama (lihat AparItem).
public class AparPemain : MonoBehaviour
{
    // maks 2 erlenmeyer (detik semprotan); Edisi Premium: 2x lipat
    public static float ISI_MAKS { get { return 8f * EdisiPremium.PengaliKapasitas; } }
    public float jangkauan = 4.5f;             // jarak semprotan (m)
    public float sudutSemprot = 24f;           // setengah sudut kerucut semprotan (derajat)
    public float lamaLumpuh = 5f;              // satpam lumpuh (detik)
    public float kerusakanPerDetik = 25f;      // nyawa monster (MonsterNyawa) berkurang selama tersemprot

    static AparPemain _ini;
    public static bool Penuh { get { return _ini != null && _ini._punyaApar; } }     // sudah membawa APAR
    public bool Membawa { get { return _punyaApar; } }
    [Tooltip("APAR (di dunia) yang sedang dibawa - muncul lagi di depan pemain saat dilepas")]
    public AparItem sumber;
    public static int StokErlenmeyer { get { return _ini != null ? _ini._stok : 0; } }

    float _isi;
    bool _punyaApar;
    int _stok; float _isiPerErlen = 4f; float _pesanKosongLagi;
    GameObject _modelPegang; Transform _tangan;
    Vector3 _rotasiTegak; float _skalaTegak = 1f; Material[] _matModel;
    ParticleSystem _semprot; Material _matSemprot;
    AudioSource _audio;
    float _awalSuara, _akhirSuara = -1f;     // potongan rekaman yang diulang saat menyemprot
    bool _menyemprot; float _cekBerikut, _cariSatpamLagi;
    readonly List<SatpamAI> _satpam = new List<SatpamAI>();
    readonly Dictionary<SatpamAI, ParticleSystem> _asapSatpam = new Dictionary<SatpamAI, ParticleSystem>();
    GUIStyle _gaya;

    public static AparPemain Pastikan()
    {
        if (_ini == null) _ini = new GameObject("AparPemain").AddComponent<AparPemain>();
        return _ini;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatis() { _ini = null; }

    void OnDestroy() { if (_ini == this) _ini = null; }

    public void Ambil(float detik, GameObject model, Material matSemprot, AudioClip suara, Material[] matModel, Vector3 rotasiTegak, float skalaTegak)
    {
        _punyaApar = true;
        _isi = Mathf.Min(ISI_MAKS, _isi + Mathf.Max(0f, detik));
        if (matSemprot) _matSemprot = matSemprot;
        if (matModel != null && matModel.Length > 0) _matModel = matModel;
        _rotasiTegak = rotasiTegak; _skalaTegak = skalaTegak > 0f ? skalaTegak : 1f;
        if (!_audio)
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.loop = true; _audio.playOnAwake = false; _audio.spatialBlend = 0f; _audio.volume = 0.55f;
        }
        if (suara) _audio.clip = suara;
        // suara asli: "Estintor" - u_g0akwz8ml1 (Pixabay), file apa adanya di Assets/Resources/SuaraAsli/
        var asli = Resources.Load<AudioClip>("SuaraAsli/u_g0akwz8ml1-estintor-194493");
        if (!asli) asli = Resources.Load<AudioClip>("SuaraAsli/APAR_Semprot");
        if (asli)
        {
            _audio.clip = asli;
            // rekaman berisi beberapa semburan; bagian 13.1-21.2 detik semburan panjang tanpa jeda -> itu yang diulang
            if (asli.name.Contains("estintor") && asli.length > 21.5f) { _awalSuara = 13.1f; _akhirSuara = 21.2f; }
            else { _awalSuara = 0f; _akhirSuara = -1f; }
        }
        if (!_modelPegang && model) BuatModelPegang(model);
        IsiDariStok(false);
    }

    /// Bonus Edisi Premium: erlenmeyer langsung masuk stok sejak awal (tanpa pesan).
    public static void BonusErlenmeyer(int jumlah)
    {
        if (jumlah <= 0) return;
        var p = Pastikan();
        p._stok += jumlah;
        if (p._punyaApar) p.IsiDariStok(false);
    }

    /// Erlenmeyer diambil: masuk stok, lalu dituang ke APAR kalau sedang membawa APAR dan masih muat.
    public static void TambahErlenmeyer(float detik)
    {
        var p = Pastikan();
        p._stok++;
        if (detik > 0f) p._isiPerErlen = detik;
        if (p._punyaApar && p.IsiDariStok(false))
            PesanLayar.Tampilkan("Cairan erlenmeyer dituang ke APAR! APAR " + Mathf.CeilToInt(100f * p._isi / ISI_MAKS) + "%", 3f, new Color(0.45f, 0.85f, 1f));
        else if (p._punyaApar)
            PesanLayar.Tampilkan("Erlenmeyer disimpan (" + p._stok + "). APAR masih penuh - dituang otomatis saat isinya berkurang.", 3f, new Color(0.45f, 0.85f, 1f));
        else
            PesanLayar.Tampilkan("Erlenmeyer berisi cairan pemadam didapat (" + p._stok + "). Ambil APAR untuk memakainya.", 3.5f, new Color(0.45f, 0.85f, 1f));
    }

    /// Tuang erlenmeyer dari stok ke APAR selama muat. Mengembalikan true kalau ada yang dituang.
    bool IsiDariStok(bool beriPesan)
    {
        bool dituang = false;
        while (_punyaApar && _stok > 0 && _isi + _isiPerErlen <= ISI_MAKS + 0.01f)
        {
            _isi = Mathf.Min(ISI_MAKS, _isi + _isiPerErlen);
            _stok--; dituang = true;
        }
        if (dituang && beriPesan)
            PesanLayar.Tampilkan("APAR diisi ulang dengan erlenmeyer. APAR " + Mathf.CeilToInt(100f * _isi / ISI_MAKS) + "%", 2.5f, new Color(0.45f, 0.85f, 1f));
        return dituang;
    }

    // ------------------------------------------------------------------ model di tangan
    void BuatModelPegang(GameObject model)
    {
        var cam = Camera.main;
        if (!cam) return;
        _tangan = new GameObject("APAR_Tangan").transform;
        _tangan.SetParent(cam.transform, false);
        _tangan.localPosition = new Vector3(0.30f, -0.40f, 0.62f);
        _tangan.localRotation = Quaternion.Euler(-8f, -25f, 4f);
        _modelPegang = Instantiate(model, _tangan);
        _modelPegang.name = "Model";
        _modelPegang.transform.localRotation = Quaternion.Euler(_rotasiTegak);
        _modelPegang.transform.localScale = Vector3.one * _skalaTegak * 0.62f;      // sedikit lebih kecil di tangan
        _modelPegang.transform.localPosition = Vector3.zero;
        foreach (var c in _modelPegang.GetComponentsInChildren<Collider>(true)) Destroy(c);
        foreach (var r in _modelPegang.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (_matModel != null && _matModel.Length > 0)
            {
                var m = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < m.Length; i++) m[i] = _matModel[Mathf.Min(i, _matModel.Length - 1)];
                r.sharedMaterials = m;
            }
        }
        _semprot = BuatPartikel("Semprotan", _tangan, 0.55f, 7f, 0.10f, 9f, 400);
        _semprot.transform.localPosition = new Vector3(-0.12f, 0.30f, 0.25f);
        _semprot.transform.localRotation = Quaternion.Euler(4f, 25f, 0f);     // keluar lurus ke depan kamera
    }

    ParticleSystem BuatPartikel(string nama, Transform induk, float umur, float laju, float ukuran, float sudut, int maks)
    {
        var go = new GameObject(nama);
        go.transform.SetParent(induk, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true; main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(umur * 0.7f, umur);
        main.startSpeed = new ParticleSystem.MinMaxCurve(laju * 0.75f, laju);
        main.startSize = new ParticleSystem.MinMaxCurve(ukuran, ukuran * 1.6f);
        main.startColor = new Color(0.95f, 0.96f, 0.98f, 0.55f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maks;
        main.gravityModifier = -0.02f;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = sudut; sh.radius = 0.02f;
        var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 6f));
        var lv = ps.limitVelocityOverLifetime; lv.enabled = true; lv.limit = 1.2f; lv.dampen = 0.12f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.9f, 0.92f), 1f) },
                  new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0.35f, 0.5f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rd = go.GetComponent<ParticleSystemRenderer>();
        rd.material = MatSemprot();
        rd.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        return ps;
    }

    Material MatSemprot()
    {
        if (_matSemprot) return _matSemprot;
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
        _matSemprot = new Material(sh);
        if (_matSemprot.HasProperty("_BaseColor")) _matSemprot.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.5f));
        return _matSemprot;
    }

    // ------------------------------------------------------------------ semprot
    static bool BolehBertindak()
    {
        if (Time.timeScale <= 0f || GameManager.SudahBerakhir) return false;
        if (NoteInteractable.SedangMembaca || KeypadHUD.SedangTerbuka || IntroTertidur.SedangBerjalan) return false;
        var pm = GameObject.FindWithTag("Player");
        return pm != null && pm.activeInHierarchy;          // tidak bisa menyemprot dari dalam loker
    }

    static bool TombolSemprot()
    {
        var m = UnityEngine.InputSystem.Mouse.current;
        return m != null && m.leftButton.isPressed;
    }

    static bool TombolLepas()
    {
        var k = UnityEngine.InputSystem.Keyboard.current;
        return k != null && k.gKey.wasPressedThisFrame;
    }

    /// Lepas APAR (tombol G): model di tangan hilang, APAR diletakkan di lantai depan pemain beserta isinya.
    /// Ambil lagi dengan E; erlenmeyer yang dikumpulkan selama itu otomatis dituang.
    public void Lepas()
    {
        if (!_punyaApar) return;
        _punyaApar = false; _menyemprot = false;
        if (_audio) _audio.Stop();
        if (_tangan) Destroy(_tangan.gameObject);
        _tangan = null; _modelPegang = null; _semprot = null;
        float isi = _isi; _isi = 0f;
        if (sumber)
        {
            sumber.isiTersimpan = isi;
            var cam = Camera.main; var pm = GameObject.FindWithTag("Player");
            Vector3 mata = cam ? cam.transform.position : transform.position;
            Vector3 maju = cam ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up) : Vector3.forward;
            if (maju.sqrMagnitude < 1e-4f) maju = pm ? pm.transform.forward : Vector3.forward;
            maju.Normalize();
            // jangan menembus dinding di depan pemain
            float jauh = 0.85f;
            foreach (var h in Physics.RaycastAll(mata, maju, 1.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.CompareTag("Player") || h.collider.GetComponentInParent<CharacterController>()) continue;
                jauh = Mathf.Min(jauh, Mathf.Max(0.25f, h.distance - 0.35f));
            }
            Vector3 titik = mata + maju * jauh;
            // lantai di bawah titik itu
            float yLantai = pm ? pm.transform.position.y - 1.1f : mata.y - 1.6f;
            float terdekat = float.MaxValue;
            foreach (var h in Physics.RaycastAll(titik, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.normal.y < 0.6f || h.collider.CompareTag("Player") || h.collider.GetComponentInParent<CharacterController>()) continue;
                if (h.collider.transform.IsChildOf(sumber.transform)) continue;
                if (h.distance < terdekat) { terdekat = h.distance; yLantai = h.point.y; }
            }
            var t = sumber.transform;
            t.position = titik;
            sumber.gameObject.SetActive(true);
            // alas tepat di lantai, tengah di titik tujuan
            bool ada = false; Bounds b = new Bounds();
            foreach (var r in sumber.GetComponentsInChildren<Renderer>())
            { if (!ada) { b = r.bounds; ada = true; } else b.Encapsulate(r.bounds); }
            if (ada) t.position += new Vector3(titik.x - b.center.x, yLantai + 0.01f - b.min.y, titik.z - b.center.z);
            sumber = null;
        }
        PesanLayar.Tampilkan("APAR dilepas" + (isi > 0.01f ? " (isi " + Mathf.CeilToInt(100f * isi / ISI_MAKS) + "%)" : "") + ". Tekan E pada APAR untuk mengambilnya lagi.", 3f, new Color(0.45f, 0.85f, 1f));
    }

    void Update()
    {
        if (_punyaApar && TombolLepas() && BolehBertindak()) { Lepas(); return; }
        bool tekan = _punyaApar && TombolSemprot() && BolehBertindak();
        bool semprot = tekan && _isi > 0.01f;
        if (tekan && !semprot && Time.time >= _pesanKosongLagi)
        {
            _pesanKosongLagi = Time.time + 3f;
            PesanLayar.Tampilkan("APAR kosong! Cari erlenmeyer berisi cairan pemadam di sekitar Lab Terpadu untuk mengisinya.", 3f, new Color(1f, 0.6f, 0.35f));
        }
        if (!semprot && _punyaApar && _stok > 0) IsiDariStok(true);
        if (semprot != _menyemprot)
        {
            _menyemprot = semprot;
            if (_audio) { if (semprot && _audio.clip) { _audio.time = _awalSuara; _audio.Play(); } else _audio.Stop(); }
        }
        if (_audio && _audio.isPlaying && _akhirSuara > 0f && _audio.time >= _akhirSuara) _audio.time = _awalSuara + 0.3f;
        if (_semprot)
        {
            var em = _semprot.emission; em.rateOverTime = semprot ? 140f : 0f;
        }
        if (_tangan)   // sentakan kecil saat menyemprot
            _tangan.localPosition = Vector3.Lerp(_tangan.localPosition, new Vector3(0.30f, -0.40f, semprot ? 0.58f : 0.62f) + (semprot ? Random.insideUnitSphere * 0.004f : Vector3.zero), 12f * Time.deltaTime);

        if (semprot)
        {
            _isi -= Time.deltaTime;
            if (Time.time >= _cekBerikut) { _cekBerikut = Time.time + 0.1f; CekKena(); }
            if (_isi <= 0f) Habis();
        }
        PerbaruiAsapSatpam();
    }

    void CekKena()
    {
        var cam = Camera.main;
        if (!cam) return;
        if (Time.time >= _cariSatpamLagi)
        {
            _cariSatpamLagi = Time.time + 2f;
            _satpam.Clear();
            _satpam.AddRange(FindObjectsByType<SatpamAI>(FindObjectsSortMode.None));
        }
        Vector3 asal = cam.transform.position;
        foreach (var s in _satpam)
        {
            if (!s || !s.isActiveAndEnabled) continue;
            Vector3 target = s.transform.position + Vector3.up * 1.3f;
            Vector3 arah = target - asal;
            float jarak = arah.magnitude;
            if (jarak > jangkauan || Vector3.Angle(cam.transform.forward, arah) > sudutSemprot) continue;
            // terhalang dinding / pintu?
            if (Physics.Raycast(asal, arah / jarak, out RaycastHit hit, Mathf.Max(0f, jarak - 0.4f), ~0, QueryTriggerInteraction.Ignore))
            {
                var sa = hit.collider.GetComponentInParent<SatpamAI>();
                if (sa != s && !hit.collider.CompareTag("Player")) continue;
            }
            var nyawa = s.GetComponent<MonsterNyawa>();
            if (nyawa) nyawa.Kena(kerusakanPerDetik * 0.1f);
            if (s.Lumpuhkan(lamaLumpuh))
            {
                PesanLayar.Tampilkan("Satpam terkena semprotan APAR! Cepat kabur!", 2.5f, new Color(1f, 0.55f, 0.45f));
                MulaiAsapSatpam(s);
            }
        }
    }

    /// Asap putih (dipakai juga saat monster tumbang).
    public static ParticleSystem BuatAsap(Transform induk, float tinggi, float skala)
    {
        var ps = Pastikan().BuatPartikel("Asap", induk, 1.6f, 0.6f * skala, 0.3f * skala, 50f, 300);
        ps.transform.localPosition = Vector3.up * tinggi;
        ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        var em = ps.emission; em.rateOverTime = 60f;
        return ps;
    }

    void MulaiAsapSatpam(SatpamAI s)
    {
        if (!_asapSatpam.TryGetValue(s, out var ps) || !ps)
        {
            ps = BuatPartikel("AsapAPAR", s.transform, 1.4f, 0.4f, 0.25f, 40f, 120);
            ps.transform.localPosition = Vector3.up * 1.55f;
            ps.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            _asapSatpam[s] = ps;
        }
    }

    void PerbaruiAsapSatpam()
    {
        foreach (var kv in _asapSatpam)
        {
            if (!kv.Key || !kv.Value) continue;
            var em = kv.Value.emission; em.rateOverTime = kv.Key.SedangLumpuh ? 25f : 0f;
        }
    }

    void Habis()
    {
        _isi = 0f; _menyemprot = false;
        if (_audio) _audio.Stop();
        if (_semprot) { var em = _semprot.emission; em.rateOverTime = 0f; }
        _pesanKosongLagi = Time.time + 3f;
        if (_stok > 0) IsiDariStok(true);           // masih punya erlenmeyer: langsung diisi ulang
        else PesanLayar.Tampilkan("APAR kosong! Cari erlenmeyer berisi cairan pemadam untuk mengisinya lagi.", 3f, new Color(1f, 0.6f, 0.35f));
    }

    // ------------------------------------------------------------------ HUD isi APAR
    void OnGUI()
    {
        if ((!_punyaApar && _stok <= 0) || Time.timeScale <= 0f || GameManager.SudahBerakhir || NoteInteractable.SedangMembaca || KeypadHUD.SedangTerbuka) return;
        if (_gaya == null) _gaya = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleRight };
        int fs = Mathf.Max(13, Screen.height / 48); _gaya.fontSize = fs;
        float w = Screen.width * 0.16f, h = fs * 0.7f, x = Screen.width - w - 24f, y = Screen.height - fs * 3.6f;
        GUI.color = new Color(0f, 0f, 0f, 0.55f); GUI.DrawTexture(new Rect(x - 3, y - 3, w + 6, h + 6), Texture2D.whiteTexture);
        GUI.color = new Color(0.85f, 0.15f, 0.12f, 0.95f); GUI.DrawTexture(new Rect(x, y, w * Mathf.Clamp01(_isi / ISI_MAKS), h), Texture2D.whiteTexture);
        GUI.color = Color.white;
        _gaya.normal.textColor = Color.white;
        string teks = !_punyaApar ? "Belum membawa APAR"
            : _isi <= 0.01f ? "APAR KOSONG - isi dengan erlenmeyer"
            : "APAR " + Mathf.CeilToInt(100f * _isi / ISI_MAKS) + "%  -  tahan KLIK KIRI untuk menyemprot";
        if (_punyaApar) teks += "   [G] lepas";
        GUI.Label(new Rect(x - 300f, y - fs * 1.6f, w + 300f, fs * 1.4f), teks, _gaya);
        GUI.Label(new Rect(x - 300f, y + h + 4f, w + 300f, fs * 1.4f), "Erlenmeyer: " + _stok, _gaya);
    }
}
