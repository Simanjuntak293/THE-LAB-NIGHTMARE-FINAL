using UnityEngine;
using UnityEngine.AI;

public class SatpamAI : MonoBehaviour
{
    public enum AIState { Patrol, Chase, Search }
    [Header("Status Satpam")]
    public AIState currentState;

    [Header("FR-4.1: Pengaturan Patroli")]
    public Transform[] waypoints;
    private int currentWaypointIndex = 0;

    [Header("FR-4.2: Pengaturan Deteksi")]
    public Transform player;
    public float viewRadius = 10f; // Jarak pandang maksimal normal
    [Range(0, 360)] public float viewAngle = 90f; // Lebar sudut pandang
    public LayerMask obstacleMask; // Layer untuk tembok/rintangan

    [Header("Stealth: Senter, Jongkok, Mengintip & Suara Lari")]
    public float pengaliJarakSenter = 1.5f;     // Jarak pandang naik 1.5x jika senter nyala
    public float pengaliJarakJongkok = 0.5f;    // Jarak pandang turun 0.5x jika player jongkok
    public float pengaliJarakMengintip = 0.7f;  // Jarak pandang turun 0.7x jika player mengintip (Q/R)
    public float radiusSuaraLari = 8f;          // Jarak maksimal Satpam mendengar suara lari

    [Header("FR-4.3 & 4.4: Pengaturan Cari & Kejar")]
    public float searchWaitTime = 5f; // Waktu tunggu saat kehilangan jejak
    private float searchTimer = 0f;
    private Vector3 lastKnownPosition;

    [Header("FR-5.1: Pengaturan Penangkapan")]
    [Tooltip("Pemain yang sudah masuk loker tidak bisa ketahuan (walau tadi terlihat berlari ke loker)")]
    public bool lokerSelaluAman = true;
    public float catchDistance = 1.5f;      // Jarak Satpam menangkap Player di luar loker
    public float jarakTangkapLoker = 2.5f;  // Jarak Satpam membuka loker jika napas terdengar

    [Header("Suara Auman - HANYA monster (satpam biasa tidak mengaum)")]
    [Tooltip("Centang untuk mengizinkan auman. Objek dengan MonsterNyawa / MonsterAnimasi (monster The Shepbird) otomatis mengaum.")]
    public bool bisaMengaum = false;
    [Tooltip("Kosongkan: otomatis memakai Resources/SuaraMonster/dragon-studio-epic-dragon-roar-364481")]
    public AudioClip suaraAuman;
    [Range(0f, 1f)] public float volumeAuman = 1f;
    [Tooltip("Jeda minimal antar auman (detik) supaya tidak mengaum terus-menerus")]
    public float jedaAuman = 8f;
    [Tooltip("Jarak maksimal auman masih terdengar (meter)")]
    public float jarakDengarAuman = 35f;
    private AudioSource _sumberAuman;
    private float _aumanBerikut;
    private AIState _stateSebelum;
    const string RESOURCE_AUMAN = "SuaraMonster/dragon-studio-epic-dragon-roar-364481";

    private NavMeshAgent agent;
    private playerMovement _movementPlayer;
    private StaminaDetakJantung _staminaPlayer;
    private SenterPonsel _senterPlayer;
    private PeekLean _peekPlayer;
    private HoldBreath _holdBreath;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        currentState = AIState.Patrol;

        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        if (player != null)
        {
            _movementPlayer = player.GetComponent<playerMovement>();
            _staminaPlayer = player.GetComponent<StaminaDetakJantung>();
            _peekPlayer = player.GetComponent<PeekLean>();
            _senterPlayer = player.GetComponent<SenterPonsel>();
            if (_senterPlayer == null) _senterPlayer = player.GetComponentInChildren<SenterPonsel>();
        }

        if (_senterPlayer == null)
        {
            _senterPlayer = FindAnyObjectByType<SenterPonsel>();
        }

        _holdBreath = FindAnyObjectByType<HoldBreath>();

        _stateSebelum = currentState;

