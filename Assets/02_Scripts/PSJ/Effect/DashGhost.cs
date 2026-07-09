using UnityEngine;

public class DashGhost : MonoBehaviour
{
    [SerializeField] private MeshFilter _meshFilter;
    [SerializeField] private MeshRenderer _meshRenderer;

    private Material[] _ghostMaterials;
    private float _fadeTimer;
    private float _duration;

    private void Awake()
    {
        // 프리팹 자체에 MeshFilter와 MeshRenderer가 있어야 합니다.
        if (_meshFilter == null) _meshFilter = GetComponent<MeshFilter>();
        if (_meshRenderer == null) _meshRenderer = GetComponent<MeshRenderer>();
    }

    public void Activate(Mesh mesh, Vector3 pos, Quaternion rot, float duration)
    {
        transform.SetPositionAndRotation(pos, rot);
        _meshFilter.mesh = mesh;
        _duration = duration;
        _fadeTimer = duration;

        _ghostMaterials = _meshRenderer.materials;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        _fadeTimer -= Time.deltaTime;
        float alpha = Mathf.Clamp01(_fadeTimer / _duration);

        for (int i = 0; i < _ghostMaterials.Length; i++)
        {
            if (_ghostMaterials[i] != null)
            {
                Color color = _ghostMaterials[i].color;
                color.a = alpha;
                _ghostMaterials[i].color = color;
            }
        }

        if (_fadeTimer <= 0)
        {
            gameObject.SetActive(false);
        }
    }
}