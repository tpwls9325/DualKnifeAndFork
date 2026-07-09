using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class ShopManager : MonoBehaviour, IInteractable
{
    public bool IsOpened => _shopUIContent != null && _shopUIContent.activeSelf;
    public void Interact() => OpenShop();
    public void Close() => CloseShop();

    [Header("UI References")]
    public GameObject _shopUIContent;
    public GameObject _confirmPopup; // 구매 확인 팝업
    public TextMeshProUGUI _nameText; // 아이템 이름
    public TextMeshProUGUI _descriptionText; // 아이템 설명
    public TextMeshProUGUI _priceText;

    [Header("Potion Section")]
    public List<ShopItem> _potionItemList = new List<ShopItem>();

    [Header("Audio")]
    public AudioSource _audioSource;
    public AudioClip _buySuccessSound;

    private ShopItem _currentlySelectedItem;
    public bool IsOpening => _isOpening;
    private bool _isOpening = false;

    void Update()
    {
        if (_isOpening || !IsOpened) return;

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // 구매 확인 팝업이 활성화된 경우 ---
        if (_confirmPopup != null && _confirmPopup.activeSelf)
        {
            // 팝업 상태에서는 오직 X(구매)와 C(취소)만 입력가능
            if (keyboard.xKey.wasPressedThisFrame)
            {
                ExecuteUpgrade();
            }
            else if (keyboard.cKey.wasPressedThisFrame)
            {
                CancelUpgrade();
            }
            return;
        }

        // 상점 UI만 켜져 있는 경우 (팝업이 꺼져 있을 때만 도달) ---
        // C / esc 키로 상점 닫기
        if (keyboard.cKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseShop();
            return;
        }

        // X 키로 아이템 선택 및 팝업 열기
        if (keyboard.xKey.wasPressedThisFrame)
        {
            GameObject current = EventSystem.current.currentSelectedGameObject;

            if (current != null)
            {
                ShopItem item = current.GetComponent<ShopItem>();

                if (item != null)
                {
                    _currentlySelectedItem = item;
                    TryOpenPopup();
                }
            }
        }
    }

    // 실제 스탯 변경
    private void ApplyPotionEffect(PotionType type, float value)
    {
        if (PlayerManager.Instance == null) return;

        switch (type)
        {
            case PotionType.HP_UP:

                PlayerManager.Instance.MaxHP += value;
                PlayerManager.Instance.HP += value; // 최대 체력이 늘어난 만큼 현재 체력도 보정
                PlayerManager.Instance.potionHpBonus += value;

                break;

            case PotionType.DAMAGE_UP:

                PlayerManager.Instance.AttackDamage += value;
                PlayerManager.Instance.potionDamageBonus += value;

                break;

            case PotionType.SPEED_UP:

                PlayerManager.Instance.MoveSpeed += value;
                PlayerManager.Instance.potionSpeedBonus += value;

                break;
        }

        // UI 갱신
        if (StatusUIManager._Instance != null)
        {
            StatusUIManager._Instance.UpdateHealthUI(PlayerManager.Instance.HP, PlayerManager.Instance.MaxHP);
        }
        Debug.Log($"{_currentlySelectedItem._itemName} 구매! 효과 적용 완료.");
    }

    public void OpenShop()
    {
        if (_shopUIContent != null)
        {
            _shopUIContent.SetActive(true);

            // 플레이어 조작 비활성화
            PlayerBase player = Object.FindFirstObjectByType<PlayerBase>();

            if (player != null)
            {
                player.DisableInput();
            }
            StartCoroutine(FocusRoutine());
        }
    }
    private IEnumerator FocusRoutine()
    {
        _isOpening = true;

        // UpArrow 신호가 UI에서 사라질 때까지 0.1초만 대기
        yield return new WaitForSecondsRealtime(0.1f);

        if (_potionItemList.Count > 0 && _potionItemList[0] != null)
        {
            // 포커스 초기화 후 1번(빨간 물약) 강제 할당
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(_potionItemList[0].gameObject);

            SelectItem(_potionItemList[0]);
        }
        _isOpening = false;
    }

    public void SelectItem(ShopItem item)
    {
        _currentlySelectedItem = item;

        // 이름 표시
        if (_nameText != null)
        {
            _nameText.text = item._itemName;
        }

        // 설명 표시
        if (_descriptionText != null)
        {
            _descriptionText.text = item._itemDescription;
        }

        // 가격 표시
        if (_priceText != null)
        {
            if (item._isUnlocked)
            {
                _priceText.text = "구매 완료";
            }
            else if (!item._isPurchasable)
            {
                // 다른 아이템을 이미 구매해서 현재 아이템을 살 수 없는 경우
                _priceText.text = "구매 불가";
            }
            else
            {
                // 정상적으로 구매 가능한 상태
                _priceText.text = $" {item._itemPrice.ToString("N0")} G";
            }
        }
    }

    public void CloseShop()
    {
        if (_shopUIContent != null)
        {
            _shopUIContent.SetActive(false);

            PlayerBase player = Object.FindFirstObjectByType<PlayerBase>();
            if (player != null) player.EnableInput();

            // 커서 숨김
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void CancelUpgrade()
    {
        if (_confirmPopup != null)
        {
            _confirmPopup.SetActive(false);

            // 팝업이 닫히면 다시 원래 선택했던 아이템에 포커스를 줌 (아이템 이동 재개)
            if (_currentlySelectedItem != null)
            {
                EventSystem.current.SetSelectedGameObject(_currentlySelectedItem.gameObject);
            }
        }
    }

    private void TryOpenPopup()
    {
        if (_currentlySelectedItem == null || Economy.Instance == null) return;

        // 이미 구매했거나 구매 불가능(다른 포션 구매함) 상태면 무시
        if (_currentlySelectedItem._isUnlocked || !_currentlySelectedItem._isPurchasable) return;

        if (!Economy.Instance.CanAfford(_currentlySelectedItem._itemPrice))
        {
            Debug.Log("골드가 부족합니다.");
            return;
        }
        _confirmPopup.SetActive(true);

        EventSystem.current.SetSelectedGameObject(_confirmPopup);
    }

    private void ExecuteUpgrade()
    {
        if (_currentlySelectedItem == null || Economy.Instance == null) return;

        int cost = _currentlySelectedItem._itemPrice;

        if (Economy.Instance.CanAfford(cost))
        {
            Economy.Instance.SpendGold(cost);

            // 구매 사운드
            if (_audioSource != null && _buySuccessSound != null)
            {
                _audioSource.PlayOneShot(_buySuccessSound);
            }

            // 플레이어 아이템 적용
            ApplyPotionEffect(_currentlySelectedItem._potionType, _currentlySelectedItem._effectValue);

            // 현재 아이템 해금
            _currentlySelectedItem._isUnlocked = true;
            _currentlySelectedItem._isPurchasable = false; // 현재 아이템도 구매 불가

            // 포션 리스트 중 내가 산 것 빼고 전부 잠금 및 회색 처리
            foreach (var item in _potionItemList)
            {
                if (item != null)
                {
                    // 모든 아이템의 구매 가능 상태를 false로 변경
                    item._isPurchasable = false;

                    // 시각적 업데이트 (회색 처리나 비활성화 등)
                    item.UpdateVisual();
                }
            }
                _confirmPopup.SetActive(false);

            // 아이템 구매후 포커스 원위치
            if (_currentlySelectedItem != null)
            {
                EventSystem.current.SetSelectedGameObject(_currentlySelectedItem.gameObject);

                SelectItem(_currentlySelectedItem);
            }
        }
    }
}