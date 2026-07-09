using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using DG.Tweening; 

public class TrainingManager : MonoBehaviour, IInteractable
{
    public bool IsOpened => _trainerUIContent != null && _trainerUIContent.activeSelf;

    public void Interact() => OpenTrainer();

    public void Close() => CloseTrainer();

    [Header("UI References")]
    public GameObject _trainerUIContent;
    public GameObject _confirmPopup; // 구매 확인 팝업
    public TextMeshProUGUI _nameText; // 아이템 이름
    public TextMeshProUGUI _descriptionText; // 아이템 설명
    public TextMeshProUGUI _priceText;

    [Header("HP Section (Upper Row)")]
    public List<UpgradeStat> _upgradeHpList = new List<UpgradeStat>();
    private int _hpIndex = 0;

    [Header("Damage Section (MIddle Row)")]
    public List<UpgradeStat> _upgradeDamageList = new List<UpgradeStat>();
    private int _damageIndex = 0;

    [Header("MoveSpeed Section (Lower Row)")]
    public List<UpgradeStat> _upgradeMoveSpeedList = new List<UpgradeStat>();
    private int _moveSpeedIndex = 0;
    private string _pendingUpgradeType = "";

    [Header("Audio")]
    public AudioSource _audioSource; // 효과음을 재생할 오디오 소스
    public AudioClip _buySuccessSound; // 구매 성공 시 재생할 사운드 클립

    private UpgradeStat _currentlySelectedUpgrade;

    public bool IsOpening => _isOpening;
    private bool _isOpening = false;

    void Start()
    {
        // Economy.Instance에서 저장된 인덱스 불러오기
        if (Economy.Instance != null)
        {
            _hpIndex = Economy.Instance._savedHpIndex;
            _damageIndex = Economy.Instance._savedDamageIndex;
            _moveSpeedIndex = Economy.Instance._savedMoveSpeedIndex;
        }

        if (_confirmPopup != null) _confirmPopup.SetActive(false);

        UpdateAllVisuals(); // 이미 구매한 항목들 시각적 갱신

        if (_upgradeHpList.Count > 0)
        {
            EventSystem.current.SetSelectedGameObject(_upgradeHpList[0].gameObject);
        }

        RefreshUpgradeAvailability();
    }

    // 이미 구매한 단계까지 리스트의 해금 상태를 동기화
    private void UpdateAllVisuals()
    {
        for (int i = 0; i < _upgradeHpList.Count; i++)
        {
            _upgradeHpList[i]._isUnlocked = (i < _hpIndex);
            _upgradeHpList[i].UpdateVisual();
        }
        for (int i = 0; i < _upgradeDamageList.Count; i++)
        {
            _upgradeDamageList[i]._isUnlocked = (i < _damageIndex);
            _upgradeDamageList[i].UpdateVisual();
        }
        for (int i = 0; i < _upgradeMoveSpeedList.Count; i++)
        {
            _upgradeMoveSpeedList[i]._isUnlocked = (i < _moveSpeedIndex);
            _upgradeMoveSpeedList[i].UpdateVisual();
        }
    }

    void Update()
    {
        if (_isOpening || !IsOpened) return;    // UI가 닫혀있으면 로직 중단

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // 팝업이 켜져 있을 때의 처리
        if (_confirmPopup != null && _confirmPopup.activeSelf)
        {
            if (keyboard.xKey.wasPressedThisFrame)
            {
                ExecuteUpgrade();
            }
            else if (keyboard.cKey.wasPressedThisFrame)
            {
                CancelUpgrade();
            }
            return; // 팝업이 켜져있으면 아래 상점 닫기(CloseTrainer) 로직은 실행하지 않음
        }

        // 업그레이드 UI만 활성화된 상태 (팝업이 꺼져 있을 때만 도달)
        if (keyboard.cKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseTrainer(); // 상점 UI가 열린 상태에서 C를 눌러야 비로소 탈출
            return;
        }
        else if (keyboard.xKey.wasPressedThisFrame)
        {
            TryOpenPopup();
        }
    }

