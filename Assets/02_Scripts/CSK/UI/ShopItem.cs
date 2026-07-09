using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Splines.Interpolators;
using UnityEngine.UI;
using DG.Tweening;

public enum PotionType 
{ 
    HP_UP,
    DAMAGE_UP,
    SPEED_UP 
}

public class ShopItem : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [Header("Item Info")]
    public string _itemName;
    [TextArea(3, 10)] public string _itemDescription;
    public int _itemPrice;
    public PotionType _potionType; // 물약의 효과 타입 HP up, Damage uo, MoveSpeed up
    public float _effectValue;     // 증가할 수치 (예: 50, 10, 1 등)


    [Header("Item Status")]
    public int _itemID;          
    public bool _isUnlocked;
    public bool _isPurchasable = true;
    public Image _iconImage;      

    private ShopManager _shopManager;
    private Vector3 _originalScale; 

    void Awake()
    {
        _originalScale = transform.localScale;

        if (_iconImage == null)
        {
            _iconImage = GetComponent<Image>();
        }
    }

    void Start()
    {
        _shopManager = Object.FindAnyObjectByType<ShopManager>();

        UpdateVisual();
    }

    public void OnSelect(BaseEventData eventData)
    {
        transform.DOScale(_originalScale * 1.2f, 0.2f).SetEase(Ease.OutBack);

        if (_shopManager != null && !_shopManager.IsOpening)
        {
            _shopManager.SelectItem(this);
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        transform.DOScale(_originalScale, 0.2f).SetEase(Ease.OutQuad);
    }

    // 선택 상태에 따라 이미지를 밝게/어둡게 표시
    public void UpdateVisual()
    {
        if (_iconImage == null) return;

        Color iconColor = _iconImage.color;

        // 하나라도 구매했거나 구매 불가능 상태면 투명도 조절
        if (!_isPurchasable && !_isUnlocked)
        {
            iconColor.a = 0.3f;
        }
        else
        {
            iconColor.a = 1.0f;
        }

        _iconImage.color = iconColor;
    }
}