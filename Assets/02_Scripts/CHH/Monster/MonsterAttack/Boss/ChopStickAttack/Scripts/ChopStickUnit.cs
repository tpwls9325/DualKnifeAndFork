using UnityEngine;

public class ChopStickUnit : MonoBehaviour
{
    private ChopStickBossController _master;
    private MonsterController _controller;

    private void Awake()
    {
        _controller = GetComponent<MonsterController>();
    }

    public void SetMaster(ChopStickBossController master)
    {
        _master = master;
        _controller.OnDamagedEvent += ReportDamage;
    }

    private void OnDestroy()
    {
        if (_controller != null)
            _controller.OnDamagedEvent -= ReportDamage;
    }

    private void ReportDamage(Vector3 attackerPos, float damage)
    {
        Debug.Log($"ReportDamage »£√‚µ  | master: {_master}");
        _master?.OnUnitDamaged(attackerPos, damage);
    }
}