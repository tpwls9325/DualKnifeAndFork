using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class StatusUIManager : MonoBehaviour
{
    public static StatusUIManager _Instance { get; private set; }

    [Header("HP UI Settings")]
    [SerializeField] private Image _healthFill;    
    [SerializeField] private TextMeshProUGUI _healthText;

    [Header("Skill Gauge UI")]
    [SerializeField] private Image _knifeSkillFill;
    [SerializeField] private Image _forkSkillFill;
    [SerializeField] private GameObject _knifeSkillGauge; // SkillCoolTime_Knife 연결
    [SerializeField] private GameObject _forkSkillGauge;  // SkillCoolTime_Fork 연결
    private float _maxSkillGauge = 100f; // 최대치는 100

    [Header("Gold UI")]
    [SerializeField] private TextMeshProUGUI _goldText;
    [SerializeField] private float _goldTweenDuration = 0.4f; // 골드가 변하는 시간 (초)

    [Header("Player Objects (실제 캐릭터)")]
    [SerializeField] private GameObject _knifePlayer; //  Player -> Knife
    [SerializeField] private GameObject _forkPlayer;  //  Player -> Fork

    [Header("UI Character Images")]
    [SerializeField] private GameObject _uiKnifeImage; // Image_Knife 연결
    [SerializeField] private GameObject _uiForkImage;  // Image_Fork 연결

    [Header("Potion Buff UI Settings")]
    [SerializeField] private GameObject _hpBuffIcon;      // HP 버프 아이콘 오브젝트 연결
    [SerializeField] private GameObject _damageBuffIcon;  // 공격력 버프 아이콘 오브젝트 연결
    [SerializeField] private GameObject _speedBuffIcon;   // 속도 버프 아이콘 오브젝트 연결

    private int _displayedGold = 0; // 현재 화면에 표시 중인 골드 값을 기억하는 변수
    private Tweener _goldCountTweener; // 트윈 중복 실행 방지용

    private void OnEnable()
    {
        // Economy의 골드 변경 이벤트를 구독
        Economy.OnGoldChanged += UpdateGoldUI;
    }

    private void OnDisable()
    {
        // 메모리 누수 방지를 위해 이벤트 구독 해제
        Economy.OnGoldChanged -= UpdateGoldUI;
    }

    private void Start()
    {
        if (Economy.Instance != null)
        {
            _displayedGold = Economy.Instance.GetGold();

            // 씬 시작 시 현재 골드 값을 가져와서 초기화
            if (_goldText != null)
            {
                _goldText.text = _displayedGold.ToString("N0");
            }
        }
    }

    public void UpdateGoldUI(int currentGold)
    {
        if (_goldText == null) return;

        // 기존에 돌고 있던 골드 카운트 트윈이 있다면 즉시 종료
        _goldCountTweener?.Kill();

        // DOTween.To를 이용해 _displayedGold 변수를 목표 골드(currentGold)까지 부드럽게 증가/감소
        _goldCountTweener = DOTween.To(() => _displayedGold, x => _displayedGold = x, currentGold, _goldTweenDuration)
            .OnUpdate(() =>
            {
                // 변수가 변할 때마다 텍스트를 "N0" 포맷(쉼표 콤마 표시)으로 계속 갱신
                _goldText.text = _displayedGold.ToString("N0");
            })
            .SetUpdate(true); // 게임이 일시정지(Time.timeScale = 0) 되어도 연출되도록 세팅

        // 텍스트  튀는 스케일 효과
        _goldText.rectTransform.DOKill();
        _goldText.rectTransform.localScale = Vector3.one; // 원래 크기(1, 1, 1)로 강제 리셋

        if (currentGold > _displayedGold)
        {
            // 골드가 늘어날 때 : 살짝 팅기며 커졌다가 제자리로 돌아오는 펀치(Punch) 효과
            // Vector3.one * 0.2f -> 원래 크기보다 20% 더 커졌다가 돌아옴
            _goldText.rectTransform.DOPunchScale(Vector3.one * 0.2f, _goldTweenDuration, 10, 1)
                .SetUpdate(true);
        }
        else if (currentGold < _displayedGold)
        {
            // 골드가 줄어들 때 (소비) : 순간적으로 크기가 슉 작아졌다가 부드럽게 원위치
            _goldText.rectTransform.localScale = Vector3.one * 0.8f; // 80% 크기로 순간 축소
            _goldText.rectTransform.DOScale(1f, _goldTweenDuration).SetEase(Ease.OutBack)
                .SetUpdate(true);
        }
    }

    private void Awake()
    {
        //transform.SetParent(null);    부모 오브젝트가 존재할시 활성화
        if (_Instance == null)
        {
            _Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else Destroy(gameObject);
    }

    private void Update()
    {
        if (PlayerManager.Instance == null) return;

        // 매 프레임 캐릭터 활성화 상태를 체크하여 UI 오브젝트를 켜고 끔
        UpdatePlayerStateUI();
        UpdateSkillGauges();

        UpdatePotionBuffUI();
    }

    private void UpdatePlayerStateUI()
    {
        // PlayerManager의 현재 인덱스를 확인 (0: Knife, 1: Fork) 
        int currentIndex = PlayerManager.Instance.CurrentPlayerIndex; 

        // 0번(Knife)이 활성화된 경우
        if (currentIndex == 0)
        {
            if (!_uiKnifeImage.activeSelf) SetUIActive(true);
        }
        // 1번(Fork)이 활성화된 경우
        else
        {
            if (!_uiForkImage.activeSelf) SetUIActive(false);
        }
    }

    private void SetUIActive(bool isKnife)
    {
        _uiKnifeImage.SetActive(isKnife);
        _uiForkImage.SetActive(!isKnife);
        _knifeSkillGauge.SetActive(isKnife);
        _forkSkillGauge.SetActive(!isKnife);
    }

    // 스킬게이지
    private void UpdateSkillGauges()
    {
        if (PlayerManager.Instance == null) return;

        if (_knifeSkillGauge.activeSelf && _knifeSkillFill != null)
        {
            _knifeSkillFill.fillAmount = PlayerManager.Instance._currentKnifeSkillGauge / _maxSkillGauge;
        }
        else if (_forkSkillGauge.activeSelf && _forkSkillFill != null)
        {
            _forkSkillFill.fillAmount = PlayerManager.Instance._currentForkSkillGauge / _maxSkillGauge;
        }
    }

    private void UpdatePotionBuffUI()
    {
        // HP 아이콘 상태 업데이트 (현재 켜져있는 상태와 데이터가 다를 때만 SetActive 실행)
        if (_hpBuffIcon != null)
        {
            bool shouldBeActive = PlayerManager.Instance.potionHpBonus > 0;
            if (_hpBuffIcon.activeSelf != shouldBeActive)
            {
                _hpBuffIcon.SetActive(shouldBeActive);
            }
        }

        // 데미지 아이콘 상태 업데이트
        if (_damageBuffIcon != null)
        {
            bool shouldBeActive = PlayerManager.Instance.potionDamageBonus > 0;
            if (_damageBuffIcon.activeSelf != shouldBeActive)
            {
                _damageBuffIcon.SetActive(shouldBeActive);
            }
        }

        // 속도 아이콘 상태 업데이트
        if (_speedBuffIcon != null)
        {
            bool shouldBeActive = PlayerManager.Instance.potionSpeedBonus > 0;
            if (_speedBuffIcon.activeSelf != shouldBeActive)
            {
                _speedBuffIcon.SetActive(shouldBeActive);
            }
        }
    }

    public void UpdateHealthUI(float current, float max)
    {
        if (_healthFill != null)
        {
            float fillValue = (max > 0) ? current / max : 0;
            _healthFill.fillAmount = fillValue;
        }

        if (_healthText != null)
        {
            // 현재 체력 / 최대 체력
            _healthText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }
    }
}