    public void CloseTrainer()
    {
        if (_trainerUIContent != null)
        {
            _trainerUIContent.SetActive(false);

            PlayerBase player = Object.FindAnyObjectByType<PlayerBase>();

            if (player != null)
            {
                player.EnableInput();
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            // 커서 숨김
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void OpenTrainer()
    {
        if (_trainerUIContent != null && _trainerUIContent.activeSelf) return;

        if (_trainerUIContent != null)
        {
            RefreshUpgradeAvailability();
            _trainerUIContent.SetActive(true);

            PlayerBase player = Object.FindAnyObjectByType<PlayerBase>();

            if (player != null)
            {
                player.DisableInput();
            }

            StartCoroutine(FocusRoutine());
        }
    }

    // GameManager의 기록을 보고 내 아이템들의 잠금을 푸는 함수
    public void RefreshUpgradeAvailability()
    {
        if (GameManager.Instance == null) return;

        // 현재 게임 매니저에 저장된 최대 클리어 스테이지 번호
        int clearedStage = GameManager.Instance.maxClearedStageIndex;

        // 모든 리스트 합치기
        List<UpgradeStat> allStats = new List<UpgradeStat>();
        allStats.AddRange(_upgradeHpList);
        allStats.AddRange(_upgradeDamageList);
        allStats.AddRange(_upgradeMoveSpeedList);

        foreach (var stat in allStats)
        {
            // 스테이지 조건 체크: 클리어한 스테이지가 요구 스테이지보다 크거나 같으면
            if (stat._requiredStage <= clearedStage)
            {
                stat._isStageCleared = true;
            }

            // 시각적 갱신 호출
            stat.UpdateVisual();
        }
    }

    private IEnumerator FocusRoutine()
    {
        // UpArrow 입력이 종료될 때까지 아주 잠깐 대기
        yield return new WaitForSecondsRealtime(0.1f);

        if (_upgradeHpList.Count > 0 && _upgradeHpList[0] != null)
        {
            // 포커스 초기화 후 첫 번째 항목 선택
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(_upgradeHpList[0].gameObject);

            // UI 텍스트 갱신
            Selectupgrade(_upgradeHpList[0]);
        }
    }

    // 아이템이 선택될 때 이름과 설명 갱신
    public void Selectupgrade(UpgradeStat upgrade)
    {
        _currentlySelectedUpgrade = upgrade;

        // 이름 표시
        if (_nameText != null)
            _nameText.text = upgrade._upgradeName;

        // 설명 표시
        if (_descriptionText != null)
            _descriptionText.text = upgrade._upgradeDescription;

        // 가격 표시
        if (_priceText != null)
        {
            if (upgrade._isUnlocked)
            {
                _priceText.text = "업그레이드 완료";
            }
            else if (!upgrade._isStageCleared)
            {
                _priceText.text = $"{upgrade._requiredStage}스테이지 클리어 시 해금 됩니다!";
            }
            else
            {
                _priceText.text = $" {upgrade._upgradePrice.ToString("N0")} G";
            }
        }
    }

    private void TryOpenPopup()
    {
        if (_currentlySelectedUpgrade == null || Economy.Instance == null) return;

        // 스테이지 클리어 여부 확인
        if (!_currentlySelectedUpgrade._isStageCleared)
        {
            Debug.Log($"{_currentlySelectedUpgrade._requiredStage} 스테이지를 먼저 클리어해야 합니다!");
            return;
        }

        // 돈 부족 구매불가 시
        if (!Economy.Instance.CanAfford(_currentlySelectedUpgrade._upgradePrice))
        {
            Debug.Log("골드가 부족합니다! 필요 골드: " + _currentlySelectedUpgrade._upgradePrice);
            return;
        }

        bool isPopupOpened = false;

        // HP 체크
        if (_upgradeHpList.Contains(_currentlySelectedUpgrade))
        {
            if (_upgradeHpList.IndexOf(_currentlySelectedUpgrade) == _hpIndex)
            {
                _pendingUpgradeType = "Hp";
                _confirmPopup.SetActive(true);
            }
        }

        // Damage 체크
        else if (_upgradeDamageList.Contains(_currentlySelectedUpgrade))
        {
            if (_upgradeDamageList.IndexOf(_currentlySelectedUpgrade) == _damageIndex)
            {
                _pendingUpgradeType = "Damage";
                _confirmPopup.SetActive(true);
            }
        }

        // MoveSpeed 체크
        else if (_upgradeMoveSpeedList.Contains(_currentlySelectedUpgrade))
        {
            if (_upgradeMoveSpeedList.IndexOf(_currentlySelectedUpgrade) == _moveSpeedIndex)
            {
                _pendingUpgradeType = "MoveSpeed";
                _confirmPopup.SetActive(true);
            }
        }

        if (isPopupOpened)
        {
            _confirmPopup.SetActive(true);
            // 팝업으로 포커스 이동
            EventSystem.current.SetSelectedGameObject(_confirmPopup);
        }
        else
        {
            // 이미 구매했거나 다음 단계가 아닌 아이템을 눌렀을 경우 포커스 사라짐 방지
            Debug.Log("이 업그레이드는 현재 구매할 수 없습니다.");
            EventSystem.current.SetSelectedGameObject(_currentlySelectedUpgrade.gameObject);
        }
    }

    public void UnlockUpgradesByStage(int stageLevel)
    {
        List<UpgradeStat> all = new List<UpgradeStat>();
        all.AddRange(_upgradeHpList);
        all.AddRange(_upgradeDamageList);
        all.AddRange(_upgradeMoveSpeedList);

        foreach (var stat in all)
        {
            if (stat._requiredStage <= stageLevel)
            {
                stat._isStageCleared = true;
                stat.UpdateVisual();
            }
        }
    }

    private void ExecuteUpgrade()
    {
        if (_currentlySelectedUpgrade == null || Economy.Instance == null) return;

        int cost = _currentlySelectedUpgrade._upgradePrice;

        if (Economy.Instance.CanAfford(cost))
        {
            Economy.Instance.SpendGold(cost);

            if (_audioSource != null && _buySuccessSound != null)
            {
                _audioSource.PlayOneShot(_buySuccessSound);
            }

            // 선택된 아이템의 데이터를 직접 PlayerManager에 전달
            ApplyUpgradeEffect(_currentlySelectedUpgrade);

            if (_pendingUpgradeType == "Hp")
            {
                _upgradeHpList[_hpIndex]._isUnlocked = true;
                _upgradeHpList[_hpIndex].UpdateVisual();

                _hpIndex++;
                Economy.Instance._savedHpIndex = _hpIndex; // Economy에 저장
            }
            else if (_pendingUpgradeType == "Damage")
            {
                _upgradeDamageList[_damageIndex]._isUnlocked = true;
                _upgradeDamageList[_damageIndex].UpdateVisual();

                _damageIndex++;
                Economy.Instance._savedDamageIndex = _damageIndex; // Economy에 저장
            }
            else if (_pendingUpgradeType == "MoveSpeed")
            {
                _upgradeMoveSpeedList[_moveSpeedIndex]._isUnlocked = true;
                _upgradeMoveSpeedList[_moveSpeedIndex].UpdateVisual();

                _moveSpeedIndex++;
                Economy.Instance._savedMoveSpeedIndex = _moveSpeedIndex; // Economy에 저장
            }

            _confirmPopup.SetActive(false);
            _pendingUpgradeType = "";

            // 아이템 구매후 포커스 원위치
            if (_currentlySelectedUpgrade != null)
            {
                EventSystem.current.SetSelectedGameObject(_currentlySelectedUpgrade.gameObject);
            }
        }
    }

    // TrainingManager 내부의 메서드를 매칭
    private void ApplyUpgradeEffect(UpgradeStat upgrade)
    {
        if (PlayerManager.Instance == null || upgrade == null) return;

        float value = upgrade._effectValue; // UpgradeStat에서 설정한 수치 가져오기

        // UpgradeStat에 설정된 훈련 타입에 따라 분기 처리
        switch (upgrade._upgradeType)
        {
            case UpgradeType.HP:
                PlayerManager.Instance.MaxHP += value;
                PlayerManager.Instance.HP = PlayerManager.Instance.MaxHP; // 체력 가득 채우기

                if (StatusUIManager._Instance != null)
                {
                    StatusUIManager._Instance.UpdateHealthUI(PlayerManager.Instance.HP, PlayerManager.Instance.MaxHP);
                }
                break;

            case UpgradeType.DAMAGE:
                PlayerManager.Instance.AttackDamage += value;
                break;

            case UpgradeType.SPEED:
                PlayerManager.Instance.MoveSpeed += value;
                break;
        }

        Debug.Log($"훈련 성취! {upgrade._upgradeName} 효과 적용 완료 (+{value})");
    }

    private void CancelUpgrade()
    {
        if (_confirmPopup != null)
        {
            _confirmPopup.SetActive(false);

            if (_currentlySelectedUpgrade != null)
            {
                EventSystem.current.SetSelectedGameObject(_currentlySelectedUpgrade.gameObject);
            }
        }
        _pendingUpgradeType = "";
    }
}