using UnityEngine;
using UnityEngine.AI;

/// Animasi monster (model Blender "Monster_Shepbird"): Idle / Jalan / Lari mengikuti kecepatan,
/// Lumpuh saat disemprot APAR, Serang saat sudah dekat dengan pemain.
/// Parameter Animator: Speed (float), Lumpuh (bool), Serang (trigger).
/// "Speed" juga diisi SatpamGerakHalus kalau komponen itu ada; script ini mengisinya sendiri bila tidak ada.
[RequireComponent(typeof(SatpamAI))]
public class MonsterAnimasi : MonoBehaviour
{
    public Animator animator;
    public float jarakSerang = 2.6f;

    SatpamAI _ai; NavMeshAgent _agent; Transform _pemain;
    bool _adaGerakHalus; float _serangLagi;
    static readonly int P_SPEED = Animator.StringToHash("Speed");
    static readonly int P_LUMPUH = Animator.StringToHash("Lumpuh");
    static readonly int P_SERANG = Animator.StringToHash("Serang");

    void Start()
    {
        _ai = GetComponent<SatpamAI>();
        _agent = GetComponent<NavMeshAgent>();
        if (!animator) animator = GetComponentInChildren<Animator>();
        _adaGerakHalus = GetComponent<GedungE.SatpamGerakHalus>() != null;
        var p = GameObject.FindWithTag("Player");
        if (p) _pemain = p.transform;
    }

    void Update()
    {
        if (!animator || !animator.runtimeAnimatorController) return;
        bool lumpuh = _ai && _ai.SedangLumpuh;
        animator.SetBool(P_LUMPUH, lumpuh);
        if (!_adaGerakHalus && _agent)
            animator.SetFloat(P_SPEED, new Vector3(_agent.velocity.x, 0f, _agent.velocity.z).magnitude, 0.15f, Time.deltaTime);

        // terkam pemain saat sudah dekat & sedang mengejar
        if (!lumpuh && _ai && _ai.currentState == SatpamAI.AIState.Chase && _pemain && _pemain.gameObject.activeInHierarchy
            && Time.time >= _serangLagi && (_pemain.position - transform.position).sqrMagnitude < jarakSerang * jarakSerang)
        {
            animator.SetTrigger(P_SERANG);
            _serangLagi = Time.time + 1.6f;
        }
    }
}
