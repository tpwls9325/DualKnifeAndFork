using UnityEngine;
using TMPro;
using System.Collections;
using DG.Tweening;

public class UIBossClear : MonoBehaviour
{
    [Header("감시 대상")]
    [SerializeField] private GameObject _clearPortal; // 감시할 포탈

    [Header("UI 요소")]
    public GameObject _clearPanel;     // 클리어 판넬
    public TextMeshProUGUI _clearText; // "BOSS DEFEATED" 같은 텍스트

    [Header("DOTween 설정")]
    [SerializeField] private float _animationDuration = 0.5f;

    [Header("사운드 설정")]
    [SerializeField] private AudioSource _audioSource; // 오디오소스 추가 
    [SerializeField] private AudioClip _clearFanfareSound; // 클리어 효과음

    private RectTransform _panelRectTransform;
    private bool _isDisplayed = false; // 중복 실행 방지

    void Awake()
    {
        if (_clearPanel != null)
        {
            _clearPanel.SetActive(false);
            _panelRectTransform = _clearPanel.GetComponent<RectTransform>();

            // 오디오 소스 없을시 자동 추가
            if (_audioSource == null)
            {
                _audioSource = GetComponent<AudioSource>();
            }
        }
    }

    void Update()
    {
        // 이미 띄워졌거나 포탈 설정이 안 되어 있으면 무시
        if (_isDisplayed || _clearPortal == null) return;

        // StageManager가 포탈을 활성화시키는 순간을 감지
        if (_clearPortal.activeSelf)
        {
            ShowClearUI();
        }
    }

    public void ShowClearUI()
    {
        _isDisplayed = true;

        // 애니메이션 추가
        if (_clearPanel != null && _panelRectTransform != null)
        {
            _panelRectTransform.DOKill();

            // 애니메이션 시작 전 초기화: 가로 스케일(X)만 0으로
            _panelRectTransform.localScale = new Vector3(0f, _panelRectTransform.localScale.y, _panelRectTransform.localScale.z);

            _clearPanel.SetActive(true);

            // 사운드 재생
            if (_audioSource != null && _clearFanfareSound != null)
            {
                _audioSource.PlayOneShot(_clearFanfareSound);
            }

            // .SetEase(Ease.OutQuad)를 붙여서 끝으로 갈수록 부드럽게 감속/.SetEase(Ease.OutBack) 붙히면 쫀득함 추가
            _panelRectTransform.DOScaleX(1f, _animationDuration)
                .SetEase(Ease.OutBack);

            StartCoroutine(HideUIAfterDelay(3f));
        }

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;
    }

    private IEnumerator HideUIAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);

        if (_clearPanel != null)
        {
            _clearPanel.SetActive(false);
        }
    }
}