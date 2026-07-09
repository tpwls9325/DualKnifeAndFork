using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening; 

public enum UpgradeType
{
    HP,
    DAMAGE,
    SPEED
}

public class UpgradeStat : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [Header("Upgrade Info")]
    public string _upgradeName;

    [TextArea(3, 10)]
    public string _upgradeDescription;
    public int _upgradePrice;

    [Header("Effect Settings")]
    public UpgradeType _upgradeType;     // 스탯 타입 (인스펙터에서 HP, DAMAGE, SPEED 중 선택)
    public float _effectValue;          // 증가량

    [Header("Upgrade Status")]
    public int _upgradeID;
    public bool _isUnlocked;
    public Image _iconImage;
    public Color _lockedColor = Color.gray;

    [Header("Stage Lock")]
    public bool _isStageCleared = false; // 스테이지 클리어로 살 권한이 생겼는지
    public int _requiredStage;          // 이 아이템을 위해 클리어해야 하는 스테이지 번호

    private TrainingManager _trainingManager;
    private Vector3 _originalScale; 

    void Awake()
    {
        _originalScale = transform.localScale;
    }

    void Start()
    {
        _trainingManager = Object.FindFirstObjectByType<TrainingManager>();

        if (_iconImage == null)
        {
            _iconImage = GetComponent<Image>();
        }

        UpdateVisual();
    }

    public void OnSelect(BaseEventData eventData)
    {
        transform.DOScale(_originalScale * 1.2f, 0.2f).SetEase(Ease.OutBack);

        if (_trainingManager != null)
        {
            _trainingManager.Selectupgrade(this);
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        transform.DOScale(_originalScale, 0.2f).SetEase(Ease.OutQuad);
    }

    // 선택 상태에 따라 이미지를 밝게/어둡게 표시
    public void UpdateVisual()
    {
        if (_iconImage != null)
        {
            if (_isUnlocked) //  이미 구매함 (정상 색상)
                _iconImage.color = Color.white;
            else if (_isStageCleared) //  살 수 있음 (약간 밝은 회색 혹은 특정 색)
                _iconImage.color = new Color(0.7f, 0.7f, 1f);
            else //  스테이지도 안 깨서 잠겨있음 (완전 어두움)
                _iconImage.color = _lockedColor;
        }
    }
}