using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// Menjaga kaki satpam (dan monster) tetap di permukaan tanah yang terlihat.
/// NavMesh di luar gedung bisa lebih rendah dari rumput/tanah (mis. rumput dibuat setelah NavMesh di-bake),
/// sehingga satpam tampak "tenggelam". Script ini mengecek tanah tepat di bawah satpam setiap frame
/// lalu menaikkan NavMeshAgent.baseOffset secukupnya (halus, maksimal 2 m). Hanya menaikkan, tidak menurunkan.
/// Dipasang otomatis saat scene dimuat ke semua objek yang punya NavMeshAgent + SatpamAI.
public class SatpamTapakTanah : MonoBehaviour
{
    [Tooltip("Tanah dianggap 'lantai/tanah besar' kalau collider-nya selebar ini (m) - meja/kursi diabaikan")]
    public float lebarTanahMinimal = 12f;
    public float naikMaksimal = 2f;
    public float kecepatan = 4f;

    NavMeshAgent _agent;
    float _offsetAwal, _naik;
    static readonly RaycastHit[] _hits = new RaycastHit[16];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Daftar()
    {
        SceneManager.sceneLoaded -= SaatDimuat;
        SceneManager.sceneLoaded += SaatDimuat;
    }

    static void SaatDimuat(Scene s, LoadSceneMode m)
    {
        foreach (var a in Object.FindObjectsByType<NavMeshAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (a.GetComponent("SatpamAI") != null && a.GetComponent<SatpamTapakTanah>() == null)
                a.gameObject.AddComponent<SatpamTapakTanah>();
    }

    void Awake()
    {
        _agent = GetComponent<NavMeshAgent>();
        if (_agent) _offsetAwal = _agent.baseOffset;
    }

    void LateUpdate()
    {
        if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh) return;
        float yNav = transform.position.y - _agent.baseOffset;                  // permukaan NavMesh di bawah satpam
        Vector3 asal = new Vector3(transform.position.x, yNav + 1.6f, transform.position.z);
        int n = Physics.RaycastNonAlloc(asal, Vector3.down, _hits, 1.6f + 0.3f, ~0, QueryTriggerInteraction.Ignore);
        float target = 0f;
        for (int i = 0; i < n; i++)
        {
            var h = _hits[i];
            var c = h.collider;
            if (c == null || h.normal.y < 0.6f) continue;
            if (c.transform.IsChildOf(transform)) continue;
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;
            if (c.GetComponentInParent<NavMeshAgent>() != null || c.CompareTag("Player") || c.GetComponentInParent<CharacterController>() != null) continue;
            var b = c.bounds;
            if (Mathf.Max(b.size.x, b.size.z) < lebarTanahMinimal) continue;          // bukan tanah/lantai besar
            float naik = h.point.y - yNav;
            if (naik > 0.04f && naik <= naikMaksimal && naik > target) target = naik;
        }
        _naik = Mathf.MoveTowards(_naik, target, kecepatan * Time.deltaTime);
        _agent.baseOffset = _offsetAwal + _naik;
    }
}
