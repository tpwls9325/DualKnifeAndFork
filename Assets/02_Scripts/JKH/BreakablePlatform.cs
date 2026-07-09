using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

public class BreakablePlatform : MonoBehaviour
{
    [Header("메쉬 루트")]
    [FormerlySerializedAs("blockObject")]
    [SerializeField] private GameObject meshRoot;

    [Header("콜라이더 루트")]
    [SerializeField] private Transform collidersRoot;

    [Header("밟은 뒤 사라지기까지 시간")]
    [SerializeField] private float disappearDelay = 1f;

    [Header("사라진 뒤 복구까지 시간")]
    [SerializeField] private float restoreDelay = 2f;

    [Header("사라지기 전 흔들림 세기")]
    [SerializeField] private float shakeAmount = 0.05f;

    private Collider[] _blockColliders;
    private bool[] _originalColliderEnabledStates;

    private Renderer[] _blockRenderers;
    private bool[] _originalRendererEnabledStates;

    private Vector3 _originalMeshLocalPosition;

    private bool _isRunning;
    private bool _isHidden;
    private bool _isInitialized;

    private Coroutine _breakCoroutine;

    private void Awake()
    {
        TryFindCollidersRootIfEmpty();

        CacheColliders();
        CacheRenderers();
        CacheMeshOriginalPosition();

        _isInitialized = true;
    }

    private void OnEnable()
    {

        if (!_isInitialized)
            return;

        ForceRestoreBlockState();
    }

    private void OnDisable()
    {

        StopBreakCoroutine();
        ForceRestoreBlockState();
    }

    public void TryBreak(Collider other)
    {
        if (!isActiveAndEnabled)
            return;

        if (!other.CompareTag("Player"))
            return;

        if (_isRunning || _isHidden)
            return;

        _breakCoroutine = StartCoroutine(CoBreakAndRestore());
    }

    private IEnumerator CoBreakAndRestore()
    {
        _isRunning = true;

        yield return StartCoroutine(CoShakeMesh(disappearDelay));

        HideBlock();

        yield return new WaitForSeconds(restoreDelay);

        ShowBlock();

        _isRunning = false;
        _breakCoroutine = null;
    }

    private void StopBreakCoroutine()
    {
        if (_breakCoroutine == null)
            return;

        StopCoroutine(_breakCoroutine);
        _breakCoroutine = null;
    }

    private void ForceRestoreBlockState()
    {
        _isRunning = false;
        _isHidden = false;

        RestoreMeshPosition();
        RestoreCollidersToOriginalState();
        RestoreRenderersToOriginalState();
    }

    private void TryFindCollidersRootIfEmpty()
    {
        if (collidersRoot != null)
            return;

        Transform foundCollidersRoot = transform.Find("Colliders");

        if (foundCollidersRoot != null)
        {
            collidersRoot = foundCollidersRoot;
        }
    }

    private void CacheColliders()
    {
        if (collidersRoot == null)
        {
            _blockColliders = new Collider[0];
            _originalColliderEnabledStates = new bool[0];
            return;
        }

        _blockColliders = collidersRoot.GetComponentsInChildren<Collider>(true);
        _originalColliderEnabledStates = new bool[_blockColliders.Length];

        for (int i = 0; i < _blockColliders.Length; i++)
        {
            if (_blockColliders[i] == null)
                continue;

            _originalColliderEnabledStates[i] = _blockColliders[i].enabled;
        }

        if (_blockColliders.Length == 0)
        {
        }
    }

    private void CacheRenderers()
    {
        if (meshRoot == null)
        {
            _blockRenderers = new Renderer[0];
            _originalRendererEnabledStates = new bool[0];
            return;
        }

        _blockRenderers = meshRoot.GetComponentsInChildren<Renderer>(true);
        _originalRendererEnabledStates = new bool[_blockRenderers.Length];

        for (int i = 0; i < _blockRenderers.Length; i++)
        {
            Renderer blockRenderer = _blockRenderers[i];

            if (blockRenderer == null)
                continue;

            _originalRendererEnabledStates[i] = blockRenderer.enabled;
        }

        if (_blockRenderers.Length == 0)
        {
        }
    }

    private void CacheMeshOriginalPosition()
    {
        if (meshRoot == null)
            return;

        _originalMeshLocalPosition = meshRoot.transform.localPosition;
    }

    private IEnumerator CoShakeMesh(float duration)
    {
        if (meshRoot == null)
            yield break;

        if (duration <= 0f || shakeAmount <= 0f)
        {
            RestoreMeshPosition();
            yield break;
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            Vector3 randomOffset = Random.insideUnitSphere * shakeAmount;

            randomOffset.y = 0f;

            meshRoot.transform.localPosition = _originalMeshLocalPosition + randomOffset;

            yield return null;
        }

        RestoreMeshPosition();
    }

    private void RestoreMeshPosition()
    {
        if (meshRoot == null)
            return;

        meshRoot.transform.localPosition = _originalMeshLocalPosition;
    }

    private void HideBlock()
    {
        _isHidden = true;

        RestoreMeshPosition();

        if (_blockColliders != null)
        {
            for (int i = 0; i < _blockColliders.Length; i++)
            {
                if (_blockColliders[i] != null)
                    _blockColliders[i].enabled = false;
            }
        }

        if (_blockRenderers != null)
        {
            for (int i = 0; i < _blockRenderers.Length; i++)
            {
                if (_blockRenderers[i] != null)
                    _blockRenderers[i].enabled = false;
            }
        }
    }

    private void ShowBlock()
    {
        _isHidden = false;

        RestoreMeshPosition();
        RestoreCollidersToOriginalState();
        RestoreRenderersToOriginalState();
    }

    private void RestoreCollidersToOriginalState()
    {
        if (_blockColliders == null)
            return;

        for (int i = 0; i < _blockColliders.Length; i++)
        {
            if (_blockColliders[i] == null)
                continue;

            if (_originalColliderEnabledStates != null && i < _originalColliderEnabledStates.Length)
                _blockColliders[i].enabled = _originalColliderEnabledStates[i];
            else
                _blockColliders[i].enabled = true;
        }
    }

    private void RestoreRenderersToOriginalState()
    {
        if (_blockRenderers == null)
            return;

        for (int i = 0; i < _blockRenderers.Length; i++)
        {
            if (_blockRenderers[i] == null)
                continue;

            if (_originalRendererEnabledStates != null && i < _originalRendererEnabledStates.Length)
                _blockRenderers[i].enabled = _originalRendererEnabledStates[i];
            else
                _blockRenderers[i].enabled = true;
        }
    }
}