        if (waypoints.Length > 0 && SiapNavMesh())
        {
            agent.SetDestination(waypoints[0].position);
        }
    }

    // ---- Pengaman NavMesh: satpam yang tidak berdiri di atas NavMesh tidak memanggil SetDestination
    //      (kalau dipanggil, Unity menulis error setiap frame dan editor bisa ter-pause otomatis / "Error Pause").
    private float _cobaNavMeshLagi;
    private bool _sudahPeringatan;

    bool SiapNavMesh()
    {
        if (agent == null || !agent.isActiveAndEnabled) return false;
        if (agent.isOnNavMesh) return true;
        if (Time.time < _cobaNavMeshLagi) return false;
        _cobaNavMeshLagi = Time.time + 2f;

        // coba tempelkan satpam ke titik NavMesh terdekat (maks 4 m)
        NavMeshHit hit;
        if (NavMesh.SamplePosition(transform.position, out hit, 4f, NavMesh.AllAreas) && agent.Warp(hit.position) && agent.isOnNavMesh)
            return true;

        if (!_sudahPeringatan)
        {
            _sudahPeringatan = true;
            Debug.LogWarning("[SatpamAI] " + name + " tidak berada di atas NavMesh, jadi diam di tempat. Bake ulang NavMesh di area ini kalau satpam ini perlu berpatroli.", this);
        }
        return false;
    }

    // ---- APAR: satpam yang disemprot APAR lumpuh sesaat (tidak bisa melihat, mengejar, atau menangkap)
    private float _lumpuhHingga = -1f, _kebalHingga = -1f;
    public bool SedangLumpuh { get { return Time.time < _lumpuhHingga; } }

    /// Dipanggil AparPemain. Mengembalikan false kalau satpam masih lumpuh / baru pulih (kebal 2.5 detik).
    public bool Lumpuhkan(float detik)
    {
        if (SedangLumpuh || Time.time < _kebalHingga) return false;
        Mengaum(1.15f, true);                                     // auman kesakitan (sedikit lebih tinggi)
        _lumpuhHingga = Time.time + detik;
        _kebalHingga = _lumpuhHingga + 2.5f;
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh) { agent.ResetPath(); agent.velocity = Vector3.zero; }
        if (player != null) lastKnownPosition = player.position;   // setelah pulih: mencari ke tempat pemain terakhir terlihat
        currentState = AIState.Search;
        searchTimer = 0f;
        return true;
    }

    /// Berhenti sebentar tanpa auman (dipakai setelah menangkap & melukai pemain, memberi waktu kabur).
    /// Tidak memberi masa kebal terhadap APAR.
    public void TahanSebentar(float detik)
    {
        _lumpuhHingga = Mathf.Max(_lumpuhHingga, Time.time + detik);
        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh) { agent.ResetPath(); agent.velocity = Vector3.zero; }
    }

    /// Satpam/monster langsung bergerak ke posisi ini (mis. monster muncul dan menuju pemain).
    public void Curiga(Vector3 posisi)
    {
        Mengaum(1f, false);                                       // muncul sambil mengaum
        lastKnownPosition = posisi;
        currentState = AIState.Search;
        searchTimer = 0f;
    }

    /// Putar auman (3D) dengan jeda; 'paksa' mengabaikan jeda (mis. saat disemprot APAR).
    public bool BolehMengaum { get { return bisaMengaum || GetComponent<MonsterNyawa>() != null || GetComponent<MonsterAnimasi>() != null; } }

    // sumber suara dibuat saat pertama dibutuhkan (monster baru diaktifkan -> Start belum jalan)
    bool SiapkanAuman()
    {
        if (_sumberAuman != null) return true;
        if (suaraAuman == null) suaraAuman = Resources.Load<AudioClip>(RESOURCE_AUMAN);
        if (suaraAuman == null) return false;
        _sumberAuman = gameObject.AddComponent<AudioSource>();
        _sumberAuman.playOnAwake = false;
        _sumberAuman.loop = false;
        _sumberAuman.spatialBlend = 1f;                       // suara 3D: makin dekat makin keras
        _sumberAuman.rolloffMode = AudioRolloffMode.Linear;
        _sumberAuman.minDistance = 4f;
        _sumberAuman.maxDistance = jarakDengarAuman;
        _sumberAuman.dopplerLevel = 0f;
        return true;
    }

    public void Mengaum(float pitch = 1f, bool paksa = false)
    {
        if (!BolehMengaum || !isActiveAndEnabled || !SiapkanAuman()) return;
        if (!paksa && Time.time < _aumanBerikut) return;
        _aumanBerikut = Time.time + jedaAuman;
        _sumberAuman.pitch = pitch * Random.Range(0.95f, 1.05f);
        _sumberAuman.PlayOneShot(suaraAuman, volumeAuman);
    }

    void LateUpdate()
    {
        // mulai mengejar (baru melihat pemain / napas di loker terdengar) -> mengaum
        if (currentState == AIState.Chase && _stateSebelum != AIState.Chase) Mengaum();
        _stateSebelum = currentState;
    }

    void Update()
    {
        if (!SiapNavMesh()) return;   // tanpa NavMesh satpam diam (tidak menulis error setiap frame)
        if (SedangLumpuh)
        {
            if (agent.hasPath) agent.ResetPath();
            return;
        }

        // FR-3.3: Mengecek apakah Player sedang bersembunyi di locker
        bool isPlayerHidden = (player == null || !player.gameObject.activeInHierarchy);
        bool posisiLokerBocor = (isPlayerHidden && player != null && _holdBreath != null && _holdBreath.IsPosisiBocor);
        if (isPlayerHidden && lokerSelaluAman)
        {
            // pemain di dalam loker: satpam tidak sadar. Kalau sedang mengejar, ia kehilangan jejak dan hanya mencari.
            posisiLokerBocor = false;
            if (currentState == AIState.Chase) { currentState = AIState.Search; searchTimer = 0f; }
        }

        // Jika player sembunyi & menahan napas dengan benar, AI tidak bisa mendeteksinya
        bool canSee = !isPlayerHidden && CanSeePlayer();

        // Jika suara napas di dalam loker terbongkar, Satpam langsung mengejar ke loker
        if (posisiLokerBocor)
        {
            lastKnownPosition = player.position;
            currentState = AIState.Chase;
        }

        // Jika tidak sedang melihat pemain langsung, dengarkan suara langkah lari
        if (!isPlayerHidden && !canSee && currentState != AIState.Chase)
        {
            CekSuaraLangkahLari();
        }

        switch (currentState)
        {
            case AIState.Patrol:
                PatrolUpdate();
                if (canSee) currentState = AIState.Chase;
                break;

            case AIState.Chase:
                if (canSee || posisiLokerBocor)
                {
                    ChaseUpdate(posisiLokerBocor);
                }
                else
                {
                    currentState = AIState.Search;
                    searchTimer = 0f;
                }
                break;

            case AIState.Search:
                SearchUpdate();
                if (canSee) currentState = AIState.Chase;
                break;
        }
    }

    void CekSuaraLangkahLari()
    {
        if (_staminaPlayer != null && _staminaPlayer.SedangBerlari)
        {
            float jarakSuara = Vector3.Distance(transform.position, player.position);
            if (jarakSuara <= radiusSuaraLari)
            {
                lastKnownPosition = player.position;
                currentState = AIState.Search;
                searchTimer = 0f;
            }
        }
    }

    void PatrolUpdate()
    {
        if (waypoints.Length == 0) return;

        agent.SetDestination(waypoints[currentWaypointIndex].position);

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
        }
    }

    void ChaseUpdate(bool mengejarKeLoker)
    {
        agent.SetDestination(player.position);
        lastKnownPosition = player.position;

        float batasTangkap = mengejarKeLoker ? jarakTangkapLoker : catchDistance;

        if (Vector3.Distance(transform.position, player.position) <= batasTangkap)
        {
            // pemain punya darah (DarahPemain): tertangkap = darah berkurang; game over hanya kalau darah habis
            if (DarahPemain.Tertangkap(this)) return;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerGameOver();
            }
        }
    }

    void SearchUpdate()
    {
        agent.SetDestination(lastKnownPosition);

        if (!agent.pathPending && agent.remainingDistance < 0.5f)
        {
            searchTimer += Time.deltaTime;

            if (searchTimer >= searchWaitTime)
            {
                currentState = AIState.Patrol;
            }
        }
    }

    bool CanSeePlayer()
    {
        bool sedangJongkok = (_movementPlayer != null && _movementPlayer.IsCrouching);

        float radiusDeteksiAktif = viewRadius;
        if (sedangJongkok) radiusDeteksiAktif *= pengaliJarakJongkok;
        if (_peekPlayer != null && _peekPlayer.IsLeaning) radiusDeteksiAktif *= pengaliJarakMengintip;
        if (_senterPlayer != null && _senterPlayer.IsSenterNyala) radiusDeteksiAktif *= pengaliJarakSenter;

        Vector3 aiEye = transform.position + Vector3.up * 1.5f;
        float tinggiTarget = sedangJongkok ? 0.5f : 1f;
        Vector3 playerCenter = player.position + Vector3.up * tinggiTarget;

        float distToPlayer = Vector3.Distance(aiEye, playerCenter);

        if (distToPlayer <= radiusDeteksiAktif)
        {
            Vector3 dirToPlayer = (playerCenter - aiEye).normalized;

            if (Vector3.Angle(transform.forward, dirToPlayer) < viewAngle / 2f)
            {
                if (!Physics.Raycast(aiEye, dirToPlayer, distToPlayer, obstacleMask))
                {
                    return true;
                }
            }
        }
        return false;
    }
}